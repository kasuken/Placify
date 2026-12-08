using System.Globalization;
using System.Text;

namespace Placify.Web;

/// <summary>Builds Placify image URLs and ready-to-paste snippets from playground state.</summary>
public sealed class PlaceholderUrl
{
    public const int MaxDimension = 4000;

    public int Width { get; set; } = 1200;

    public int Height { get; set; } = 630;

    public string Format { get; set; } = "png";

    public string Background { get; set; } = string.Empty;

    public string Foreground { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    public int Scale { get; set; } = 1;

    public string AltText => string.IsNullOrWhiteSpace(Text) ? $"{Width}×{Height} placeholder" : Text.Replace("\\n", " ");

    /// <summary>Returns the image URL. Pass an empty base for a site-relative URL.</summary>
    public string Build(string baseUrl = "")
    {
        var w = Math.Clamp(Width, 1, MaxDimension);
        var h = Math.Clamp(Height, 1, MaxDimension);
        var sb = new StringBuilder(baseUrl.TrimEnd('/'));
        if (sb.Length > 0)
        {
            sb.Append('/');
        }

        sb.Append(CultureInfo.InvariantCulture, $"api/draw/{w}x{h}");
        if (!string.Equals(Format, "png", StringComparison.OrdinalIgnoreCase))
        {
            sb.Append('.').Append(Format.ToLowerInvariant());
        }

        var query = new List<string>();
        AddColor(query, "bg", Background);
        AddColor(query, "fg", Foreground);
        if (!string.IsNullOrWhiteSpace(Text))
        {
            query.Add("text=" + Uri.EscapeDataString(Text.Trim()));
        }

        if (Scale > 1 && !string.Equals(Format, "svg", StringComparison.OrdinalIgnoreCase))
        {
            query.Add(string.Create(CultureInfo.InvariantCulture, $"scale={Scale}"));
        }

        if (query.Count > 0)
        {
            sb.Append('?').AppendJoin('&', query);
        }

        return sb.ToString();
    }

    public string Html(string url) =>
        $"""<img src="{System.Net.WebUtility.HtmlEncode(url)}" width="{Width}" height="{Height}" alt="{System.Net.WebUtility.HtmlEncode(AltText)}" loading="lazy">""";

    public string Markdown(string url) => $"![{AltText.Replace("]", "\\]")}]({url})";

    public string Css(string url) =>
        $".placeholder {{\n  aspect-ratio: {Width} / {Height};\n  background: url(\"{url}\") center / cover no-repeat;\n}}";

    public string Jsx(string url) =>
        $$"""<img src="{{url}}" width={{{Width}}} height={{{Height}}} alt={{{JsString(AltText)}}} />""";

    private static string JsString(string value) =>
        "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

    private static void AddColor(List<string> query, string key, string value)
    {
        var v = value.Trim().TrimStart('#');
        if (v.Length > 0)
        {
            query.Add($"{key}={Uri.EscapeDataString(v.ToLowerInvariant())}");
        }
    }
}
