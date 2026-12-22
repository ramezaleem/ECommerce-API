using ECommerce.Application.Features.Orders.Details;
using ECommerce.Domain.Orders;

namespace ECommerce.ApiTests;

public sealed class OrderDetailsTests
{
    [Fact]
    public async Task Returns_saved_address_item_and_price_snapshots()
    {
        var order = Order.Create(
            Guid.NewGuid(),
            new OrderShippingAddressSnapshot("Recipient at order time", "5550100", "Old address", "Unit 2", "City", "State", "10000", "US"),
            [new OrderItemInput(Guid.NewGuid(), "Product name at order time", 12.50m, 2)],
            25m, 0m, 5m, 2m, 1m,
            new DateTimeOffset(2030, 11, 1, 8, 0, 0, TimeSpan.Zero));
        var service = new OrderDetailsService(new FakeRepository(order));

        var result = await service.GetAsync(order.Id, order.UserAccountId);

        Assert.Equal(order.Id, result.OrderId);
        Assert.Equal("Old address", result.ShippingAddress.AddressLine1);
        Assert.Equal(12.50m, Assert.Single(result.Items).UnitPrice);
        Assert.Equal("Product name at order time", result.Items[0].ProductName);
        Assert.Equal(33m, result.Total);
    }

    [Fact]
    public async Task Does_not_return_missing_or_foreign_order_details()
    {
        var service = new OrderDetailsService(new FakeRepository(null));

        await Assert.ThrowsAsync<OrderDetailsNotFoundException>(() => service.GetAsync(Guid.NewGuid(), Guid.NewGuid()));
        await Assert.ThrowsAsync<OrderDetailsNotFoundException>(() => service.GetAsync(Guid.Empty, Guid.NewGuid()));
    }

    private sealed class FakeRepository(Order? order) : IOrderDetailsRepository
    {
        public Task<Order?> FindForOwnerAsync(
            Guid orderId,
            Guid userId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<Order?>(order?.Id == orderId && order.UserAccountId == userId ? order : null);
    }
}
