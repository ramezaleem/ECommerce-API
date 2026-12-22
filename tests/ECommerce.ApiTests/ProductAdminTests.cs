using ECommerce.API.Authorization;
using ECommerce.API.Controllers;
using ECommerce.Application.Features.Categories;
using ECommerce.Application.Features.Products.Admin;
using ECommerce.Domain.Catalog;
using Microsoft.AspNetCore.Authorization;
namespace ECommerce.ApiTests;
public sealed class ProductAdminTests
{
    [Fact]
    public async Task Admin_can_create_update_and_deactivate_product_with_current_version()
    {
        var category = Category.Create("Books", "books", null, 0);
        var productRepository = new FakeProducts();
        var service = new AdminProductService(productRepository, new FakeCategories(category), TimeProvider.System);
        var created = await service.CreateAsync(new CreateProductAdminRequest { Name="Clean Code", Slug="clean-code", Price=39.95m, StockQuantity=8, CategoryId=category.Id, IsFeatured=true });
        Assert.Equal(39.95m, created.Price);
        Assert.True(created.IsFeatured);
        Assert.True(created.CreatedAtUtc <= DateTimeOffset.UtcNow);
        var updated = await service.UpdateAsync(created.Id, new UpdateProductAdminRequest { Name="Clean Code 2", Slug="clean-code-2", Price=42m, StockQuantity=7, CategoryId=category.Id, IsFeatured=true, Version=created.Version });
        Assert.NotEqual(created.Version, updated.Version);
        await Assert.ThrowsAsync<ProductConcurrencyException>(() => service.UpdateAsync(created.Id, new UpdateProductAdminRequest { Name="Stale", Slug="clean-code", Price=1m, StockQuantity=1, CategoryId=category.Id, Version=created.Version }));
        await service.DeactivateAsync(created.Id, updated.Version);
        Assert.False(Assert.Single(await service.ListAsync()).IsActive);
    }
    [Fact]
    public async Task Product_creation_rejects_duplicate_slug_and_inactive_category()
    {
        var category = Category.Create("Books", "books", null, 0);
        var products = new FakeProducts(); var service = new AdminProductService(products, new FakeCategories(category), TimeProvider.System);
        var request = new CreateProductAdminRequest { Name="Book", Slug="book", Price=10m, StockQuantity=1, CategoryId=category.Id };
        await service.CreateAsync(request);
        await Assert.ThrowsAsync<ProductSlugConflictException>(() => service.CreateAsync(request));
        category.Deactivate(); request.Slug="another";
        await Assert.ThrowsAsync<ProductCategoryNotAvailableException>(() => service.CreateAsync(request));
    }
    [Fact]
    public void Product_admin_requires_admin_policy_and_validator_rejects_fractional_cents_or_negative_stock()
    {
        var auth = Assert.Single(typeof(AdminProductsController).GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>());
        Assert.Equal(AuthorizationPolicies.Admin, auth.Policy);
        var result = new CreateProductAdminRequestValidator().Validate(new CreateProductAdminRequest { Name="x", Slug="x", Price=10.123m, StockQuantity=-1, CategoryId=Guid.NewGuid() });
        Assert.False(result.IsValid);
    }
    private sealed class FakeProducts : IAdminProductRepository
    {
        private readonly List<Product> _items = new();
        public Task<IReadOnlyList<Product>> ListAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Product>>(_items.ToArray());
        public Task<Product?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.SingleOrDefault(x => x.Id == id));
        public Task<bool> SlugExistsAsync(string slug, Guid? exceptId = null, CancellationToken cancellationToken = default) => Task.FromResult(_items.Any(x => x.Slug == slug && x.Id != exceptId));
        public Task AddAsync(Product product, CancellationToken cancellationToken = default) { _items.Add(product); return Task.CompletedTask; }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
    private sealed class FakeCategories(params Category[] initial) : ICategoryRepository
    {
        private readonly List<Category> _items=initial.ToList();
        public Task<IReadOnlyList<Category>> ListAsync(bool activeOnly, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Category>>(_items.Where(x => !activeOnly || x.IsActive).ToArray());
        public Task<Category?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.SingleOrDefault(x => x.Id == id));
        public Task<Category?> FindActiveBySlugAsync(string slug, CancellationToken cancellationToken = default) => Task.FromResult(_items.SingleOrDefault(x => x.Slug == slug && x.IsActive));
        public Task<bool> SlugExistsAsync(string slug, Guid? exceptId = null, CancellationToken cancellationToken = default) => Task.FromResult(_items.Any(x => x.Slug == slug && x.Id != exceptId));
        public Task AddAsync(Category category, CancellationToken cancellationToken = default) { _items.Add(category); return Task.CompletedTask; }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
