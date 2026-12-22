using ECommerce.API.Logging;
using ECommerce.API.Middleware;
using ECommerce.Application.Abstractions.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.Logging;

namespace ECommerce.ApiTests;

public class StructuredLoggingTests
{
    [Fact]
    public async Task Request_logging_records_structured_route_status_duration_and_correlation_id()
    {
        var logger = new CapturingLogger<RequestLoggingMiddleware>();
        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/api/orders/42";
        context.Items[CorrelationIdMiddleware.ContextItemKey] = "corr-42";
        context.SetEndpoint(new RouteEndpoint(
            _ => Task.CompletedTask,
            RoutePatternFactory.Parse("/api/orders/{id}"),
            0,
            new EndpointMetadataCollection(Array.Empty<object>()),
            "Orders"));

        var middleware = new RequestLoggingMiddleware(context =>
        {
            context.Response.StatusCode = StatusCodes.Status201Created;
            return Task.CompletedTask;
        }, logger);
        await middleware.InvokeAsync(context);

        Assert.Equal(LogLevel.Information, logger.Level);
        Assert.Equal(RequestLoggingMiddleware.RequestCompletedEvent, logger.EventId);
        Assert.Equal("POST", logger.Properties["HttpMethod"]);
        Assert.Equal("/api/orders/{id}", logger.Properties["RouteTemplate"]);
        Assert.Equal(StatusCodes.Status201Created, logger.Properties["StatusCode"]);
        Assert.Equal("corr-42", logger.Properties["CorrelationId"]);
        Assert.IsType<double>(logger.Properties["ElapsedMilliseconds"]);
    }

    [Fact]
    public async Task Request_logging_records_failure_status_without_logging_path_or_query_values()
    {
        const string sensitiveValue = "customer@example.com";
        var logger = new CapturingLogger<RequestLoggingMiddleware>();
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/api/customers/" + sensitiveValue;
        context.Request.QueryString = new QueryString("?token=secret-token");
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;

        var middleware = new RequestLoggingMiddleware(_ => Task.CompletedTask, logger);
        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status500InternalServerError, logger.Properties["StatusCode"]);
        Assert.Equal("unmatched", logger.Properties["RouteTemplate"]);
        var loggedValues = string.Join(" ", logger.Properties.Values);
        Assert.DoesNotContain(sensitiveValue, loggedValues);
        Assert.DoesNotContain("secret-token", loggedValues);
    }

    [Fact]
    public void Business_transition_logger_emits_safe_structured_state_fields()
    {
        var logger = new CapturingLogger<StructuredBusinessTransitionLogger>();
        IBusinessTransitionLogger transitions = new StructuredBusinessTransitionLogger(logger);

        transitions.LogTransition("Order", "StatusChanged", "Pending", "Confirmed");

        Assert.Equal(LogLevel.Information, logger.Level);
        Assert.Equal(StructuredBusinessTransitionLogger.BusinessTransitionEvent, logger.EventId);
        Assert.Equal("Order", logger.Properties["AggregateType"]);
        Assert.Equal("StatusChanged", logger.Properties["TransitionName"]);
        Assert.Equal("Pending", logger.Properties["PreviousState"]);
        Assert.Equal("Confirmed", logger.Properties["CurrentState"]);
    }

    [Fact]
    public void Business_transition_logger_does_not_log_unsafe_labels_verbatim()
    {
        var logger = new CapturingLogger<StructuredBusinessTransitionLogger>();
        var transitions = new StructuredBusinessTransitionLogger(logger);

        transitions.LogTransition("Order", "StatusChanged", "customer@example.com", "Confirmed");

        Assert.Equal("unspecified", logger.Properties["PreviousState"]);
        Assert.DoesNotContain("customer@example.com", string.Join(" ", logger.Properties.Values));
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public LogLevel? Level { get; private set; }
        public EventId EventId { get; private set; }
        public IReadOnlyDictionary<string, object?> Properties { get; private set; } = new Dictionary<string, object?>();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => EmptyScope.Instance;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Level = logLevel;
            EventId = eventId;
            if (state is IEnumerable<KeyValuePair<string, object?>> properties)
                Properties = properties.ToDictionary(pair => pair.Key, pair => pair.Value);
        }

        private sealed class EmptyScope : IDisposable
        {
            public static EmptyScope Instance { get; } = new();
            public void Dispose() { }
        }
    }
}
