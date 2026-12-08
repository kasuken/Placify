using System.Web;
using Placify.Api.Placeholders;
using Placify.Web;

namespace Placify.Api.Tests;

/// <summary>Contract tests: every URL the playground builds must be accepted by the API.</summary>
public class PlaceholderUrlTests
{
    [Fact]
    public void Default_png_has_no_extension_or_query()
    {
        Assert.Equal("api/draw/1200x630", new PlaceholderUrl().Build());
        Assert.Equal("https://placify.xyz/api/draw/1200x630", new PlaceholderUrl().Build("https://placify.xyz/"));
    }

    [Fact]
    public void Scale_is_omitted_for_svg()
    {
        var url = new PlaceholderUrl { Format = "svg", Scale = 2 }.Build();

        Assert.Equal("api/draw/1200x630.svg", url);
    }

    [Theory]
    [InlineData(1200, 630, "png", "", "", "", 1)]
    [InlineData(256, 256, "svg", "#6366F1", "", "JD", 1)]
    [InlineData(800, 600, "webp", "indigo", "fff", @"Line 1\nLine & 2?", 3)]
    [InlineData(99999, -5, "jpg", "transparent", "rose", "  padded  ", 2)]
    public void Built_urls_round_trip_through_the_api_parser(int w, int h, string format, string bg, string fg, string text, int scale)
    {
        var model = new PlaceholderUrl { Width = w, Height = h, Format = format, Background = bg, Foreground = fg, Text = text, Scale = scale };

        var uri = new Uri("https://placify.xyz/" + model.Build());
        var path = uri.AbsolutePath["/api/draw/".Length..];
        var query = HttpUtility.ParseQueryString(uri.Query);
        var result = PlaceholderRequestParser.Parse(path, key => query[key]);

        Assert.Null(result.Error);
        var options = result.Options!;
        Assert.Equal(Math.Clamp(w, 1, PlaceholderUrl.MaxDimension), options.Width);
        Assert.Equal(Math.Clamp(h, 1, PlaceholderUrl.MaxDimension), options.Height);
        if (text.Trim().Length > 0)
        {
            Assert.Equal(text.Trim().Replace(@"\n", "\n"), string.Join('\n', options.Lines));
        }
    }

    [Fact]
    public void Snippets_embed_the_url_and_alt_text()
    {
        var model = new PlaceholderUrl { Width = 10, Height = 20, Text = @"Hi\nthere" };
        const string url = "https://x/api/draw/10x20";

        Assert.Contains(url, model.Html(url));
        Assert.Contains("alt=\"Hi there\"", model.Html(url));
        Assert.Equal($"![Hi there]({url})", model.Markdown(url));
        Assert.Contains("width={10}", model.Jsx(url));
        Assert.Contains("aspect-ratio: 10 / 20", model.Css(url));
    }
}
