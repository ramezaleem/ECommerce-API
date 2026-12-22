using ECommerce.API.Controllers;
using ECommerce.Application.Features.Wishlist;
using ECommerce.Domain.Customers;
using Microsoft.AspNetCore.Authorization;
namespace ECommerce.ApiTests;
public sealed class WishlistTests
{
    [Fact]
    public async Task User_can_add_and_list_active_products_and_duplicate_add_is_idempotent()
    {
        var userId = Guid.NewGuid(); var productId = Guid.NewGuid();
        var repository = new FakeRepository(productId); var service = new WishlistService(repository, new FixedClock());
        Assert.True(await service.AddAsync(userId, productId));
        Assert.False(await service.AddAsync(userId, productId));
        var items = await service.ListAsync(userId);
        Assert.Single(items); Assert.Equal(productId, items[0].ProductId);
        Assert.Empty(await service.ListAsync(Guid.NewGuid()));
    }
    [Fact]
    public async Task Inactive_product_and_foreign_or_missing_wishlist_item_are_rejected()
    {
        var userId = Guid.NewGuid(); var productId = Guid.NewGuid();
        var repository = new FakeRepository(); var service = new WishlistService(repository, new FixedClock());
        await Assert.ThrowsAsync<WishlistProductNotFoundException>(() => service.AddAsync(userId, productId));
        repository.ActiveProducts.Add(productId);
        await service.AddAsync(userId, productId);
        await Assert.ThrowsAsync<WishlistItemNotFoundException>(() => service.RemoveAsync(Guid.NewGuid(), productId));
        await service.RemoveAsync(userId, productId);
        await Assert.ThrowsAsync<WishlistItemNotFoundException>(() => service.RemoveAsync(userId, productId));
    }
    [Fact]
    public void Wishlist_controller_requires_authentication()
    {
        Assert.Single(typeof(WishlistController).GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>());
    }
    private sealed class FixedClock : TimeProvider { public override DateTimeOffset GetUtcNow() => new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero); }
    private sealed class FakeRepository : IWishlistRepository
    {
        private readonly HashSet<(Guid User, Guid Product)> _items = new();
        public HashSet<Guid> ActiveProducts { get; } = new();
        public FakeRepository(params Guid[] active) { foreach (var product in active) ActiveProducts.Add(product); }
        public Task<IReadOnlyList<WishlistItemResponse>> ListAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<WishlistItemResponse>>(_items.Where(item => item.User == userId).Select(item => new WishlistItemResponse(item.Product, "Product", "product", 10m, true, new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero))).ToArray());
        public Task<bool> ProductExistsAndActiveAsync(Guid productId, CancellationToken cancellationToken = default) => Task.FromResult(ActiveProducts.Contains(productId));
        public Task<bool> AddAsync(WishlistItem item, CancellationToken cancellationToken = default) => Task.FromResult(_items.Add((item.UserAccountId, item.ProductId)));
        public Task<bool> RemoveAsync(Guid userId, Guid productId, CancellationToken cancellationToken = default) => Task.FromResult(_items.Remove((userId, productId)));
    }
}
