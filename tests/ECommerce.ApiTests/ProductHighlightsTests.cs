using ECommerce.API.Controllers;
using ECommerce.Application.Features.Products.Highlights;
using ECommerce.Application.Features.Products.List;
using Microsoft.AspNetCore.Authorization;
namespace ECommerce.ApiTests;
public sealed class ProductHighlightsTests
{
    [Fact]
    public async Task Featured_and_new_arrivals_use_the_requested_limit()
    {
        var repository = new FakeRepository();
        var service = new ProductHighlightsService(repository);
        var query = new ProductHighlightsQuery { Take = 4 };

        Assert.Equal(4, (await service.GetFeaturedAsync(query)).Count);
        Assert.Equal(4, repository.LastTake);
        Assert.Equal(4, (await service.GetNewArrivalsAsync(query)).Count);
        Assert.Equal(4, repository.LastTake);
    }

    [Fact]
    public void Highlights_limit_is_bounded_and_routes_are_public()
    {
        var validator = new ProductHighlightsQueryValidator();
        Assert.False(validator.Validate(new ProductHighlightsQuery { Take = 0 }).IsValid);
        Assert.False(validator.Validate(new ProductHighlightsQuery { Take = 51 }).IsValid);
        Assert.True(validator.Validate(new ProductHighlightsQuery()).IsValid);
        Assert.Empty(typeof(ProductsController).GetCustomAttributes(typeof(AuthorizeAttribute), true));
    }

    private sealed class FakeRepository : IProductHighlightsRepository
    {
        public int LastTake { get; private set; }
        public Task<IReadOnlyList<ProductListItem>> GetFeaturedAsync(int take, CancellationToken cancellationToken = default) => Create(take);
        public Task<IReadOnlyList<ProductListItem>> GetNewArrivalsAsync(int take, CancellationToken cancellationToken = default) => Create(take);
        private Task<IReadOnlyList<ProductListItem>> Create(int take)
        {
            LastTake = take;
            IReadOnlyList<ProductListItem> products = Enumerable.Range(0, take)
                .Select(index => new ProductListItem(Guid.NewGuid(), $"Product {index}", $"product-{index}", null, 10m, 1, Guid.NewGuid(), "Active"))
                .ToArray();
            return Task.FromResult(products);
        }
    }
}
