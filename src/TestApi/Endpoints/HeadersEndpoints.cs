using Fuzn.FluentHttp.TestApi.Models;

namespace Fuzn.FluentHttp.TestApi.Endpoints;

public static class HeadersEndpoints
{
    public static void MapHeadersEndpoints(this WebApplication app)
    {
        app.MapGet("/api/headers/echo", (HttpContext context) =>
        {
            var headers = context.Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString());
            return Results.Ok(new HeadersEchoResponse { Headers = headers });
        });

        app.MapGet("/api/headers/custom", (HttpContext context) =>
        {
            var customHeader = context.Request.Headers["X-Custom-Header"].ToString();
            var userAgent = context.Request.Headers["User-Agent"].ToString();
            return Results.Ok(new CustomHeaderResponse { CustomHeader = customHeader, UserAgent = userAgent });
        });

        app.MapGet("/api/headers/accept", (HttpContext context) =>
        {
            var accept = context.Request.Headers["Accept"].ToString();
            return Results.Ok(new AcceptHeaderResponse { Accept = accept });
        });

        app.MapGet("/api/headers/no-cache", (HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "no-cache, no-store, must-revalidate";
            context.Response.Headers.Pragma = "no-cache";
            context.Response.Headers.Expires = "0";
            return Results.Ok();
        });
    }
}
