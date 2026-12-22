using ECommerce.Application.Features.Products.Details;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Catalog;

public sealed class ProductDetailsRepository : IProductDetailsRepository
{
    private readonly ApplicationDbContext _db;

    public ProductDetailsRepository(ApplicationDbContext db) => _db = db;

    public Task<ProductDetailsResponse?> FindActiveBySlugAsync(
        string slug,
        CancellationToken cancellationToken = default) =>
        (from product in _db.Products.AsNoTracking().TagWith("Catalog.Products.Details")
         join category in _db.Categories.AsNoTracking()
             on product.CategoryId equals category.Id
         where product.Slug == slug && product.IsActive && category.IsActive
         select new ProductDetailsResponse(
             product.Id,
             product.Name,
             product.Slug,
             product.Description,
             product.Price,
             product.StockQuantity,
             product.StockQuantity > 0,
             category.Id,
             category.Name))
        .SingleOrDefaultAsync(cancellationToken);
}
