using ECommerce.API.Controllers;
using ECommerce.API.Authorization;
using ECommerce.Application.Features.Cart.Get;
using ECommerce.Application.Pricing;
using Microsoft.AspNetCore.Authorization;

namespace ECommerce.ApiTests;

public sealed class CurrentCartTests
{
    [Fact]
    public async Task Current_cart_returns_items_current_prices_availability_and_estimated_totals()
    {
        var userId = Guid.NewGuid();
        var updatedAt = new DateTimeOffset(2030, 4, 3, 10, 0, 0, TimeSpan.Zero);
        var items = new CurrentCartItemResponse[]
        {
            new(Guid.NewGuid(), Guid.NewGuid(), "Available item", "available-item", 12.50m, 2, 25m, 4, true),
            new(Guid.NewGuid(), Guid.NewGuid(), "Unavailable item", "unavailable-item", 8m, 3, 24m, 1, false)
        };
        var service = new GetCurrentCartService(new FakeRepository(new CurrentCartSnapshot(Guid.NewGuid(), updatedAt, items), userId), new PricingCalculationService());

        var cart = await service.GetAsync(userId);

        Assert.Equal(2, cart.Items.Count);
        Assert.Equal(5, cart.TotalQuantity);
        Assert.Equal(49m, cart.EstimatedSubtotal);
        Assert.Equal(25m, cart.Items[0].EstimatedLineTotal);
        Assert.False(cart.Items[1].IsAvailable);
        Assert.Equal(updatedAt, cart.UpdatedAtUtc);
    }

    [Fact]
    public async Task Missing_or_foreign_cart_returns_empty_without_persisting_a_cart()
    {
        var ownerId = Guid.NewGuid();
        var snapshot = new CurrentCartSnapshot(Guid.NewGuid(), DateTimeOffset.UtcNow, Array.Empty<CurrentCartItemResponse>());
        var repository = new FakeRepository(snapshot, ownerId);
        var service = new GetCurrentCartService(repository, new PricingCalculationService());

        var ownerCart = await service.GetAsync(ownerId);
        var foreignCart = await service.GetAsync(Guid.NewGuid());

        Assert.NotNull(ownerCart.CartId);
        Assert.Null(foreignCart.CartId);
        Assert.Empty(foreignCart.Items);
        Assert.Equal(0m, foreignCart.EstimatedSubtotal);
        Assert.Equal(2, repository.ReadCount);
    }

    [Fact]
    public void Current_cart_endpoint_requires_authentication()
    {
        var authorization = Assert.Single(typeof(CartController).GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>());
        Assert.Equal(AuthorizationPolicies.CartOwner, authorization.Policy);
    }

    private sealed class FakeRepository(CurrentCartSnapshot snapshot, Guid ownerId) : ICurrentCartRepository
    {
        public int ReadCount { get; private set; }

        public Task<CurrentCartSnapshot?> FindForUserAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            ReadCount++;
            CurrentCartSnapshot? result = userId == ownerId ? snapshot : null;
            return Task.FromResult(result);
        }
    }
}
