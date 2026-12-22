using ECommerce.API.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.ApiTests;

public class CorrelationIdMiddlewareTests
{
    [Fact]
    public async Task Valid_incoming_id_is_reused_in_response_context_and_logging_scope()
    {
        const string correlationId = "checkout-42_ab.7:retry";
        var logger = new CapturingLogger<CorrelationIdMiddleware>();
        var context = new DefaultHttpContext();
        context.Request.Headers[CorrelationIdMiddleware.HeaderName] = correlationId;

        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask, logger);
        await middleware.InvokeAsync(context);

        Assert.Equal(correlationId, context.Response.Headers[CorrelationIdMiddleware.HeaderName]);
        Assert.Equal(correlationId, context.Items[CorrelationIdMiddleware.ContextItemKey]);
        var scope = Assert.IsAssignableFrom<IEnumerable<KeyValuePair<string, object?>>>(logger.ScopeState);
        Assert.Contains(scope, pair => pair.Key == "CorrelationId" && Equals(pair.Value, correlationId));
    }

    [Theory]
    [InlineData("bad,id")]
    [InlineData("bad id")]
    [InlineData("")]
    public async Task Invalid_or_missing_incoming_id_is_replaced_with_a_safe_generated_id(string suppliedId)
    {
        var context = new DefaultHttpContext();
        if (suppliedId.Length > 0)
            context.Request.Headers[CorrelationIdMiddleware.HeaderName] = suppliedId;
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask, new CapturingLogger<CorrelationIdMiddleware>());

        await middleware.InvokeAsync(context);

        var generatedId = context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString();
        Assert.Matches("^[a-f0-9]{32}$", generatedId);
        Assert.Equal(generatedId, context.Items[CorrelationIdMiddleware.ContextItemKey]);
    }

    [Fact]
    public async Task Correlation_header_survives_global_exception_response_clearing()
    {
        const string correlationId = "order-500-abc";
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddProblemDetails();
        using var provider = services.BuildServiceProvider();
        using var responseBody = new MemoryStream();

        var context = new DefaultHttpContext { RequestServices = provider };
        context.Request.Headers[CorrelationIdMiddleware.HeaderName] = correlationId;
        context.Response.Body = responseBody;

        var exceptionMiddleware = new GlobalExceptionMiddleware(
            _ => throw new InvalidOperationException("failure"),
            provider.GetRequiredService<ILogger<GlobalExceptionMiddleware>>(),
            provider.GetRequiredService<IProblemDetailsService>());
        var correlationMiddleware = new CorrelationIdMiddleware(
            exceptionMiddleware.InvokeAsync,
            new CapturingLogger<CorrelationIdMiddleware>());

        await correlationMiddleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.Equal(correlationId, context.Response.Headers[CorrelationIdMiddleware.HeaderName]);
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public object? ScopeState { get; private set; }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            ScopeState = state;
            return EmptyScope.Instance;
        }

        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) { }

        private sealed class EmptyScope : IDisposable
        {
            public static EmptyScope Instance { get; } = new();
            public void Dispose() { }
        }
    }
}

