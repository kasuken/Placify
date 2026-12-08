using System.Text;
using Placify.Api.Placeholders;

namespace Placify.Api.Tests;

public class PlaceholderRendererTests
{
    private static PlaceholderOptions Options(ImageFormat format, string text = "Hello", int scale = 1) =>
        PlaceholderRequestParser.Parse($"120x60", key => key switch
        {
            "text" => text,
            "scale" => scale.ToString(System.Globalization.CultureInfo.InvariantCulture),
            _ => null
        }).Options! with { Format = format };

    [Theory]
    [InlineData(ImageFormat.Png, new byte[] { 0x89, 0x50, 0x4E, 0x47 })]
    [InlineData(ImageFormat.Jpeg, new byte[] { 0xFF, 0xD8, 0xFF })]
    public void Raster_formats_have_the_right_signature(ImageFormat format, byte[] magic)
    {
        var bytes = PlaceholderRenderer.Render(Options(format));

        Assert.Equal(magic, bytes[..magic.Length]);
    }

    [Fact]
    public void Webp_is_a_riff_webp_container()
    {
        var bytes = PlaceholderRenderer.Render(Options(ImageFormat.Webp));

        Assert.Equal("RIFF", Encoding.ASCII.GetString(bytes, 0, 4));
        Assert.Equal("WEBP", Encoding.ASCII.GetString(bytes, 8, 4));
    }

    [Fact]
    public void Png_size_respects_scale()
    {
        var bytes = PlaceholderRenderer.Render(Options(ImageFormat.Png, scale: 2));

        // IHDR width/height are big-endian ints at offsets 16 and 20.
        Assert.Equal(240, System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16)));
        Assert.Equal(120, System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20)));
    }

    [Fact]
    public void Svg_escapes_user_text()
    {
        var svg = Encoding.UTF8.GetString(PlaceholderRenderer.Render(Options(ImageFormat.Svg, "<script>alert('x')</script>&")));

        Assert.StartsWith("<svg", svg);
        Assert.DoesNotContain("<script>", svg);
        Assert.Contains("&lt;script&gt;", svg);
    }

    [Fact]
    public void Renders_without_text()
    {
        Assert.NotEmpty(PlaceholderRenderer.Render(Options(ImageFormat.Png, text: "")));
        Assert.DoesNotContain("<tspan", Encoding.UTF8.GetString(PlaceholderRenderer.Render(Options(ImageFormat.Svg, text: ""))));
    }
}
