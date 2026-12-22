using System.Diagnostics;
using Microsoft.AspNetCore.Routing;

namespace ECommerce.API.Middleware;

/// <summary>
/// Logs request completion using route templates and response metadata. It deliberately excludes URL values,
/// query strings, headers, and request/response bodies because they may contain sensitive data.
/// </summary>
public sealed class RequestLoggingMiddleware
{
    public static readonly EventId RequestCompletedEvent = new(1000, "RequestCompleted");

    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            var routeTemplate = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "unmatched";
            var correlationId = context.Items.TryGetValue(CorrelationIdMiddleware.ContextItemKey, out var value)
                ? value as string
                : null;

            _logger.LogInformation(
                RequestCompletedEvent,
                "HTTP request completed {HttpMethod} {RouteTemplate} with {StatusCode} in {ElapsedMilliseconds} ms; correlation {CorrelationId}",
                context.Request.Method,
                routeTemplate,
                context.Response.StatusCode,
                stopwatch.Elapsed.TotalMilliseconds,
                correlationId);
        }
    }
}
