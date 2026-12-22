using ECommerce.Domain.Orders;

namespace ECommerce.Application.Features.Orders.Cancel;

public sealed record CancelOrderResponse(Guid OrderId, OrderStatus Status, DateTimeOffset UpdatedAtUtc);

public enum OrderCancellationFailure
{
    InvalidUser,
    OrderNotFound,
    OrderCannotBeCancelled,
    InventoryRestoreConflict,
    CouponReleaseConflict
}

public sealed class OrderCancellationException : Exception
{
    public OrderCancellationException(OrderCancellationFailure failure)
        : base($"Order cancellation failed: {failure}.") => Failure = failure;

    public OrderCancellationFailure Failure { get; }
}

public interface IOrderCancellationRepository
{
    Task<Order> CancelAsync(
        Guid orderId,
        Guid userId,
        DateTimeOffset cancelledAtUtc,
        CancellationToken cancellationToken = default);
}

public interface ICancelOrderService
{
    Task<CancelOrderResponse> CancelAsync(
        Guid orderId,
        Guid userId,
        CancellationToken cancellationToken = default);
}

public sealed class CancelOrderService : ICancelOrderService
{
    private readonly IOrderCancellationRepository _repository;
    private readonly TimeProvider _clock;

    public CancelOrderService(IOrderCancellationRepository repository, TimeProvider clock)
    {
        _repository = repository;
        _clock = clock;
    }

    public async Task<CancelOrderResponse> CancelAsync(
        Guid orderId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (orderId == Guid.Empty || userId == Guid.Empty)
        {
            throw new OrderCancellationException(OrderCancellationFailure.InvalidUser);
        }

        var order = await _repository.CancelAsync(orderId, userId, _clock.GetUtcNow(), cancellationToken);
        return new CancelOrderResponse(order.Id, order.Status, order.UpdatedAtUtc);
    }
}
