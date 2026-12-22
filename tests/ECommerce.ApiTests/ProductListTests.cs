using ECommerce.API.Controllers;
using ECommerce.Application.Features.Products.List;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.ApiTests;

public sealed class ProductListTests
{
    [Fact]
    public async Task Listing_returns_paged_results_and_total_page_count()
    {
        var repository = new FakeProductListRepository();
        var service = new ProductListService(repository);
        var result = await service.SearchAsync(new ProductListQuery { Page = 2, PageSize = 2, SortBy = "price-asc" });

        Assert.Equal(2, result.Page);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(5, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(2, result.Items.Count);
    }

    [Fact]
    public void Query_validator_rejects_invalid_price_range_sort_and_page_size()
    {
        var query = new ProductListQuery
        {
            MinimumPrice = 20m,
            MaximumPrice = 10m,
            SortBy = "random",
            Page = 0,
            PageSize = 101
        };

        Assert.False(new ProductListQueryValidator().Validate(query).IsValid);
    }

    [Fact]
    public void Product_listing_is_public()
    {
        Assert.Empty(typeof(ProductsController).GetCustomAttributes(typeof(AuthorizeAttribute), true));
    }

    [Fact]
    public void Search_specific_sort_options_are_supported()
    {
        var validator = new ProductListQueryValidator();
        foreach (var sort in new[] { "relevance", "name-desc", "stock-desc" })
        {
            var result = validator.Validate(new ProductListQuery { Search = "camera", SortBy = sort });
            Assert.True(result.IsValid, $"Sort option {sort} should be valid.");
        }
    }
    [Fact]
    public void Catalog_model_contains_listing_indexes_and_sql_query_tags()
    {
        var options = new DbContextOptionsBuilder<ECommerce.Infrastructure.Persistence.ApplicationDbContext>()
            .UseSqlServer("Server=(local);Database=ModelOnly;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        using var context = new ECommerce.Infrastructure.Persistence.ApplicationDbContext(options);
        var product = context.Model.FindEntityType(typeof(ECommerce.Domain.Catalog.Product));
        var indexes = product!.GetIndexes().Select(index => index.GetDatabaseName()).ToArray();

        Assert.Contains("IX_Products_Active_Price", indexes);
        Assert.Contains("IX_Products_Active_Name", indexes);
        Assert.Contains("IX_Products_Active_Stock", indexes);
        var sql = context.Products.TagWith("Catalog.Products.List").Where(item => item.IsActive).ToQueryString();
        Assert.Contains("Catalog.Products.List", sql);
    }
    private sealed class FakeProductListRepository : IProductListRepository
    {
        public Task<(IReadOnlyList<ProductListItem> Items, int TotalCount)> SearchAsync(
            ProductListQuery query,
            CancellationToken cancellationToken = default)
        {
            var all = Enumerable.Range(1, 5)
                .Select(index => new ProductListItem(
                    Guid.NewGuid(),
                    $"Item {index}",
                    $"item-{index}",
                    null,
                    index * 10m,
                    3,
                    Guid.NewGuid(),
                    "Category"))
                .ToArray();
            var items = all
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToArray();
            return Task.FromResult(((IReadOnlyList<ProductListItem>)items, all.Length));
        }
    }
}
