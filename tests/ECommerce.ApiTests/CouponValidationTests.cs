using ECommerce.Application.Coupons;

namespace ECommerce.ApiTests;

public sealed class CouponValidationTests
{
    private static readonly DateTimeOffset Now = new(2030, 5, 10, 12, 0, 0, TimeSpan.Zero);
    private readonly CouponValidationService _service = new();

    [Fact]
    public void Accepts_active_coupon_at_inclusive_bounds_when_order_meets_minimum()
    {
        var coupon = new CouponDefinition(" SAVE10 ", true, Now, Now, 50m, 10, 9);

        var result = _service.Validate(coupon, new CouponValidationContext("save10", 50m, Now));

        Assert.True(result.IsValid);
        Assert.Equal(CouponValidationFailure.None, result.Failure);
    }

    [Theory]
    [InlineData(false, 100, 0, CouponValidationFailure.Inactive)]
    [InlineData(true, 49, 0, CouponValidationFailure.MinimumSubtotalNotMet)]
    [InlineData(true, 100, 10, CouponValidationFailure.RedemptionLimitReached)]
    public void Rejects_coupon_when_a_business_rule_fails(
        bool active,
        decimal subtotal,
        int redemptionCount,
        CouponValidationFailure expectedFailure)
    {
        var coupon = new CouponDefinition("SAVE10", active, null, null, 50m, 10, redemptionCount);

        var result = _service.Validate(coupon, new CouponValidationContext("SAVE10", subtotal, Now));

        Assert.False(result.IsValid);
        Assert.Equal(expectedFailure, result.Failure);
    }

    [Fact]
    public void Rejects_coupon_outside_its_time_window()
    {
        var coupon = new CouponDefinition("SAVE10", true, Now.AddMinutes(1), Now.AddDays(1), 0m, null, 0);

        var result = _service.Validate(coupon, new CouponValidationContext("SAVE10", 100m, Now));

        Assert.Equal(CouponValidationFailure.NotStarted, result.Failure);
    }

    [Fact]
    public void Rejects_invalid_context_and_definition()
    {
        var invalidCoupon = new CouponDefinition("SAVE10", true, null, null, -1m, null, 0);
        var validCoupon = new CouponDefinition("SAVE10", true, null, null, 0m, null, 0);

        Assert.Equal(
            CouponValidationFailure.InvalidDefinition,
            _service.Validate(invalidCoupon, new CouponValidationContext("SAVE10", 100m, Now)).Failure);
        Assert.Equal(
            CouponValidationFailure.InvalidContext,
            _service.Validate(validCoupon, new CouponValidationContext("SAVE10", -1m, Now)).Failure);
    }
}
