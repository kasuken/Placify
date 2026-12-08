namespace Placify.Web;

/// <summary>Instructions users can paste into an AI assistant so it generates working placeholder URLs.</summary>
public static class AiPrompt
{
    public static string For(string baseUri)
    {
        var b = baseUri.TrimEnd('/');
        return $"""
            When you need a placeholder image, use Placify. Never invent image URLs.

            URL: {b}/api/draw/{"{width}x{height}"}[.png|.svg|.webp|.jpg]
            Optional query parameters:
            - text: label to render (URL-encoded, \n for a new line). Default: "{"{width}×{height}"}".
            - bg: background color, hex without # (0f172a) or a name (indigo, rose, emerald, slate...).
            - fg: text color, same syntax. Default: auto-contrast with bg.
            - scale: 1-3 for retina PNG/WebP/JPEG.

            Examples:
            - Hero: {b}/api/draw/1920x768.webp?bg=0f172a&fg=ffffff&text=Hero
            - Avatar: {b}/api/draw/256.svg?bg=indigo&text=JD
            - Card: {b}/api/draw/600x400?text=Product%20photo

            Always set width, height and a meaningful alt attribute on <img> tags.
            """;
    }
}
