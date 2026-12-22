namespace ECommerce.Domain.Coupons;

public enum CouponDiscountKind
{
    FixedAmount,
    Percentage
}

public sealed class Coupon
{
    private Coupon() { }

    private Coupon(
        string code,
        CouponDiscountKind discountKind,
        decimal discountValue,
        DateTimeOffset? validFromUtc,
        DateTimeOffset? validUntilUtc,
        decimal minimumOrderSubtotal,
        int? maximumRedemptions)
    {
        Id = Guid.NewGuid();
        Code = NormalizeCode(code);
        DiscountKind = discountKind;
        DiscountValue = discountValue;
        ValidFromUtc = validFromUtc;
        ValidUntilUtc = validUntilUtc;
        MinimumOrderSubtotal = minimumOrderSubtotal;
        MaximumRedemptions = maximumRedemptions;
        IsActive = true;
        Version = Guid.NewGuid();
    }

    public Guid Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public CouponDiscountKind DiscountKind { get; private set; }
    public decimal DiscountValue { get; private set; }
    public DateTimeOffset? ValidFromUtc { get; private set; }
    public DateTimeOffset? ValidUntilUtc { get; private set; }
    public decimal MinimumOrderSubtotal { get; private set; }
    public int? MaximumRedemptions { get; private set; }
    public int RedemptionCount { get; private set; }
    public bool IsActive { get; private set; }
    public Guid Version { get; private set; }

    public static Coupon Create(
        string code,
        CouponDiscountKind discountKind,
        decimal discountValue,
        DateTimeOffset? validFromUtc,
        DateTimeOffset? validUntilUtc,
        decimal minimumOrderSubtotal,
        int? maximumRedemptions)
    {
        Validate(code, discountKind, discountValue, validFromUtc, validUntilUtc, minimumOrderSubtotal, maximumRedemptions);
        return new Coupon(code.Trim(), discountKind, discountValue, validFromUtc, validUntilUtc, minimumOrderSubtotal, maximumRedemptions);
    }

    public void Update(
        Guid expectedVersion,
        string code,
        CouponDiscountKind discountKind,
        decimal discountValue,
        DateTimeOffset? validFromUtc,
        DateTimeOffset? validUntilUtc,
        decimal minimumOrderSubtotal,
        int? maximumRedemptions)
    {
        EnsureVersion(expectedVersion);
        Validate(code, discountKind, discountValue, validFromUtc, validUntilUtc, minimumOrderSubtotal, maximumRedemptions);
        if (maximumRedemptions is { } maximum && maximum < RedemptionCount)
            throw new ArgumentOutOfRangeException(nameof(maximumRedemptions), "Maximum redemptions cannot be lower than the number already used.");
        Code = NormalizeCode(code);
        DiscountKind = discountKind;
        DiscountValue = discountValue;
        ValidFromUtc = validFromUtc;
        ValidUntilUtc = validUntilUtc;
        MinimumOrderSubtotal = minimumOrderSubtotal;
        MaximumRedemptions = maximumRedemptions;
        Version = Guid.NewGuid();
    }

    public void Deactivate(Guid expectedVersion)
    {
        EnsureVersion(expectedVersion);
        IsActive = false;
        Version = Guid.NewGuid();
    }

    private void EnsureVersion(Guid expectedVersion)
    {
        if (expectedVersion == Guid.Empty || expectedVersion != Version)
        {
            throw new CouponConcurrencyException();
        }
    }

    private static void Validate(
        string code,
        CouponDiscountKind discountKind,
        decimal discountValue,
        DateTimeOffset? validFromUtc,
        DateTimeOffset? validUntilUtc,
        decimal minimumOrderSubtotal,
        int? maximumRedemptions)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length is < 3 or > 64 ||
            code.Trim().Any(character => !char.IsAsciiLetterOrDigit(character) && character != '-'))
            throw new ArgumentException("Coupon code must be 3 to 64 ASCII letters, digits, or hyphens.", nameof(code));

        if (!Enum.IsDefined(discountKind)) throw new ArgumentOutOfRangeException(nameof(discountKind));
        if (discountValue <= 0m || discountValue > 999_999_999_999_999_999.99m || decimal.Round(discountValue, 2) != discountValue)
            throw new ArgumentOutOfRangeException(nameof(discountValue));
        if (discountKind == CouponDiscountKind.Percentage && discountValue > 100m)
            throw new ArgumentOutOfRangeException(nameof(discountValue), "Percentage discount cannot exceed 100.");
        if (minimumOrderSubtotal < 0m || minimumOrderSubtotal > 999_999_999_999_999_999.99m ||
            decimal.Round(minimumOrderSubtotal, 2) != minimumOrderSubtotal)
            throw new ArgumentOutOfRangeException(nameof(minimumOrderSubtotal));
        if (maximumRedemptions is <= 0) throw new ArgumentOutOfRangeException(nameof(maximumRedemptions));
        if ((validFromUtc is { Offset: var fromOffset } && fromOffset != TimeSpan.Zero) ||
            (validUntilUtc is { Offset: var untilOffset } && untilOffset != TimeSpan.Zero))
            throw new ArgumentException("Coupon validity timestamps must be UTC.");
        if (validFromUtc is { } from && validUntilUtc is { } until && until <= from)
            throw new ArgumentException("Coupon end time must be after its start time.");
    }

    private static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();
}

public sealed class CouponConcurrencyException : Exception
{
    public CouponConcurrencyException() : base("Coupon changed since it was read. Reload it and retry.") { }
}
