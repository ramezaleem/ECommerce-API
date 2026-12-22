namespace ECommerce.Domain.Inventory;

public enum InventoryTransactionReason
{
    OrderReservation,
    OrderCancellation,
    ReturnRestock
}

public sealed class InventoryTransaction
{
    private InventoryTransaction() { }

    private InventoryTransaction(
        Guid productId,
        Guid orderId,
        Guid actorUserId,
        int quantityDelta,
        InventoryTransactionReason reason,
        DateTimeOffset createdAtUtc,
        Guid? returnRequestId)
    {
        Id = Guid.NewGuid();
        ProductId = productId;
        OrderId = orderId;
        ActorUserId = actorUserId;
        QuantityDelta = quantityDelta;
        Reason = reason;
        CreatedAtUtc = createdAtUtc;
        ReturnRequestId = returnRequestId;
    }

    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid ActorUserId { get; private set; }
    public int QuantityDelta { get; private set; }
    public InventoryTransactionReason Reason { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public Guid? ReturnRequestId { get; private set; }

    public static InventoryTransaction Create(
        Guid productId,
        Guid orderId,
        Guid actorUserId,
        int quantityDelta,
        InventoryTransactionReason reason,
        DateTimeOffset createdAtUtc,
        Guid? returnRequestId = null)
    {
        if (productId == Guid.Empty || orderId == Guid.Empty || actorUserId == Guid.Empty)
            throw new ArgumentException("Product, order, and actor are required.");
        if (quantityDelta is 0 or < -99 or > 99)
            throw new ArgumentOutOfRangeException(nameof(quantityDelta));
        var isReturnRestock = reason == InventoryTransactionReason.ReturnRestock;
        if (reason == InventoryTransactionReason.OrderReservation && quantityDelta >= 0 ||
            reason != InventoryTransactionReason.OrderReservation && quantityDelta <= 0 ||
            isReturnRestock && (returnRequestId is null || returnRequestId == Guid.Empty) ||
            !isReturnRestock && returnRequestId is not null ||
            !Enum.IsDefined(reason))
            throw new ArgumentException("Inventory change direction does not match its reason.", nameof(reason));
        if (createdAtUtc.Offset != TimeSpan.Zero)
            throw new ArgumentException("Inventory transaction time must be UTC.", nameof(createdAtUtc));

        return new InventoryTransaction(productId, orderId, actorUserId, quantityDelta, reason, createdAtUtc, returnRequestId);
    }
}
