using ECommerce.Domain.Orders;

namespace ECommerce.Application.Features.Orders.History;

public sealed record OrderStatusHistoryResponse(
    int Sequence,
    OrderStatus? FromStatus,
    OrderStatus ToStatus,
    DateTimeOffset ChangedAtUtc,
    Guid? ChangedByUserId);

public interface IOrderStatusHistoryRepository
{
    Task<IReadOnlyList<OrderStatusHistory>?> FindForOwnerAsync(
        Guid orderId,
        Guid userId,
        CancellationToken cancellationToken = default);
}

public sealed class OrderHistoryNotFoundException : Exception
{
    public OrderHistoryNotFoundException() : base("Order was not found for the authenticated user.") { }
}

public interface IOrderStatusHistoryService
{
    Task<IReadOnlyList<OrderStatusHistoryResponse>> GetAsync(
        Guid orderId,
        Guid userId,
        CancellationToken cancellationToken = default);
}

public sealed class OrderStatusHistoryService : IOrderStatusHistoryService
{
    private readonly IOrderStatusHistoryRepository _repository;

    public OrderStatusHistoryService(IOrderStatusHistoryRepository repository) => _repository = repository;

    public async Task<IReadOnlyList<OrderStatusHistoryResponse>> GetAsync(
        Guid orderId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (orderId == Guid.Empty || userId == Guid.Empty)
        {
            throw new OrderHistoryNotFoundException();
        }

        var history = await _repository.FindForOwnerAsync(orderId, userId, cancellationToken)
            ?? throw new OrderHistoryNotFoundException();

        return history
            .OrderBy(item => item.Sequence)
            .Select(item => new OrderStatusHistoryResponse(
                item.Sequence,
                item.FromStatus,
                item.ToStatus,
                item.ChangedAtUtc,
                item.ChangedByUserId))
            .ToArray();
    }
}
