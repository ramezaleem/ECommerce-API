using ECommerce.Application.Abstractions.Logging;

namespace ECommerce.API.Logging;

/// <summary>
/// Writes business transitions as structured fields without logging aggregate IDs or payload data.
/// Labels outside a small safe character set are replaced instead of logged verbatim.
/// </summary>
public sealed class StructuredBusinessTransitionLogger : IBusinessTransitionLogger
{
    public static readonly EventId BusinessTransitionEvent = new(2000, "BusinessTransition");
    private const int MaximumLabelLength = 64;
    private readonly ILogger<StructuredBusinessTransitionLogger> _logger;

    public StructuredBusinessTransitionLogger(ILogger<StructuredBusinessTransitionLogger> logger)
    {
        _logger = logger;
    }

    public void LogTransition(string aggregateType, string transitionName, string previousState, string currentState)
    {
        _logger.LogInformation(
            BusinessTransitionEvent,
            "Business transition {AggregateType} {TransitionName}: {PreviousState} -> {CurrentState}",
            SafeLabel(aggregateType),
            SafeLabel(transitionName),
            SafeLabel(previousState),
            SafeLabel(currentState));
    }

    private static string SafeLabel(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > MaximumLabelLength ||
            value.Any(character => !(character is >= 'a' and <= 'z'
                or >= 'A' and <= 'Z'
                or >= '0' and <= '9'
                or '-' or '_')))
        {
            return "unspecified";
        }

        return value;
    }
}
