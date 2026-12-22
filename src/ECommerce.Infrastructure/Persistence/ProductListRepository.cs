using ECommerce.Application.Features.Products.List;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Catalog;

public sealed class ProductListRepository : IProductListRepository
{
    private readonly ApplicationDbContext _db;

    public ProductListRepository(ApplicationDbContext db) => _db = db;

    public async Task<(IReadOnlyList<ProductListItem> Items, int TotalCount)> SearchAsync(
        ProductListQuery query,
        CancellationToken cancellationToken = default)
    {
        var products =
            from product in _db.Products.AsNoTracking().TagWith("Catalog.Products.List")
            join category in _db.Categories.AsNoTracking()
                on product.CategoryId equals category.Id
            where product.IsActive && category.IsActive
            select new { Product = product, CategoryName = category.Name };

        var search = query.Search?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
        {
            products = products.Where(item =>
                item.Product.Name.Contains(search) ||
                item.Product.Slug.Contains(search) ||
                item.CategoryName.Contains(search) ||
                item.Product.Description != null && item.Product.Description.Contains(search));
        }

        if (query.CategoryId.HasValue)
        {
            products = products.Where(item => item.Product.CategoryId == query.CategoryId.Value);
        }

        if (query.MinimumPrice.HasValue)
        {
            products = products.Where(item => item.Product.Price >= query.MinimumPrice.Value);
        }

        if (query.MaximumPrice.HasValue)
        {
            products = products.Where(item => item.Product.Price <= query.MaximumPrice.Value);
        }

        if (query.InStock == true)
        {
            products = products.Where(item => item.Product.StockQuantity > 0);
        }
        else if (query.InStock == false)
        {
            products = products.Where(item => item.Product.StockQuantity == 0);
        }

        var totalCount = await products.CountAsync(cancellationToken);
        var normalizedSort = query.SortBy.ToLowerInvariant();
        var ordered = normalizedSort switch
        {
            "name-desc" => products
                .OrderByDescending(item => item.Product.Name)
                .ThenBy(item => item.Product.Id),
            "price-asc" => products
                .OrderBy(item => item.Product.Price)
                .ThenBy(item => item.Product.Id),
            "price-desc" => products
                .OrderByDescending(item => item.Product.Price)
                .ThenBy(item => item.Product.Id),
            "stock-desc" => products
                .OrderByDescending(item => item.Product.StockQuantity)
                .ThenBy(item => item.Product.Id),
            "relevance" when !string.IsNullOrWhiteSpace(search) => products
                .OrderBy(item => item.Product.Name == search ? 0 :
                    item.Product.Slug == search ? 1 :
                    item.Product.Name.StartsWith(search) ? 2 : 3)
                .ThenBy(item => item.Product.Name)
                .ThenBy(item => item.Product.Id),
            _ => products
                .OrderBy(item => item.Product.Name)
                .ThenBy(item => item.Product.Id)
        };

        var items = await ordered
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(item => new ProductListItem(
                item.Product.Id,
                item.Product.Name,
                item.Product.Slug,
                item.Product.Description,
                item.Product.Price,
                item.Product.StockQuantity,
                item.Product.CategoryId,
                item.CategoryName))
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
