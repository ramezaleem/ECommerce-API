using ECommerce.Domain.Inventory;

namespace ECommerce.ApiTests;

public sealed class InventoryTransactionTests
{
    [Fact]
    public void Creates_signed_audit_rows_for_reservation_and_release()
    {
        var at = new DateTimeOffset(2031, 2, 3, 4, 5, 6, TimeSpan.Zero);
        var productId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var reservation = InventoryTransaction.Create(
            productId, orderId, actorId, -4, InventoryTransactionReason.OrderReservation, at);
        var release = InventoryTransaction.Create(
            productId, orderId, actorId, 4, InventoryTransactionReason.OrderCancellation, at);
        var returnRequestId = Guid.NewGuid();
        var returnRestock = InventoryTransaction.Create(
            productId, orderId, actorId, 2, InventoryTransactionReason.ReturnRestock, at, returnRequestId);

        Assert.Equal(-4, reservation.QuantityDelta);
        Assert.Equal(InventoryTransactionReason.OrderReservation, reservation.Reason);
        Assert.Equal(4, release.QuantityDelta);
        Assert.Equal(InventoryTransactionReason.OrderCancellation, release.Reason);
        Assert.Equal(returnRequestId, returnRestock.ReturnRequestId);
        Assert.Equal(InventoryTransactionReason.ReturnRestock, returnRestock.Reason);
    }

    [Theory]
    [InlineData(0, InventoryTransactionReason.OrderReservation)]
    [InlineData(2, InventoryTransactionReason.OrderReservation)]
    [InlineData(-2, InventoryTransactionReason.OrderCancellation)]
    public void Rejects_zero_or_wrong_direction_audit_entries(int quantityDelta, InventoryTransactionReason reason)
    {
        Assert.ThrowsAny<ArgumentException>(() => InventoryTransaction.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), quantityDelta, reason,
            new DateTimeOffset(2031, 2, 3, 4, 5, 6, TimeSpan.Zero)));
    }

    [Fact]
    public void Return_restock_requires_a_return_request_id()
    {
        Assert.Throws<ArgumentException>(() => InventoryTransaction.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, InventoryTransactionReason.ReturnRestock,
            new DateTimeOffset(2031, 2, 3, 4, 5, 6, TimeSpan.Zero)));
    }
}
