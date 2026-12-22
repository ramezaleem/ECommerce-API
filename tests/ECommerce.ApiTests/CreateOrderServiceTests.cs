using ECommerce.Application.Features.Checkout;
using ECommerce.Application.Features.Orders.Create;
using ECommerce.Domain.Orders;

namespace ECommerce.ApiTests;

public sealed class CreateOrderServiceTests
{
    private static readonly DateTimeOffset Now = new(2030, 9, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Creates_order_only_after_checkout_validation_and_maps_snapshot_response()
    {
        var userId = Guid.NewGuid();
        var addressId = Guid.NewGuid();
        var validation = new FakeCheckoutValidation(new CheckoutValidationResult(true, [], null));
        var repository = new FakeOrderRepository(CreateOrder(userId));
        var service = new CreateOrderService(validation, repository, new FixedTimeProvider());

        var response = await service.CreateAsync(userId, new CheckoutRequest(addressId, null, null));

        Assert.Equal(1, validation.Calls);
        Assert.Equal(1, repository.Calls);
        Assert.Null(repository.CouponCode);
        Assert.Equal(29m, response.Total);
        Assert.Equal(CheckoutStatus.PendingPayment, response.Status);
        Assert.Equal(30m, Assert.Single(response.Items).LineTotal);
    }

    [Fact]
    public async Task Does_not_create_order_when_checkout_validation_fails()
    {
        var failures = new[] { CheckoutValidationFailure.CartItemUnavailable };
        var validation = new FakeCheckoutValidation(new CheckoutValidationResult(false, failures, null));
        var repository = new FakeOrderRepository(CreateOrder(Guid.NewGuid()));
        var service = new CreateOrderService(validation, repository, new FixedTimeProvider());

        var exception = await Assert.ThrowsAsync<CheckoutNotReadyException>(() =>
            service.CreateAsync(Guid.NewGuid(), new CheckoutRequest(Guid.NewGuid(), null, null)));

        Assert.Equal(failures, exception.Failures);
        Assert.Equal(0, repository.Calls);
    }

    [Fact]
    public async Task Passes_validated_coupon_code_to_transactional_order_repository()
    {
        var userId = Guid.NewGuid();
        var repository = new FakeOrderRepository(CreateOrder(userId));
        var service = new CreateOrderService(
            new FakeCheckoutValidation(new CheckoutValidationResult(true, [], null)),
            repository,
            new FixedTimeProvider());

        await service.CreateAsync(userId, new CheckoutRequest(Guid.NewGuid(), null, " SAVE10 "));

        Assert.Equal(" SAVE10 ", repository.CouponCode);
    }

    private static Order CreateOrder(Guid userId) => Order.Create(
        userId,
        new OrderShippingAddressSnapshot("Recipient", "5551000", "Street", null, "City", null, "10000", "US"),
        [new OrderItemInput(Guid.NewGuid(), "Product", 10m, 3)],
        30m,
        2m,
        1m,
        0m,
        0m,
        Now);

    private sealed class FakeCheckoutValidation(CheckoutValidationResult result) : ICheckoutValidationService
    {
        public int Calls { get; private set; }

        public Task<CheckoutValidationResult> ValidateAsync(
            Guid userId,
            CheckoutRequest request,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(result);
        }
    }

    private sealed class FakeOrderRepository(Order order) : IOrderCreationRepository
    {
        public int Calls { get; private set; }
        public string? CouponCode { get; private set; }

        public Task<Order> CreateAsync(
            Guid userId,
            Guid shippingAddressId,
            string? couponCode,
            DateTimeOffset createdAtUtc,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            CouponCode = couponCode;
            return Task.FromResult(order);
        }
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
