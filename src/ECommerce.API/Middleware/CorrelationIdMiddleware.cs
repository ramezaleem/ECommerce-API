namespace ECommerce.API.Middleware;

/// <summary>
/// Establishes one safe request correlation identifier for response headers and log scopes.
/// Caller-provided values are accepted only when they are short ASCII tokens; otherwise a new ID is generated.
/// </summary>
public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-ID";
    public const string ContextItemKey = "ECommerce.CorrelationId";
    private const int MaximumIdLength = 128;

    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var suppliedId = context.Request.Headers[HeaderName].ToString();
        var correlationId = IsValid(suppliedId) ? suppliedId : Guid.NewGuid().ToString("N");

        context.Items[ContextItemKey] = correlationId;
        context.Response.Headers[HeaderName] = correlationId;
        // Exception handling may clear response headers; restore this header as the response starts.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (_logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = correlationId
        }))
        {
            await _next(context);
        }
    }

    public static void SetResponseHeader(HttpContext context)
    {
        if (context.Items.TryGetValue(ContextItemKey, out var value) && value is string correlationId)
            context.Response.Headers[HeaderName] = correlationId;
    }

    private static bool IsValid(string value)
    {
        if (value.Length is 0 or > MaximumIdLength)
            return false;

        return value.All(character =>
            character is >= 'a' and <= 'z'
                or >= 'A' and <= 'Z'
                or >= '0' and <= '9'
                or '-' or '_' or '.' or ':');
    }
}


