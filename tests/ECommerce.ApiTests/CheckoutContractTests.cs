using ECommerce.Application.Features.Checkout;

namespace ECommerce.ApiTests;

public sealed class CheckoutContractTests
{
    private readonly CheckoutRequestValidator _validator = new();

    [Fact]
    public void Accepts_required_shipping_address_and_optional_coupon_or_payment_method()
    {
        var result = _validator.Validate(new CheckoutRequest(Guid.NewGuid(), null, "SAVE10"));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(true, false, "SAVE10", false)]
    [InlineData(false, true, "SAVE10", false)]
    [InlineData(false, false, "", false)]
    [InlineData(false, false, "A coupon code that is longer than the supported checkout contract limit", true)]
    public void Rejects_invalid_checkout_request(
        bool emptyAddress,
        bool emptyPaymentMethod,
        string? couponCode,
        bool expectInvalidCoupon)
    {
        var request = new CheckoutRequest(
            emptyAddress ? Guid.Empty : Guid.NewGuid(),
            emptyPaymentMethod ? Guid.Empty : null,
            couponCode);

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
        if (expectInvalidCoupon)
        {
            Assert.Contains(result.Errors, error => error.PropertyName == nameof(CheckoutRequest.CouponCode));
        }
    }

    [Fact]
    public void Response_contract_carries_order_and_pricing_snapshot()
    {
        var orderId = Guid.NewGuid();
        var response = new CheckoutResponse(
            orderId,
            CheckoutStatus.PendingPayment,
            [new CheckoutItemResponse(Guid.NewGuid(), "Item", 10m, 2, 20m)],
            20m,
            2m,
            0m,
            0m,
            0m,
            18m,
            DateTimeOffset.UtcNow);

        Assert.Equal(orderId, response.OrderId);
        Assert.Equal(CheckoutStatus.PendingPayment, response.Status);
        Assert.Equal(18m, response.Total);
        Assert.Single(response.Items);
    }
}
