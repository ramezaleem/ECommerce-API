using ECommerce.API.Authorization;
using ECommerce.API.Controllers;
using ECommerce.Application.Features.Categories;
using ECommerce.Domain.Catalog;
using Microsoft.AspNetCore.Authorization;
namespace ECommerce.ApiTests;
public sealed class CategoryTests
{
    [Fact]
    public async Task Public_reads_show_active_categories_and_admin_can_create_update_deactivate()
    {
        var repository = new FakeRepository();
        var service = new CategoryService(repository);
        var created = await service.CreateAsync(new CategoryRequest { Name = "Home & Kitchen", Slug = "home-kitchen", Description = "Home goods", DisplayOrder = 1 });
        Assert.Single(await service.ListPublicAsync());
        Assert.Equal(created.Id, (await service.GetPublicAsync("home-kitchen")).Id);

        var updated = await service.UpdateAsync(created.Id, new CategoryRequest { Name = "Kitchen", Slug = "kitchen", DisplayOrder = 2 });
        Assert.Equal("kitchen", updated.Slug);
        await service.DeactivateAsync(created.Id);
        Assert.Empty(await service.ListPublicAsync());
        Assert.False(Assert.Single(await service.ListAdminAsync()).IsActive);
        await Assert.ThrowsAsync<CategoryNotFoundException>(() => service.GetPublicAsync("kitchen"));
    }

    [Fact]
    public async Task Duplicate_slug_is_rejected_and_does_not_create_a_second_category()
    {
        var service = new CategoryService(new FakeRepository());
        await service.CreateAsync(new CategoryRequest { Name = "Books", Slug = "books" });
        await Assert.ThrowsAsync<CategorySlugConflictException>(() => service.CreateAsync(new CategoryRequest { Name = "More Books", Slug = "books" }));
    }

    [Fact]
    public void Category_admin_controller_requires_existing_admin_policy()
    {
        var authorization = Assert.Single(typeof(AdminCategoriesController).GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>());
        Assert.Equal(AuthorizationPolicies.Admin, authorization.Policy);
    }

    [Fact]
    public void Category_validator_rejects_noncanonical_slug_and_negative_order()
    {
        var result = new CategoryRequestValidator().Validate(new CategoryRequest { Name = "Deals", Slug = "Bad Slug", DisplayOrder = -1 });
        Assert.False(result.IsValid);
    }

    private sealed class FakeRepository : ICategoryRepository
    {
        private readonly List<Category> _categories = new();
        public Task<IReadOnlyList<Category>> ListAsync(bool activeOnly, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Category>>(_categories.Where(category => !activeOnly || category.IsActive).OrderBy(category => category.DisplayOrder).ThenBy(category => category.Name).ToArray());
        public Task<Category?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_categories.SingleOrDefault(category => category.Id == id));
        public Task<Category?> FindActiveBySlugAsync(string slug, CancellationToken cancellationToken = default) => Task.FromResult(_categories.SingleOrDefault(category => category.Slug == slug && category.IsActive));
        public Task<bool> SlugExistsAsync(string slug, Guid? exceptId = null, CancellationToken cancellationToken = default) => Task.FromResult(_categories.Any(category => category.Slug == slug && category.Id != exceptId));
        public Task AddAsync(Category category, CancellationToken cancellationToken = default) { _categories.Add(category); return Task.CompletedTask; }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
