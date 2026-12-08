using System.Globalization;
using System.Security;
using System.Text;
using SkiaSharp;

namespace Placify.Api.Placeholders;

public static class PlaceholderRenderer
{
    private const float LineHeight = 1.2f;
    private const float MaxTextWidthRatio = 0.8f;
    private const float MaxTextHeightRatio = 0.6f;

    // JetBrains Mono glyphs are 0.6em wide; used to size SVG text without measuring.
    private const float MonospaceAdvance = 0.6f;

    private static readonly Lazy<SKTypeface> Typeface = new(() =>
    {
        using var stream = typeof(PlaceholderRenderer).Assembly
            .GetManifestResourceStream("Placify.Api.Fonts.JetBrainsMono-Bold.ttf")
            ?? throw new InvalidOperationException("Embedded font not found.");
        return SKTypeface.FromStream(stream) ?? SKTypeface.Default;
    });

    public static byte[] Render(PlaceholderOptions options) =>
        options.Format == ImageFormat.Svg ? RenderSvg(options) : RenderRaster(options);

    internal static float FontSize(float width, float height, int lineCount, int longestLine)
    {
        if (lineCount == 0 || longestLine == 0)
        {
            return 0;
        }

        var byWidth = width * MaxTextWidthRatio / (longestLine * MonospaceAdvance);
        var byHeight = height * MaxTextHeightRatio / (lineCount * LineHeight);
        var preferred = Math.Min(width, height) / 5f;
        return Math.Max(1, Math.Min(preferred, Math.Min(byWidth, byHeight)));
    }

    private static byte[] RenderRaster(PlaceholderOptions o)
    {
        var info = new SKImageInfo(o.PixelWidth, o.PixelHeight, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;
        canvas.Clear(ToSk(o.Background));

        var longest = o.Lines.Count == 0 ? 0 : o.Lines.Max(l => l.Length);
        var size = FontSize(o.PixelWidth, o.PixelHeight, o.Lines.Count, longest);
        if (size > 0)
        {
            using var font = new SKFont(Typeface.Value, size) { Edging = SKFontEdging.Antialias, Subpixel = true };
            using var paint = new SKPaint { Color = ToSk(o.Foreground), IsAntialias = true };

            // Measured width can differ from the monospace estimate (e.g. "×"), so shrink to fit.
            var widest = o.Lines.Max(l => font.MeasureText(l));
            var maxWidth = o.PixelWidth * MaxTextWidthRatio;
            if (widest > maxWidth)
            {
                font.Size = Math.Max(1, size * maxWidth / widest);
            }

            font.GetFontMetrics(out var metrics);
            var lineAdvance = font.Size * LineHeight;
            var blockHeight = lineAdvance * (o.Lines.Count - 1);
            var baseline = o.PixelHeight / 2f - blockHeight / 2f - (metrics.Ascent + metrics.Descent) / 2f;

            foreach (var line in o.Lines)
            {
                canvas.DrawText(line, o.PixelWidth / 2f, baseline, SKTextAlign.Center, font, paint);
                baseline += lineAdvance;
            }
        }

        using var image = surface.Snapshot();
        var (format, quality) = o.Format switch
        {
            ImageFormat.Jpeg => (SKEncodedImageFormat.Jpeg, 90),
            ImageFormat.Webp => (SKEncodedImageFormat.Webp, 90),
            _ => (SKEncodedImageFormat.Png, 100)
        };
        using var data = image.Encode(format, quality);
        return data.ToArray();
    }

    private static byte[] RenderSvg(PlaceholderOptions o)
    {
        var inv = CultureInfo.InvariantCulture;
        var label = o.Lines.Count > 0 ? string.Join(' ', o.Lines) : $"{o.Width}×{o.Height} placeholder";
        var sb = new StringBuilder();
        sb.Append(inv, $"""<svg xmlns="http://www.w3.org/2000/svg" width="{o.Width}" height="{o.Height}" viewBox="0 0 {o.Width} {o.Height}" role="img" aria-label="{Escape(label)}">""");
        sb.Append(inv, $"<title>{Escape(label)}</title>");
        sb.Append(inv, $"""<rect width="100%" height="100%" {Fill(o.Background)}/>""");

        var longest = o.Lines.Count == 0 ? 0 : o.Lines.Max(l => l.Length);
        var size = FontSize(o.Width, o.Height, o.Lines.Count, longest);
        if (size > 0)
        {
            var lineAdvance = size * LineHeight;
            var firstY = o.Height / 2f - lineAdvance * (o.Lines.Count - 1) / 2f;
            sb.Append(inv, $"""<text x="50%" text-anchor="middle" dominant-baseline="central" font-family="'JetBrains Mono',ui-monospace,SFMono-Regular,Menlo,Consolas,monospace" font-weight="700" font-size="{size:0.##}" {Fill(o.Foreground)}>""");
            for (var i = 0; i < o.Lines.Count; i++)
            {
                sb.Append(inv, $"""<tspan x="50%" y="{firstY + i * lineAdvance:0.##}">{Escape(o.Lines[i])}</tspan>""");
            }

            sb.Append("</text>");
        }

        sb.Append("</svg>");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static string Fill(Rgba c) => c.A == 255
        ? $"fill=\"#{c.R:X2}{c.G:X2}{c.B:X2}\""
        : string.Create(CultureInfo.InvariantCulture, $"fill=\"#{c.R:X2}{c.G:X2}{c.B:X2}\" fill-opacity=\"{c.A / 255d:0.###}\"");

    private static string Escape(string value) => SecurityElement.Escape(value) ?? string.Empty;

    private static SKColor ToSk(Rgba c) => new(c.R, c.G, c.B, c.A);
}
