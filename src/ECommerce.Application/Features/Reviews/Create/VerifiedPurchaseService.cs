using ECommerce.Domain.Orders;

namespace ECommerce.Application.Features.Reviews.Create;

public sealed record VerifiedPurchaseEvidence(OrderStatus OrderStatus, bool ContainsProduct);

public enum VerifiedPurchaseFailure
{
    None,
    OrderNotFound,
    ProductNotPurchased,
    OrderNotPaid
}

public sealed record VerifiedPurchaseResult(bool IsVerified, VerifiedPurchaseFailure Failure)
{
    public static VerifiedPurchaseResult Verified() => new(true, VerifiedPurchaseFailure.None);
    public static VerifiedPurchaseResult Rejected(VerifiedPurchaseFailure failure) => new(false, failure);
}

public interface IVerifiedPurchaseRepository
{
    Task<VerifiedPurchaseEvidence?> FindEvidenceAsync(Guid userId, Guid orderId, Guid productId, CancellationToken cancellationToken = default);
}

public interface IVerifiedPurchaseService
{
    Task<VerifiedPurchaseResult> VerifyAsync(Guid userId, Guid orderId, Guid productId, CancellationToken cancellationToken = default);
}

public sealed class VerifiedPurchaseService : IVerifiedPurchaseService
{
    private readonly IVerifiedPurchaseRepository _repository;

    public VerifiedPurchaseService(IVerifiedPurchaseRepository repository) => _repository = repository;

    public async Task<VerifiedPurchaseResult> VerifyAsync(Guid userId, Guid orderId, Guid productId, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || orderId == Guid.Empty || productId == Guid.Empty)
            return VerifiedPurchaseResult.Rejected(VerifiedPurchaseFailure.OrderNotFound);

        var evidence = await _repository.FindEvidenceAsync(userId, orderId, productId, cancellationToken);
        if (evidence is null)
            return VerifiedPurchaseResult.Rejected(VerifiedPurchaseFailure.OrderNotFound);
        if (!evidence.ContainsProduct)
            return VerifiedPurchaseResult.Rejected(VerifiedPurchaseFailure.ProductNotPurchased);
        if (evidence.OrderStatus is not (OrderStatus.Confirmed or OrderStatus.Processing or OrderStatus.Shipped or OrderStatus.Delivered))
            return VerifiedPurchaseResult.Rejected(VerifiedPurchaseFailure.OrderNotPaid);

        return VerifiedPurchaseResult.Verified();
    }
}
