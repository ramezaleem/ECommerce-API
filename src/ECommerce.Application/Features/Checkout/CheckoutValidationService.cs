using ECommerce.Application.Features.Addresses;
using ECommerce.Application.Features.Cart.Get;
using ECommerce.Application.Features.PaymentMethods;
using ECommerce.Application.Coupons;
using ECommerce.Domain.Coupons;
using FluentValidation;

namespace ECommerce.Application.Features.Checkout;

public interface ICheckoutValidationService
{
    Task<CheckoutValidationResult> ValidateAsync(
        Guid userId,
        CheckoutRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class CheckoutValidationService : ICheckoutValidationService
{
    private readonly IValidator<CheckoutRequest> _validator;
    private readonly IAddressRepository _addresses;
    private readonly ISavedPaymentMethodRepository _paymentMethods;
    private readonly IGetCurrentCartService _cartService;
    private readonly TimeProvider _clock;
    private readonly ICouponLookupRepository _coupons;
    private readonly ICouponValidationService _couponValidation;

    public CheckoutValidationService(
        IValidator<CheckoutRequest> validator,
        IAddressRepository addresses,
        ISavedPaymentMethodRepository paymentMethods,
        IGetCurrentCartService cartService,
        TimeProvider clock,
        ICouponLookupRepository coupons,
        ICouponValidationService couponValidation)
    {
        _validator = validator;
        _addresses = addresses;
        _paymentMethods = paymentMethods;
        _cartService = cartService;
        _clock = clock;
        _coupons = coupons;
        _couponValidation = couponValidation;
    }

    public async Task<CheckoutValidationResult> ValidateAsync(
        Guid userId,
        CheckoutRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (userId == Guid.Empty || !_validator.Validate(request).IsValid)
        {
            return Invalid(CheckoutValidationFailure.InvalidRequest);
        }

        var failures = new List<CheckoutValidationFailure>();
        var address = await _addresses.FindOwnedAsync(request.ShippingAddressId, userId, cancellationToken);
        if (address is null)
        {
            failures.Add(CheckoutValidationFailure.ShippingAddressNotFound);
        }

        var cart = await _cartService.GetAsync(userId, cancellationToken);
        if (cart.Items.Count == 0)
        {
            failures.Add(CheckoutValidationFailure.CartIsEmpty);
        }
        else if (cart.Items.Any(item => !item.IsAvailable || item.Quantity > item.AvailableStock))
        {
            failures.Add(CheckoutValidationFailure.CartItemUnavailable);
        }

        if (request.SavedPaymentMethodId is { } paymentMethodId)
        {
            var paymentMethod = await _paymentMethods.FindOwnedAsync(paymentMethodId, userId, cancellationToken);
            if (paymentMethod is null)
            {
                failures.Add(CheckoutValidationFailure.SavedPaymentMethodNotFound);
            }
            else
            {
                var now = _clock.GetUtcNow();
                if (paymentMethod.ExpiryYear < now.Year ||
                    (paymentMethod.ExpiryYear == now.Year && paymentMethod.ExpiryMonth < now.Month))
                {
                    failures.Add(CheckoutValidationFailure.SavedPaymentMethodExpired);
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(request.CouponCode))
        {
            var coupon = await _coupons.FindByCodeAsync(request.CouponCode.Trim().ToUpperInvariant(), cancellationToken);
            if (coupon is null)
            {
                failures.Add(CheckoutValidationFailure.CouponNotFound);
            }
            else
            {
                var couponDefinition = new CouponDefinition(
                    coupon.Code,
                    coupon.IsActive,
                    coupon.ValidFromUtc,
                    coupon.ValidUntilUtc,
                    coupon.MinimumOrderSubtotal,
                    coupon.MaximumRedemptions,
                    coupon.RedemptionCount);
                var couponResult = _couponValidation.Validate(
                    couponDefinition,
                    new CouponValidationContext(request.CouponCode, cart.EstimatedSubtotal, _clock.GetUtcNow()));
                if (!couponResult.IsValid)
                {
                    failures.Add(CheckoutValidationFailure.CouponInvalid);
                }
            }
        }

        return new CheckoutValidationResult(failures.Count == 0, failures, cart);
    }

    private static CheckoutValidationResult Invalid(CheckoutValidationFailure failure) =>
        new(false, [failure], null);
}
