namespace ECommerce.Domain.Coupons;

public enum CouponUsageStatus
{
    Reserved,
    Released
}

public sealed class CouponUsage
{
    private CouponUsage() { }

    private CouponUsage(Guid couponId, Guid orderId, Guid userId, string codeSnapshot, decimal discountAmount, DateTimeOffset usedAtUtc)
    {
        Id = Guid.NewGuid();
        CouponId = couponId;
        OrderId = orderId;
        UserId = userId;
        CodeSnapshot = codeSnapshot;
        DiscountAmount = discountAmount;
        UsedAtUtc = usedAtUtc;
        Status = CouponUsageStatus.Reserved;
    }

    public Guid Id { get; private set; }
    public Guid CouponId { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid UserId { get; private set; }
    public string CodeSnapshot { get; private set; } = string.Empty;
    public decimal DiscountAmount { get; private set; }
    public DateTimeOffset UsedAtUtc { get; private set; }
    public CouponUsageStatus Status { get; private set; }
    public DateTimeOffset? ReleasedAtUtc { get; private set; }

    public static CouponUsage Reserve(
        Guid couponId,
        Guid orderId,
        Guid userId,
        string codeSnapshot,
        decimal discountAmount,
        DateTimeOffset usedAtUtc)
    {
        if (couponId == Guid.Empty || orderId == Guid.Empty || userId == Guid.Empty)
            throw new ArgumentException("Coupon, order, and user are required.");
        if (string.IsNullOrWhiteSpace(codeSnapshot) || codeSnapshot.Length > 64)
            throw new ArgumentException("A coupon code snapshot is required.", nameof(codeSnapshot));
        if (discountAmount < 0m || decimal.Round(discountAmount, 2) != discountAmount)
            throw new ArgumentOutOfRangeException(nameof(discountAmount));
        if (usedAtUtc.Offset != TimeSpan.Zero)
            throw new ArgumentException("Coupon usage time must be UTC.", nameof(usedAtUtc));

        return new CouponUsage(couponId, orderId, userId, codeSnapshot, discountAmount, usedAtUtc);
    }

    public void Release(DateTimeOffset releasedAtUtc)
    {
        if (Status != CouponUsageStatus.Reserved)
            throw new InvalidCouponUsageTransitionException(Status);
        if (releasedAtUtc.Offset != TimeSpan.Zero || releasedAtUtc < UsedAtUtc)
            throw new ArgumentException("Coupon release time must be UTC and cannot precede usage.", nameof(releasedAtUtc));
        Status = CouponUsageStatus.Released;
        ReleasedAtUtc = releasedAtUtc;
    }
}

public sealed class InvalidCouponUsageTransitionException : Exception
{
    public InvalidCouponUsageTransitionException(CouponUsageStatus current)
        : base($"Cannot release coupon usage in {current} state.") { }
}
