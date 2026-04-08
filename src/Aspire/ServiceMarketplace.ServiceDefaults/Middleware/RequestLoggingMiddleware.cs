using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace ServiceMarketplace.ServiceDefaults.Middleware;

public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task Invoke(HttpContext context)
    {
        var startedUtc = DateTime.UtcNow;

        try
        {
            await next(context);
        }
        finally
        {
            logger.LogInformation(
                "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMilliseconds} ms.",
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                (DateTime.UtcNow - startedUtc).TotalMilliseconds);
        }
    }
}
