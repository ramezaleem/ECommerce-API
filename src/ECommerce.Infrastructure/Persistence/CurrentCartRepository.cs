using ECommerce.Application.Features.Cart.Get;
using ECommerce.Domain.Catalog;
using ECommerce.Domain.Shopping;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Shopping;

public sealed class CurrentCartRepository : ICurrentCartRepository
{
    private readonly ApplicationDbContext _db;

    public CurrentCartRepository(ApplicationDbContext db) => _db = db;

    public async Task<CurrentCartSnapshot?> FindForUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var cart = await _db.ShoppingCarts
            .AsNoTracking()
            .Where(item => item.UserAccountId == userId)
            .Select(item => new { item.Id, item.UpdatedAtUtc })
            .SingleOrDefaultAsync(cancellationToken);

        if (cart is null)
        {
            return null;
        }

        var items = await (
                from cartItem in _db.ShoppingCartItems.AsNoTracking()
                join product in _db.Products.AsNoTracking()
                    on cartItem.ProductId equals product.Id
                join category in _db.Categories.AsNoTracking()
                    on product.CategoryId equals category.Id
                where cartItem.CartId == cart.Id
                orderby product.Name, product.Id
                select new CurrentCartItemResponse(
                    cartItem.Id,
                    product.Id,
                    product.Name,
                    product.Slug,
                    product.Price,
                    cartItem.Quantity,
                    0m,
                    product.StockQuantity,
                    product.IsActive && category.IsActive && product.StockQuantity >= cartItem.Quantity))
            .ToListAsync(cancellationToken);

        return new CurrentCartSnapshot(cart.Id, cart.UpdatedAtUtc, items);
    }
}
