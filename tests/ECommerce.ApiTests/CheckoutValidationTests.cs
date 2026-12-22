using ECommerce.Application.Features.Addresses;
using ECommerce.Application.Features.Cart.Get;
using ECommerce.Application.Features.Checkout;
using ECommerce.Application.Features.PaymentMethods;
using ECommerce.Domain.Customers;
using ECommerce.Domain.Payments;
using ECommerce.Application.Coupons;
using ECommerce.Domain.Coupons;

namespace ECommerce.ApiTests;

public sealed class CheckoutValidationTests
{
    private static readonly DateTimeOffset Now = new(2030, 6, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Allows_valid_owned_address_and_available_cart_without_optional_payment()
    {
        var userId = Guid.NewGuid();
        var addressId = Guid.NewGuid();
        var service = CreateService(
            userId,
            addressId,
            CartWith(new CurrentCartItemResponse(Guid.NewGuid(), Guid.NewGuid(), "Item", "item", 12m, 2, 24m, 5, true)));

        var result = await service.ValidateAsync(userId, new CheckoutRequest(addressId, null, null));

        Assert.True(result.CanProceed);
        Assert.Empty(result.Failures);
        Assert.Equal(24m, result.Cart!.EstimatedSubtotal);
    }

    [Fact]
    public async Task Rejects_foreign_address_and_unavailable_cart_item()
    {
        var userId = Guid.NewGuid();
        var service = CreateService(
            userId,
            Guid.NewGuid(),
            CartWith(new CurrentCartItemResponse(Guid.NewGuid(), Guid.NewGuid(), "Item", "item", 12m, 4, 48m, 2, false)));

        var result = await service.ValidateAsync(userId, new CheckoutRequest(Guid.NewGuid(), null, null));

        Assert.False(result.CanProceed);
        Assert.Contains(CheckoutValidationFailure.ShippingAddressNotFound, result.Failures);
        Assert.Contains(CheckoutValidationFailure.CartItemUnavailable, result.Failures);
    }

    [Fact]
    public async Task Rejects_coupon_when_no_coupon_source_can_verify_it()
    {
        var userId = Guid.NewGuid();
        var addressId = Guid.NewGuid();
        var service = CreateService(userId, addressId, CartWith());

        var result = await service.ValidateAsync(userId, new CheckoutRequest(addressId, null, "SAVE10"));

        Assert.Contains(CheckoutValidationFailure.CouponNotFound, result.Failures);
    }

    [Fact]
    public async Task Rejects_expired_owned_saved_payment_method()
    {
        var userId = Guid.NewGuid();
        var addressId = Guid.NewGuid();
        var expiredMethod = SavedPaymentMethod.Create(
            userId,
            "TestProvider",
            "provider-token",
            "Visa",
            "4242",
            5,
            2030,
            Now.AddYears(-1));
        var paymentMethodId = expiredMethod.Id;
        var service = CreateService(userId, addressId, CartWith(), paymentMethodId, expiredMethod);

        var result = await service.ValidateAsync(userId, new CheckoutRequest(addressId, paymentMethodId, null));

        Assert.Contains(CheckoutValidationFailure.SavedPaymentMethodExpired, result.Failures);
    }

    [Fact]
    public async Task Rejects_empty_cart_and_invalid_request_without_repository_access()
    {
        var userId = Guid.NewGuid();
        var addressId = Guid.NewGuid();
        var service = CreateService(userId, addressId, CartWith());

        var emptyCart = await service.ValidateAsync(userId, new CheckoutRequest(addressId, null, null));
        var invalidRequest = await service.ValidateAsync(userId, new CheckoutRequest(Guid.Empty, null, null));

        Assert.Contains(CheckoutValidationFailure.CartIsEmpty, emptyCart.Failures);
        Assert.Contains(CheckoutValidationFailure.InvalidRequest, invalidRequest.Failures);
    }

    private static CheckoutValidationService CreateService(
        Guid ownerId,
        Guid addressId,
        CurrentCartResponse cart,
        Guid? paymentMethodId = null,
        SavedPaymentMethod? paymentMethod = null) => new(
            new CheckoutRequestValidator(),
            new FakeAddressRepository(ownerId, addressId),
            new FakePaymentMethodRepository(paymentMethodId, paymentMethod),
            new FakeCartService(cart),
            new FixedTimeProvider(Now),
            new FakeCouponLookupRepository(),
            new CouponValidationService());

    private static CurrentCartResponse CartWith(params CurrentCartItemResponse[] items) =>
        new(Guid.NewGuid(), items, items.Sum(item => item.Quantity), items.Sum(item => item.EstimatedLineTotal), Now);

    private sealed class FakeAddressRepository(Guid ownerId, Guid addressId) : IAddressRepository
    {
        public Task<IReadOnlyList<Address>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Address>>([]);

        public Task<Address?> FindOwnedAsync(Guid requestedAddressId, Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Address?>(requestedAddressId == addressId && userId == ownerId
                ? Address.Create(ownerId, "Recipient", "1234567890", "Street", null, "City", null, "12345", "US")
                : null);

        public Task AddAsync(Address address, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task DeleteAsync(Address address, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakePaymentMethodRepository(Guid? methodId, SavedPaymentMethod? method) : ISavedPaymentMethodRepository
    {
        public Task<IReadOnlyList<SavedPaymentMethod>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SavedPaymentMethod>>([]);

        public Task<SavedPaymentMethod?> FindOwnedAsync(Guid requestedMethodId, Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<SavedPaymentMethod?>(requestedMethodId == methodId ? method : null);

        public Task AddAsync(SavedPaymentMethod savedMethod, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task DeleteAsync(SavedPaymentMethod savedMethod, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeCartService(CurrentCartResponse cart) : IGetCurrentCartService
    {
        public Task<CurrentCartResponse> GetAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult(cart);
    }

    private sealed class FakeCouponLookupRepository : ICouponLookupRepository
    {
        public Task<Coupon?> FindByCodeAsync(string normalizedCode, CancellationToken cancellationToken = default) =>
            Task.FromResult<Coupon?>(null);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
