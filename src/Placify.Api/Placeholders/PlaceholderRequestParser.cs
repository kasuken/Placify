using System.Globalization;

namespace Placify.Api.Placeholders;

/// <summary>
/// Turns a request path such as <c>600/400</c>, <c>600x400.svg</c> or <c>256</c> plus query
/// parameters (<c>bg</c>, <c>fg</c>, <c>text</c>, <c>format</c>, <c>scale</c>) into validated options.
/// </summary>
public static class PlaceholderRequestParser
{
    public const int MaxDimension = 4000;
    public const int MaxScale = 3;
    public const long MaxPixels = 4000L * 4000L;
    public const int MaxTextLength = 120;

    public static readonly Rgba DefaultBackground = new(0xE4, 0xE4, 0xE7);
    public static readonly Rgba DefaultForeground = new(0x52, 0x52, 0x5B);

    private static readonly Rgba DarkText = new(0x18, 0x18, 0x1B);
    private static readonly Rgba LightText = new(0xFA, 0xFA, 0xFA);

    // Tailwind CSS 500 palette, so humans and LLMs can write bg=indigo instead of a hex code.
    private static readonly Dictionary<string, Rgba> NamedColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["transparent"] = new(0, 0, 0, 0),
        ["black"] = new(0x00, 0x00, 0x00),
        ["white"] = new(0xFF, 0xFF, 0xFF),
        ["gray"] = new(0x6B, 0x72, 0x80),
        ["grey"] = new(0x6B, 0x72, 0x80),
        ["slate"] = new(0x64, 0x74, 0x8B),
        ["zinc"] = new(0x71, 0x71, 0x7A),
        ["red"] = new(0xEF, 0x44, 0x44),
        ["orange"] = new(0xF9, 0x73, 0x16),
        ["amber"] = new(0xF5, 0x9E, 0x0B),
        ["yellow"] = new(0xEA, 0xB3, 0x08),
        ["lime"] = new(0x84, 0xCC, 0x16),
        ["green"] = new(0x22, 0xC5, 0x5E),
        ["emerald"] = new(0x10, 0xB9, 0x81),
        ["teal"] = new(0x14, 0xB8, 0xA6),
        ["cyan"] = new(0x06, 0xB6, 0xD4),
        ["sky"] = new(0x0E, 0xA5, 0xE9),
        ["blue"] = new(0x3B, 0x82, 0xF6),
        ["indigo"] = new(0x63, 0x66, 0xF1),
        ["violet"] = new(0x8B, 0x5C, 0xF6),
        ["purple"] = new(0xA8, 0x55, 0xF7),
        ["fuchsia"] = new(0xD9, 0x46, 0xEF),
        ["pink"] = new(0xEC, 0x48, 0x99),
        ["rose"] = new(0xF4, 0x3F, 0x5E)
    };

    public static IReadOnlyCollection<string> ColorNames => NamedColors.Keys;

    public static ParseResult Parse(string? path, Func<string, string?> query)
    {
        var segments = (path ?? string.Empty)
            .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (segments.Length is 0 or > 2)
        {
            return ParseResult.Fail("Use /api/draw/{width}/{height}, /api/draw/{width}x{height} or /api/draw/{size}.");
        }

        ImageFormat? extensionFormat = null;
        var last = segments[^1];
        var dot = last.LastIndexOf('.');
        if (dot > 0)
        {
            if (!TryParseFormat(last[(dot + 1)..], out var fmt))
            {
                return ParseResult.Fail($"Unsupported file extension '{last[(dot + 1)..]}'. Use png, svg, jpg or webp.");
            }

            extensionFormat = fmt;
            segments[^1] = last[..dot];
        }

        string widthText, heightText;
        if (segments.Length == 2)
        {
            (widthText, heightText) = (segments[0], segments[1]);
        }
        else
        {
            var parts = segments[0].Split('x', 'X', '*');
            if (parts.Length > 2)
            {
                return ParseResult.Fail("Size must look like 600x400 or 600.");
            }

            widthText = parts[0];
            heightText = parts.Length == 2 ? parts[1] : parts[0];
        }

        if (!TryParseDimension(widthText, out var width) || !TryParseDimension(heightText, out var height))
        {
            return ParseResult.Fail($"Width and height must be whole numbers between 1 and {MaxDimension}.");
        }

        var format = ImageFormat.Png;
        if (extensionFormat is { } ext)
        {
            format = ext;
        }
        else if (query("format") is { Length: > 0 } formatText && !TryParseFormat(formatText, out format))
        {
            return ParseResult.Fail($"Unsupported format '{formatText}'. Use png, svg, jpg or webp.");
        }

        var scale = 1;
        if (query("scale") is { Length: > 0 } scaleText &&
            (!int.TryParse(scaleText.TrimEnd('x', 'X'), NumberStyles.None, CultureInfo.InvariantCulture, out scale) ||
             scale < 1 || scale > MaxScale))
        {
            return ParseResult.Fail($"Scale must be between 1 and {MaxScale}.");
        }

        if ((long)width * scale * height * scale > MaxPixels)
        {
            return ParseResult.Fail($"The image is too large. The maximum is {MaxPixels:N0} pixels after scaling.");
        }

        var background = DefaultBackground;
        var hasBackground = false;
        if (query("bg") is { Length: > 0 } bgText)
        {
            if (!TryParseColor(bgText, out background))
            {
                return ParseResult.Fail($"Invalid bg color '{bgText}'. Use a hex code (e.g. 0f172a) or a named color (e.g. indigo).");
            }

            hasBackground = true;
        }

        Rgba foreground;
        var fgText = query("fg") ?? query("color");
        if (fgText is { Length: > 0 })
        {
            if (!TryParseColor(fgText, out foreground))
            {
                return ParseResult.Fail($"Invalid fg color '{fgText}'. Use a hex code (e.g. ffffff) or a named color (e.g. white).");
            }
        }
        else
        {
            foreground = hasBackground ? ContrastingText(background) : DefaultForeground;
        }

        var text = query("text");
        if (text is null)
        {
            text = $"{width}×{height}";
        }
        else if (text.Length > MaxTextLength)
        {
            return ParseResult.Fail($"Text must be at most {MaxTextLength} characters.");
        }

        var lines = text.Length == 0
            ? []
            : text.Replace("\\n", "\n").Split('\n').Select(l => l.Trim()).ToArray();

        return ParseResult.Ok(new PlaceholderOptions(width, height, background, foreground, lines, format, scale));
    }

    public static bool TryParseColor(string value, out Rgba color)
    {
        var v = value.Trim();
        if (NamedColors.TryGetValue(v, out color))
        {
            return true;
        }

        v = v.TrimStart('#');
        if (v.Length is not (3 or 4 or 6 or 8) || !v.All(char.IsAsciiHexDigit))
        {
            return false;
        }

        if (v.Length is 3 or 4)
        {
            v = string.Concat(v.Select(c => new string(c, 2)));
        }

        byte Hex(int i) => byte.Parse(v.AsSpan(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        color = new Rgba(Hex(0), Hex(2), Hex(4), v.Length == 8 ? Hex(6) : (byte)255);
        return true;
    }

    private static Rgba ContrastingText(Rgba background) =>
        background.A < 128 || background.Luminance() > 0.4 ? DarkText : LightText;

    private static bool TryParseDimension(string text, out int value) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value is >= 1 and <= MaxDimension;

    private static bool TryParseFormat(string text, out ImageFormat format)
    {
        switch (text.Trim().ToLowerInvariant())
        {
            case "png": format = ImageFormat.Png; return true;
            case "svg": format = ImageFormat.Svg; return true;
            case "jpg" or "jpeg": format = ImageFormat.Jpeg; return true;
            case "webp": format = ImageFormat.Webp; return true;
            default: format = default; return false;
        }
    }
}

public sealed record ParseResult(PlaceholderOptions? Options, string? Error)
{
    public static ParseResult Ok(PlaceholderOptions options) => new(options, null);

    public static ParseResult Fail(string error) => new(null, error);
}
