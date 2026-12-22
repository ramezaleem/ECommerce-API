using ECommerce.Application.Features.Cart.Get;
using ECommerce.Application.Features.Checkout;
using ECommerce.Application.Pricing;

namespace ECommerce.ApiTests;

public sealed class OrderPriceResolutionTests
{
    private static readonly DateTimeOffset ResolvedAt = new(2030, 7, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Resolves_server_cart_prices_and_creates_pricing_snapshot()
    {
        var cartId = Guid.NewGuid();
        var item = new CurrentCartItemResponse(Guid.NewGuid(), Guid.NewGuid(), "Product", "product", 19.99m, 3, 0m, 5, true);
        var service = CreateService(new CurrentCartResponse(cartId, [item], 3, 0m, ResolvedAt));

        var result = await service.ResolveAsync(Guid.NewGuid());

        Assert.Equal(cartId, result.CartId);
        Assert.Equal(59.97m, result.Subtotal);
        Assert.Equal(0m, result.Discount);
        Assert.Equal(result.Subtotal, result.Total);
        Assert.Equal(59.97m, Assert.Single(result.Items).LineTotal);
        Assert.Equal(ResolvedAt, result.ResolvedAtUtc);
    }

    [Fact]
    public async Task Rejects_empty_cart_and_unavailable_inventory()
    {
        var emptyCartService = CreateService(new CurrentCartResponse(null, [], 0, 0m, null));
        var unavailableItem = new CurrentCartItemResponse(Guid.NewGuid(), Guid.NewGuid(), "Product", "product", 10m, 4, 40m, 2, false);
        var unavailableService = CreateService(new CurrentCartResponse(Guid.NewGuid(), [unavailableItem], 4, 40m, ResolvedAt));

        var empty = await Assert.ThrowsAsync<OrderPriceResolutionException>(() => emptyCartService.ResolveAsync(Guid.NewGuid()));
        var unavailable = await Assert.ThrowsAsync<OrderPriceResolutionException>(() => unavailableService.ResolveAsync(Guid.NewGuid()));

        Assert.Equal(OrderPriceResolutionFailure.EmptyCart, empty.Failure);
        Assert.Equal(OrderPriceResolutionFailure.UnavailableItems, unavailable.Failure);
    }

    [Fact]
    public async Task Rejects_empty_user_id()
    {
        var service = CreateService(new CurrentCartResponse(Guid.NewGuid(), [], 0, 0m, null));

        var exception = await Assert.ThrowsAsync<OrderPriceResolutionException>(() => service.ResolveAsync(Guid.Empty));

        Assert.Equal(OrderPriceResolutionFailure.InvalidUser, exception.Failure);
    }

    private static OrderPriceResolutionService CreateService(CurrentCartResponse cart) =>
        new(
            new FakeCartService(cart),
            new PricingCalculationService(),
            new OrderChargesCalculationService(),
            OrderChargesPolicy.NoCharges,
            new FixedTimeProvider());

    private sealed class FakeCartService(CurrentCartResponse cart) : IGetCurrentCartService
    {
        public Task<CurrentCartResponse> GetAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(cart);
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ResolvedAt;
    }
}
