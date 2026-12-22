using ECommerce.Domain.Payments;

namespace ECommerce.Application.Features.PaymentMethods;

public interface ISavedPaymentMethodRepository
{
    Task<IReadOnlyList<SavedPaymentMethod>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<SavedPaymentMethod?> FindOwnedAsync(Guid methodId, Guid userId, CancellationToken cancellationToken = default);
    Task AddAsync(SavedPaymentMethod method, CancellationToken cancellationToken = default);
    Task DeleteAsync(SavedPaymentMethod method, CancellationToken cancellationToken = default);
}

public sealed class SavedPaymentMethodNotFoundException : Exception
{
    public SavedPaymentMethodNotFoundException() : base("Saved payment method was not found.") { }
}

public sealed class ExpiredPaymentMethodException : Exception
{
    public ExpiredPaymentMethodException() : base("An expired payment method cannot be saved.") { }
}

public interface ISavedPaymentMethodService
{
    Task<IReadOnlyList<SavedPaymentMethodResponse>> ListAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<SavedPaymentMethodResponse> AddAsync(Guid userId, SavePaymentMethodRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid userId, Guid methodId, CancellationToken cancellationToken = default);
}

public sealed class SavedPaymentMethodService : ISavedPaymentMethodService
{
    private readonly ISavedPaymentMethodRepository _repository;
    private readonly TimeProvider _clock;

    public SavedPaymentMethodService(ISavedPaymentMethodRepository repository, TimeProvider clock)
    {
        _repository = repository;
        _clock = clock;
    }

    public async Task<IReadOnlyList<SavedPaymentMethodResponse>> ListAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var methods = await _repository.ListForUserAsync(userId, cancellationToken);
        return methods.Select(ToResponse).ToArray();
    }

    public async Task<SavedPaymentMethodResponse> AddAsync(Guid userId, SavePaymentMethodRequest request, CancellationToken cancellationToken = default)
    {
        var now = _clock.GetUtcNow();
        if (request.ExpiryYear < now.Year || (request.ExpiryYear == now.Year && request.ExpiryMonth < now.Month))
            throw new ExpiredPaymentMethodException();

        var method = SavedPaymentMethod.Create(
            userId,
            request.Provider,
            request.ProviderMethodReference,
            request.Brand,
            request.Last4,
            request.ExpiryMonth,
            request.ExpiryYear,
            now);
        await _repository.AddAsync(method, cancellationToken);
        return ToResponse(method);
    }

    public async Task DeleteAsync(Guid userId, Guid methodId, CancellationToken cancellationToken = default)
    {
        var method = await _repository.FindOwnedAsync(methodId, userId, cancellationToken)
            ?? throw new SavedPaymentMethodNotFoundException();
        await _repository.DeleteAsync(method, cancellationToken);
    }

    private static SavedPaymentMethodResponse ToResponse(SavedPaymentMethod method) => new(
        method.Id,
        method.Provider,
        method.Brand,
        method.Last4,
        method.ExpiryMonth,
        method.ExpiryYear,
        method.CreatedAtUtc);
}
