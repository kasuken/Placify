using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Caching.Memory;
using Placify.Api.Placeholders;

namespace Placify.Api;

public sealed class DrawFunction(IMemoryCache cache)
{
    private const string CacheControl = "public, max-age=31536000, immutable";

    [Function("Draw")]
    public IActionResult Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", "head", Route = "draw/{*path}")] HttpRequest req,
        string? path)
    {
        var result = PlaceholderRequestParser.Parse(path, key => req.Query.TryGetValue(key, out var v) ? v.ToString() : null);
        if (result.Options is not { } options)
        {
            return new BadRequestObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid placeholder request",
                Detail = result.Error,
                Type = "https://github.com/kasuken/Placify#api-reference"
            });
        }

        var etag = $"\"{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(options.CacheKey)))[..32]}\"";
        var headers = req.HttpContext.Response.Headers;
        headers.CacheControl = CacheControl;
        headers.ETag = etag;
        headers.AccessControlAllowOrigin = "*";
        headers.XContentTypeOptions = "nosniff";
        if (options.Format == ImageFormat.Svg)
        {
            headers.ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'";
        }

        if (req.Headers.IfNoneMatch.Contains(etag))
        {
            return new StatusCodeResult(StatusCodes.Status304NotModified);
        }

        var bytes = cache.GetOrCreate(options.CacheKey, entry =>
        {
            var rendered = PlaceholderRenderer.Render(options);
            entry.Size = rendered.Length;
            entry.SlidingExpiration = TimeSpan.FromHours(6);
            return rendered;
        })!;

        return new FileContentResult(bytes, options.ContentType);
    }
}
