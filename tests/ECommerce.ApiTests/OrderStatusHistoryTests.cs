using ECommerce.Application.Features.Orders.History;
using ECommerce.Domain.Orders;
using ECommerce.API.Controllers;
using ECommerce.API.Authorization;
using Microsoft.AspNetCore.Authorization;

namespace ECommerce.ApiTests;

public sealed class OrderStatusHistoryTests
{
    [Fact]
    public async Task Returns_status_history_in_sequence_order()
    {
        var service = new OrderStatusHistoryService(new FakeRepository(
        [
            CreateHistory(2, OrderStatus.PendingPayment, OrderStatus.Confirmed),
            CreateHistory(1, null, OrderStatus.PendingPayment)
        ]));

        var history = await service.GetAsync(Guid.NewGuid(), Guid.NewGuid());

        Assert.Equal(2, history.Count);
        Assert.Equal(1, history[0].Sequence);
        Assert.Equal(OrderStatus.PendingPayment, history[0].ToStatus);
        Assert.Equal(2, history[1].Sequence);
        Assert.Equal(OrderStatus.Confirmed, history[1].ToStatus);
    }

    [Fact]
    public async Task Does_not_expose_missing_or_foreign_order_history()
    {
        var service = new OrderStatusHistoryService(new FakeRepository(null));

        await Assert.ThrowsAsync<OrderHistoryNotFoundException>(() => service.GetAsync(Guid.NewGuid(), Guid.NewGuid()));
        await Assert.ThrowsAsync<OrderHistoryNotFoundException>(() => service.GetAsync(Guid.Empty, Guid.NewGuid()));
    }

    [Fact]
    public void History_endpoint_requires_authenticated_order_owner_policy()
    {
        var authorization = Assert.Single(
            typeof(OrdersController).GetCustomAttributes(typeof(AuthorizeAttribute), true)
                .Cast<AuthorizeAttribute>());

        Assert.Equal(AuthorizationPolicies.CartOwner, authorization.Policy);
    }

    private static OrderStatusHistory CreateHistory(int sequence, OrderStatus? from, OrderStatus to)
    {
        var createdAt = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var order = Order.Create(
            Guid.NewGuid(),
            new OrderShippingAddressSnapshot("Name", "Phone", "Address", null, "City", null, "10000", "US"),
            [new OrderItemInput(Guid.NewGuid(), "Product", 1m, 1)],
            1m, 0m, 0m, 0m, 0m,
            createdAt);

        if (sequence == 2 && to == OrderStatus.Confirmed)
        {
            order.ConfirmPayment(createdAt.AddMinutes(1));
        }

        return order.StatusHistory
            .FirstOrDefault(item => item.Sequence == sequence && item.FromStatus == from && item.ToStatus == to)
            ?? throw new InvalidOperationException("Fixture history entry was not created.");
    }

    private sealed class FakeRepository(IReadOnlyList<OrderStatusHistory>? history) : IOrderStatusHistoryRepository
    {
        public Task<IReadOnlyList<OrderStatusHistory>?> FindForOwnerAsync(
            Guid orderId,
            Guid userId,
            CancellationToken cancellationToken = default) => Task.FromResult(history);
    }
}
