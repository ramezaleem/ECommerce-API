using ECommerce.Application.Features.Wishlist;
using ECommerce.Domain.Customers;
using ECommerce.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Catalog;

public sealed class WishlistRepository : IWishlistRepository
{
    private readonly ApplicationDbContext _db;

    public WishlistRepository(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<WishlistItemResponse>> ListAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await (from item in _db.WishlistItems.AsNoTracking()
               join product in _db.Products.AsNoTracking() on item.ProductId equals product.Id
               where item.UserAccountId == userId
               orderby item.AddedAtUtc descending, item.Id
               select new WishlistItemResponse(product.Id, product.Name, product.Slug, product.Price,
                   product.IsActive && product.StockQuantity > 0, item.AddedAtUtc))
            .ToListAsync(cancellationToken);

    public Task<bool> ProductExistsAndActiveAsync(Guid productId, CancellationToken cancellationToken = default) =>
        _db.Products.AnyAsync(product => product.Id == productId && product.IsActive, cancellationToken);

    public async Task<bool> AddAsync(WishlistItem item, CancellationToken cancellationToken = default)
    {
        _db.WishlistItems.Add(item);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (IsDuplicate(exception))
        {
            _db.Entry(item).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<bool> RemoveAsync(Guid userId, Guid productId, CancellationToken cancellationToken = default)
    {
        var item = await _db.WishlistItems.SingleOrDefaultAsync(
            wishlistItem => wishlistItem.UserAccountId == userId && wishlistItem.ProductId == productId,
            cancellationToken);
        if (item is null) return false;

        _db.WishlistItems.Remove(item);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static bool IsDuplicate(DbUpdateException exception)
    {
        var sql = exception.GetBaseException() as SqlException;
        return sql is { Number: 2601 or 2627 } &&
            sql.Message.Contains("UX_WishlistItems_User_Product", StringComparison.OrdinalIgnoreCase);
    }
}
