namespace Placify.Api.Placeholders;

public enum ImageFormat
{
    Png,
    Svg,
    Jpeg,
    Webp
}

public readonly record struct Rgba(byte R, byte G, byte B, byte A = 255)
{
    public string ToHex() => A == 255 ? $"{R:X2}{G:X2}{B:X2}" : $"{R:X2}{G:X2}{B:X2}{A:X2}";

    /// <summary>Relative luminance (WCAG 2.x), from 0 (black) to 1 (white).</summary>
    public double Luminance()
    {
        static double Channel(byte c)
        {
            var v = c / 255d;
            return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Channel(R) + 0.7152 * Channel(G) + 0.0722 * Channel(B);
    }
}

public sealed record PlaceholderOptions(
    int Width,
    int Height,
    Rgba Background,
    Rgba Foreground,
    IReadOnlyList<string> Lines,
    ImageFormat Format,
    int Scale)
{
    public int PixelWidth => Width * Scale;

    public int PixelHeight => Height * Scale;

    public string ContentType => Format switch
    {
        ImageFormat.Svg => "image/svg+xml",
        ImageFormat.Jpeg => "image/jpeg",
        ImageFormat.Webp => "image/webp",
        _ => "image/png"
    };

    /// <summary>Stable key that uniquely identifies the rendered output.</summary>
    public string CacheKey =>
        $"v2|{Width}x{Height}@{Scale}|{Background.ToHex()}|{Foreground.ToHex()}|{Format}|{string.Join('\n', Lines)}";
}
