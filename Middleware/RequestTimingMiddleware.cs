using System.Diagnostics;

namespace Pharma_Track.Middleware;

// Logs one line per page request: who, what, result and how long it took.
public class RequestTimingMiddleware
{
    private const int SlowMilliseconds = 500;

    // Static files would flood the log, so they are skipped
    private static readonly string[] SkippedPrefixes =
    { "/css", "/js", "/lib", "/images", "/favicon", "/_framework", "/hubs" };

    private readonly RequestDelegate _next;
    private readonly ILogger<RequestTimingMiddleware> _log;

    public RequestTimingMiddleware(RequestDelegate next, ILogger<RequestTimingMiddleware> log)
    {
        _next = next;   // the rest of the pipeline
        _log = log;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "/";
        if (SkippedPrefixes.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
        {
            await _next(context);
            return;
        }

        var watch = Stopwatch.StartNew();
        try
        {
            await _next(context);   // run everything after this middleware
        }
        finally
        {
            watch.Stop();

            // The user is known by now: authentication ran inside _next
            var user = context.User.Identity?.IsAuthenticated == true
                ? context.User.Identity.Name
                : "anonymous";

            var level = watch.ElapsedMilliseconds >= SlowMilliseconds
                ? LogLevel.Warning
                : LogLevel.Information;

            _log.Log(level, "{Method} {Path} -> {Status} in {Elapsed} ms (user: {User})",
                context.Request.Method, path, context.Response.StatusCode,
                watch.ElapsedMilliseconds, user);
        }
    }
}

public static class RequestTimingMiddlewareExtensions
{
    public static IApplicationBuilder UseRequestTiming(this IApplicationBuilder app) =>
        app.UseMiddleware<RequestTimingMiddleware>();
}