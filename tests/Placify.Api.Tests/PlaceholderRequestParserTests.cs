using Placify.Api.Placeholders;

namespace Placify.Api.Tests;

public class PlaceholderRequestParserTests
{
    private static ParseResult Parse(string path, string query = "")
    {
        var values = System.Web.HttpUtility.ParseQueryString(query);
        return PlaceholderRequestParser.Parse(path, key => values[key]);
    }

    [Theory]
    [InlineData("1920/768", 1920, 768, ImageFormat.Png)]
    [InlineData("1200x630", 1200, 630, ImageFormat.Png)]
    [InlineData("1200X630.webp", 1200, 630, ImageFormat.Webp)]
    [InlineData("256.svg", 256, 256, ImageFormat.Svg)]
    [InlineData("300/100.jpeg", 300, 100, ImageFormat.Jpeg)]
    public void Parses_supported_path_shapes(string path, int width, int height, ImageFormat format)
    {
        var options = Parse(path).Options!;

        Assert.Equal((width, height, format), (options.Width, options.Height, options.Format));
    }

    [Fact]
    public void Extension_wins_over_format_query()
    {
        Assert.Equal(ImageFormat.Svg, Parse("10x10.svg", "format=jpg").Options!.Format);
        Assert.Equal(ImageFormat.Jpeg, Parse("10x10", "format=jpg").Options!.Format);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("1/2/3", "")]
    [InlineData("0x10", "")]
    [InlineData("4001x10", "")]
    [InlineData("abc", "")]
    [InlineData("10x10.gif", "")]
    [InlineData("10x10", "format=bmp")]
    [InlineData("10x10", "scale=4")]
    [InlineData("4000x4000", "scale=2")]
    [InlineData("10x10", "bg=nope")]
    [InlineData("10x10", "fg=12345")]
    public void Rejects_invalid_requests_with_a_message(string path, string query)
    {
        var result = Parse(path, query);

        Assert.Null(result.Options);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
    }

    [Fact]
    public void Rejects_text_longer_than_limit()
    {
        Assert.NotNull(Parse("10x10", "text=" + new string('a', 121)).Error);
        Assert.Null(Parse("10x10", "text=" + new string('a', 120)).Error);
    }

    [Fact]
    public void Default_text_is_the_size_and_empty_text_means_no_label()
    {
        Assert.Equal(["600×400"], Parse("600x400").Options!.Lines);
        Assert.Empty(Parse("600x400", "text=").Options!.Lines);
    }

    [Fact]
    public void Literal_backslash_n_splits_lines()
    {
        Assert.Equal(["Hello", "world"], Parse("600x400", @"text=Hello\nworld").Options!.Lines);
    }

    [Theory]
    [InlineData("f00", "FF0000")]
    [InlineData("#0f172a", "0F172A")]
    [InlineData("ff000080", "FF000080")]
    [InlineData("f008", "FF000088")]
    [InlineData("Indigo", "6366F1")]
    [InlineData("transparent", "00000000")]
    public void Parses_hex_and_named_colors(string input, string expectedHex)
    {
        Assert.True(PlaceholderRequestParser.TryParseColor(input, out var color));
        Assert.Equal(expectedHex, color.ToHex());
    }

    [Theory]
    [InlineData("000000", "FAFAFA")]
    [InlineData("indigo", "FAFAFA")]
    [InlineData("ffffff", "18181B")]
    [InlineData("amber", "18181B")]
    [InlineData("transparent", "18181B")]
    public void Picks_contrasting_text_when_only_bg_is_given(string bg, string expectedFg)
    {
        Assert.Equal(expectedFg, Parse("10x10", "bg=" + bg).Options!.Foreground.ToHex());
    }

    [Fact]
    public void Color_alias_sets_foreground()
    {
        Assert.Equal("FF0000", Parse("10x10", "color=f00").Options!.Foreground.ToHex());
    }

    [Fact]
    public void Scale_accepts_x_suffix_and_multiplies_pixels()
    {
        var options = Parse("100x50", "scale=2x").Options!;

        Assert.Equal((200, 100), (options.PixelWidth, options.PixelHeight));
    }

    [Fact]
    public void Cache_key_differs_when_output_differs()
    {
        var a = Parse("100x50", "bg=red").Options!.CacheKey;
        var b = Parse("100x50", "bg=blue").Options!.CacheKey;

        Assert.NotEqual(a, b);
        Assert.Equal(a, Parse("100X50", "bg=ef4444").Options!.CacheKey);
    }
}
