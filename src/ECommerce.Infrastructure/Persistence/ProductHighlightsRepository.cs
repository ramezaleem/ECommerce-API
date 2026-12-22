using ECommerce.Application.Features.Products.Highlights;
using ECommerce.Application.Features.Products.List;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Catalog;

public sealed class ProductHighlightsRepository : IProductHighlightsRepository
{
    private readonly ApplicationDbContext _db;

    public ProductHighlightsRepository(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<ProductListItem>> GetFeaturedAsync(
        int take,
        CancellationToken cancellationToken = default)
    {
        var items = await QueryActiveProducts()
            .Where(item => item.Product.IsFeatured)
            .OrderByDescending(item => item.Product.CreatedAtUtc)
            .ThenBy(item => item.Product.Id)
            .Take(take)
            .Select(item => ToListItem(item.Product, item.CategoryName))
            .ToListAsync(cancellationToken);

        return items;
    }

    public async Task<IReadOnlyList<ProductListItem>> GetNewArrivalsAsync(
        int take,
        CancellationToken cancellationToken = default)
    {
        var items = await QueryActiveProducts()
            .OrderByDescending(item => item.Product.CreatedAtUtc)
            .ThenBy(item => item.Product.Id)
            .Take(take)
            .Select(item => ToListItem(item.Product, item.CategoryName))
            .ToListAsync(cancellationToken);

        return items;
    }

    private IQueryable<ProductWithCategory> QueryActiveProducts() =>
        from product in _db.Products.AsNoTracking().TagWith("Catalog.Products.Highlights")
        join category in _db.Categories.AsNoTracking()
            on product.CategoryId equals category.Id
        where product.IsActive && category.IsActive
        select new ProductWithCategory(product, category.Name);

    private static ProductListItem ToListItem(
        ECommerce.Domain.Catalog.Product product,
        string categoryName) =>
        new(
            product.Id,
            product.Name,
            product.Slug,
            product.Description,
            product.Price,
            product.StockQuantity,
            product.CategoryId,
            categoryName);

    private sealed record ProductWithCategory(
        ECommerce.Domain.Catalog.Product Product,
        string CategoryName);
}
