namespace ECommerce.Application.Coupons;

using ECommerce.Domain.Coupons;

public interface ICouponLookupRepository
{
    Task<Coupon?> FindByCodeAsync(string normalizedCode, CancellationToken cancellationToken = default);
}

public sealed record CouponDefinition(
    string Code,
    bool IsActive,
    DateTimeOffset? ValidFromUtc,
    DateTimeOffset? ValidUntilUtc,
    decimal MinimumOrderSubtotal,
    int? MaximumRedemptions,
    int RedemptionCount);

public sealed record CouponValidationContext(
    string Code,
    decimal OrderSubtotal,
    DateTimeOffset NowUtc);

public enum CouponValidationFailure
{
    None,
    CodeMismatch,
    Inactive,
    NotStarted,
    Expired,
    MinimumSubtotalNotMet,
    RedemptionLimitReached,
    InvalidDefinition,
    InvalidContext
}

public sealed record CouponValidationResult(bool IsValid, CouponValidationFailure Failure)
{
    public static CouponValidationResult Valid() => new(true, CouponValidationFailure.None);

    public static CouponValidationResult Invalid(CouponValidationFailure failure) => new(false, failure);
}

public interface ICouponValidationService
{
    CouponValidationResult Validate(CouponDefinition coupon, CouponValidationContext context);
}

public sealed class CouponValidationService : ICouponValidationService
{
    public CouponValidationResult Validate(CouponDefinition coupon, CouponValidationContext context)
    {
        ArgumentNullException.ThrowIfNull(coupon);
        ArgumentNullException.ThrowIfNull(context);

        if (string.IsNullOrWhiteSpace(coupon.Code) || coupon.MinimumOrderSubtotal < 0m ||
            coupon.RedemptionCount < 0 || coupon.MaximumRedemptions is < 0 ||
            (coupon.ValidFromUtc is { Offset: var fromOffset } && fromOffset != TimeSpan.Zero) ||
            (coupon.ValidUntilUtc is { Offset: var untilOffset } && untilOffset != TimeSpan.Zero))
        {
            return CouponValidationResult.Invalid(CouponValidationFailure.InvalidDefinition);
        }

        if (string.IsNullOrWhiteSpace(context.Code) || context.OrderSubtotal < 0m ||
            context.NowUtc.Offset != TimeSpan.Zero)
        {
            return CouponValidationResult.Invalid(CouponValidationFailure.InvalidContext);
        }

        if (!string.Equals(coupon.Code.Trim(), context.Code.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return CouponValidationResult.Invalid(CouponValidationFailure.CodeMismatch);
        }

        if (!coupon.IsActive)
        {
            return CouponValidationResult.Invalid(CouponValidationFailure.Inactive);
        }

        if (coupon.ValidFromUtc is { } validFrom && context.NowUtc < validFrom)
        {
            return CouponValidationResult.Invalid(CouponValidationFailure.NotStarted);
        }

        if (coupon.ValidUntilUtc is { } validUntil && context.NowUtc > validUntil)
        {
            return CouponValidationResult.Invalid(CouponValidationFailure.Expired);
        }

        if (context.OrderSubtotal < coupon.MinimumOrderSubtotal)
        {
            return CouponValidationResult.Invalid(CouponValidationFailure.MinimumSubtotalNotMet);
        }

        if (coupon.MaximumRedemptions is { } maximum && coupon.RedemptionCount >= maximum)
        {
            return CouponValidationResult.Invalid(CouponValidationFailure.RedemptionLimitReached);
        }

        return CouponValidationResult.Valid();
    }
}
