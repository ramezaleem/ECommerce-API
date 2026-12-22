using FluentValidation;

namespace ECommerce.Application.Behaviors;

/// <summary>
/// Runs all FluentValidation validators before the request handler and prevents invalid requests from reaching it.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse> where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> HandleAsync(
        TRequest request,
        Func<CancellationToken, Task<TResponse>> next,
        CancellationToken cancellationToken = default)
    {
        var failures = new List<FluentValidation.Results.ValidationFailure>();
        var context = new ValidationContext<TRequest>(request);

        foreach (var validator in _validators)
        {
            var result = await validator.ValidateAsync(context, cancellationToken);
            failures.AddRange(result.Errors.Where(failure => failure is not null));
        }

        if (failures.Count > 0)
            throw new RequestValidationException(failures);

        return await next(cancellationToken);
    }
}

/// <summary>
/// Validation errors safe to return to the caller as a 400 ValidationProblemDetails response.
/// </summary>
public sealed class RequestValidationException : Exception
{
    public RequestValidationException(IEnumerable<FluentValidation.Results.ValidationFailure> failures)
        : base("One or more request validation errors occurred.")
    {
        Errors = failures
            .GroupBy(failure => failure.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(failure => failure.ErrorMessage).Distinct().ToArray());
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}
