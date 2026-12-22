using ECommerce.API.Controllers;
using ECommerce.Application.Features.Products.Admin;
using ECommerce.Application.Features.Products.Details;
using Microsoft.AspNetCore.Authorization;
namespace ECommerce.ApiTests;
public sealed class ProductDetailsTests
{
    [Fact]
    public async Task Public_details_returns_catalog_fields_and_normalizes_slug()
    {
        var repository = new FakeRepository();
        var service = new ProductDetailsService(repository);
        var result = await service.GetAsync("  sample-product  ");
        Assert.Equal("Sample Product", result.Name);
        Assert.Equal(12.50m, result.Price);
        Assert.True(result.IsInStock);
        Assert.Equal("Books", result.CategoryName);
        Assert.Equal("sample-product", repository.RequestedSlug);
    }

    [Fact]
    public async Task Missing_inactive_or_blank_slug_returns_not_found()
    {
        var service = new ProductDetailsService(new FakeRepository());
        await Assert.ThrowsAsync<ProductNotFoundException>(() => service.GetAsync("not-found"));
        await Assert.ThrowsAsync<ProductNotFoundException>(() => service.GetAsync(" "));
    }

    [Fact]
    public void Product_details_route_is_public()
    {
        Assert.Empty(typeof(ProductsController).GetCustomAttributes(typeof(AuthorizeAttribute), true));
    }

    private sealed class FakeRepository : IProductDetailsRepository
    {
        public string? RequestedSlug { get; private set; }
        public Task<ProductDetailsResponse?> FindActiveBySlugAsync(string slug, CancellationToken cancellationToken = default)
        {
            RequestedSlug = slug;
            ProductDetailsResponse? response = slug == "sample-product"
                ? new ProductDetailsResponse(Guid.NewGuid(), "Sample Product", slug, "Details", 12.50m, 3, true, Guid.NewGuid(), "Books")
                : null;
            return Task.FromResult(response);
        }
    }
}
