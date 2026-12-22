using ECommerce.Application.Features.Orders.Cancel;
using ECommerce.Domain.Orders;

namespace ECommerce.ApiTests;

public sealed class CancelOrderTests
{
    private static readonly DateTimeOffset Now = new(2030, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Cancels_owned_pending_order_and_returns_new_status()
    {
        var order = CreateOrder();
        var service = new CancelOrderService(new FakeRepository(order), new FixedTimeProvider());

        var result = await service.CancelAsync(order.Id, order.UserAccountId);

        Assert.Equal(order.Id, result.OrderId);
        Assert.Equal(OrderStatus.Cancelled, result.Status);
        Assert.Equal(Now, result.UpdatedAtUtc);
        Assert.Equal(OrderStatus.Cancelled, order.StatusHistory.OrderBy(item => item.Sequence).Last().ToStatus);
    }

    [Fact]
    public async Task Rejects_duplicate_cancellation_without_a_second_inventory_release()
    {
        var order = CreateOrder();
        order.Cancel(Now);
        var service = new CancelOrderService(new FakeRepository(order), new FixedTimeProvider());

        var exception = await Assert.ThrowsAsync<OrderCancellationException>(() =>
            service.CancelAsync(order.Id, order.UserAccountId));

        Assert.Equal(OrderCancellationFailure.OrderCannotBeCancelled, exception.Failure);
        Assert.Equal(2, order.StatusHistory.Count);
    }

    [Fact]
    public async Task Rejects_missing_identifiers()
    {
        var service = new CancelOrderService(new FakeRepository(CreateOrder()), new FixedTimeProvider());

        var exception = await Assert.ThrowsAsync<OrderCancellationException>(() =>
            service.CancelAsync(Guid.Empty, Guid.NewGuid()));

        Assert.Equal(OrderCancellationFailure.InvalidUser, exception.Failure);
    }

    private static Order CreateOrder() => Order.Create(
        Guid.NewGuid(),
        new OrderShippingAddressSnapshot("Name", "5550100", "Street", null, "City", null, "10000", "US"),
        [new OrderItemInput(Guid.NewGuid(), "Product", 10m, 2)],
        20m, 0m, 0m, 0m, 0m, Now.AddMinutes(-5));

    private sealed class FakeRepository(Order order) : IOrderCancellationRepository
    {
        public Task<Order> CancelAsync(
            Guid orderId,
            Guid userId,
            DateTimeOffset cancelledAtUtc,
            CancellationToken cancellationToken = default)
        {
            if (orderId != order.Id || userId != order.UserAccountId)
            {
                throw new OrderCancellationException(OrderCancellationFailure.OrderNotFound);
            }

            if (order.Status != OrderStatus.PendingPayment)
            {
                throw new OrderCancellationException(OrderCancellationFailure.OrderCannotBeCancelled);
            }

            order.Cancel(cancelledAtUtc);
            return Task.FromResult(order);
        }
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
