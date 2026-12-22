using ECommerce.Domain.Orders;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.ApiTests;

public sealed class OrderEntityTests
{
    private static readonly DateTimeOffset CreatedAt = new(2030, 8, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Creates_order_with_immutable_address_and_item_price_snapshots()
    {
        var order = CreateOrder();

        Assert.Equal(OrderStatus.PendingPayment, order.Status);
        Assert.Equal("Original recipient", order.ShippingRecipientName);
        Assert.Equal("Snapshot product", Assert.Single(order.Items).ProductName);
        Assert.Equal(30m, order.Subtotal);
        Assert.Equal(29m, order.Total);
        Assert.Collection(order.StatusHistory,
            initial =>
            {
                Assert.Null(initial.FromStatus);
                Assert.Equal(OrderStatus.PendingPayment, initial.ToStatus);
                Assert.Equal(1, initial.Sequence);
            });
    }

    [Theory]
    [InlineData(31, 1, 0, 0, 0)]
    [InlineData(30, 31, 0, 0, 0)]
    [InlineData(30, 0, -1, 0, 0)]
    public void Rejects_inconsistent_or_invalid_order_amounts(
        decimal subtotal,
        decimal discount,
        decimal shipping,
        decimal tax,
        decimal serviceCharge)
    {
        Assert.ThrowsAny<ArgumentException>(() => Order.Create(
            Guid.NewGuid(),
            Address(),
            [new OrderItemInput(Guid.NewGuid(), "Snapshot product", 10m, 3)],
            subtotal,
            discount,
            shipping,
            tax,
            serviceCharge,
            CreatedAt));
    }

    [Fact]
    public void Allows_only_one_transition_from_pending_payment()
    {
        var order = CreateOrder();
        order.ConfirmPayment(CreatedAt.AddMinutes(1));

        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.NotEqual(Guid.Empty, order.Version);
        var finalHistory = order.StatusHistory.OrderBy(item => item.Sequence).ToArray();
        Assert.Equal(2, finalHistory.Length);
        Assert.Equal(OrderStatus.PendingPayment, finalHistory[1].FromStatus);
        Assert.Equal(OrderStatus.Confirmed, finalHistory[1].ToStatus);
        Assert.Throws<InvalidOrderStateTransitionException>(() => order.Cancel(CreatedAt.AddMinutes(2)));
        Assert.Equal(2, order.StatusHistory.Count);
    }

    [Fact]
    public void Admin_fulfillment_transitions_are_sequential_and_audited()
    {
        var order = CreateOrder();
        var adminUserId = Guid.NewGuid();
        order.ConfirmPayment(CreatedAt.AddMinutes(1));
        order.AdvanceFulfillmentStatus(OrderStatus.Processing, adminUserId, CreatedAt.AddMinutes(2));
        order.AdvanceFulfillmentStatus(OrderStatus.Shipped, adminUserId, CreatedAt.AddMinutes(3));

        var history = order.StatusHistory.OrderBy(item => item.Sequence).ToArray();
        Assert.Equal(OrderStatus.Shipped, order.Status);
        Assert.Equal(adminUserId, history[2].ChangedByUserId);
        Assert.Equal(OrderStatus.Processing, history[2].ToStatus);
        Assert.Throws<InvalidOrderStateTransitionException>(() =>
            order.AdvanceFulfillmentStatus(OrderStatus.Processing, Guid.NewGuid(), CreatedAt.AddMinutes(4)));
        Assert.Equal(4, order.StatusHistory.Count);
    }

    [Fact]
    public void Rejects_order_without_items_or_with_non_utc_timestamp()
    {
        Assert.Throws<ArgumentException>(() => Order.Create(
            Guid.NewGuid(), Address(), [], 0m, 0m, 0m, 0m, 0m, CreatedAt));
        Assert.Throws<ArgumentException>(() => Order.Create(
            Guid.NewGuid(), Address(), [new OrderItemInput(Guid.NewGuid(), "Product", 1m, 1)],
            1m, 0m, 0m, 0m, 0m, CreatedAt.ToOffset(TimeSpan.FromHours(1))));
    }

    [Fact]
    public void Ef_mapping_persists_order_items_and_money_as_snapshots()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=ECommerceModelCheck;Trusted_Connection=True")
            .Options;
        using var db = new ApplicationDbContext(options);

        var order = db.Model.FindEntityType(typeof(Order))!;
        var orderItem = db.Model.FindEntityType(typeof(OrderItem))!;

        Assert.Equal("Orders", order.GetTableName());
        Assert.Equal("OrderItems", orderItem.GetTableName());
        Assert.Equal((18, 2), (order.FindProperty(nameof(Order.Total))!.GetPrecision(), order.FindProperty(nameof(Order.Total))!.GetScale()));
        Assert.Equal((18, 2), (orderItem.FindProperty(nameof(OrderItem.UnitPrice))!.GetPrecision(), orderItem.FindProperty(nameof(OrderItem.UnitPrice))!.GetScale()));
        Assert.True(order.FindProperty(nameof(Order.Version))!.IsConcurrencyToken);
        Assert.NotNull(db.Model.FindEntityType(typeof(OrderStatusHistory))!.FindProperty(nameof(OrderStatusHistory.ChangedByUserId)));
        Assert.NotNull(order.FindNavigation(nameof(Order.Items)));
        Assert.NotNull(order.FindNavigation(nameof(Order.StatusHistory)));
        Assert.Equal("OrderStatusHistory", db.Model.FindEntityType(typeof(OrderStatusHistory))!.GetTableName());
    }

    private static Order CreateOrder() => Order.Create(
        Guid.NewGuid(),
        Address(),
        [new OrderItemInput(Guid.NewGuid(), "Snapshot product", 10m, 3)],
        30m,
        2m,
        1m,
        0m,
        0m,
        CreatedAt);

    private static OrderShippingAddressSnapshot Address() => new(
        "Original recipient", "+1 555 0100", "10 Main Street", null,
        "New York", "NY", "10001", "US");
}
