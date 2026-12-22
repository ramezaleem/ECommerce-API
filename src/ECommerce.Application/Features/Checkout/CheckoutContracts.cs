using FluentValidation;

namespace ECommerce.Application.Features.Checkout;

public sealed record CheckoutRequest(
    Guid ShippingAddressId,
    Guid? SavedPaymentMethodId,
    string? CouponCode);

public enum CheckoutStatus
{
    PendingPayment,
    Confirmed,
    PaymentFailed,
    Cancelled,
    Processing,
    Shipped,
    Delivered
}

public sealed record CheckoutItemResponse(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

public sealed record CheckoutResponse(
    Guid OrderId,
    CheckoutStatus Status,
    IReadOnlyList<CheckoutItemResponse> Items,
    decimal Subtotal,
    decimal Discount,
    decimal Shipping,
    decimal Tax,
    decimal ServiceCharge,
    decimal Total,
    DateTimeOffset CreatedAtUtc);

public sealed class CheckoutRequestValidator : AbstractValidator<CheckoutRequest>
{
    public CheckoutRequestValidator()
    {
        RuleFor(request => request.ShippingAddressId)
            .NotEmpty();

        RuleFor(request => request.SavedPaymentMethodId)
            .Must(paymentMethodId => paymentMethodId is null || paymentMethodId != Guid.Empty)
            .WithMessage("Saved payment method ID must be a non-empty GUID when provided.");

        RuleFor(request => request.CouponCode)
            .Must(couponCode => couponCode is null || !string.IsNullOrWhiteSpace(couponCode))
            .WithMessage("Coupon code cannot be blank when provided.")
            .MaximumLength(64)
            .When(request => request.CouponCode is not null);

    }
}

public enum CheckoutValidationFailure
{
    InvalidRequest,
    ShippingAddressNotFound,
    CartIsEmpty,
    CartItemUnavailable,
    SavedPaymentMethodNotFound,
    SavedPaymentMethodExpired,
    CouponNotFound,
    CouponInvalid
}

public sealed record CheckoutValidationResult(
    bool CanProceed,
    IReadOnlyList<CheckoutValidationFailure> Failures,
    ECommerce.Application.Features.Cart.Get.CurrentCartResponse? Cart);
