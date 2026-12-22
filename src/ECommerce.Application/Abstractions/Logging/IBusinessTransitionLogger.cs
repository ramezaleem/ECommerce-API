namespace ECommerce.Application.Abstractions.Logging;

/// <summary>
/// Records business state changes using canonical labels only. Callers must not pass request payloads,
/// customer details, credentials, payment data, or other sensitive values.
/// </summary>
public interface IBusinessTransitionLogger
{
    void LogTransition(string aggregateType, string transitionName, string previousState, string currentState);
}
