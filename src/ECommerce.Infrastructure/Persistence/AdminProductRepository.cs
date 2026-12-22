using ECommerce.Application.Features.Products.Admin;
using ECommerce.Domain.Catalog;
using ECommerce.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
namespace ECommerce.Infrastructure.Catalog;
public sealed class AdminProductRepository : IAdminProductRepository
{
    private readonly ApplicationDbContext _db;
    public AdminProductRepository(ApplicationDbContext db) => _db=db;
    public async Task<IReadOnlyList<Product>> ListAsync(CancellationToken cancellationToken = default) => await _db.Products.AsNoTracking().TagWith("Catalog.Products.AdminList").OrderBy(product => product.Name).ThenBy(product => product.Id).ToListAsync(cancellationToken);
    public Task<Product?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) => _db.Products.SingleOrDefaultAsync(product => product.Id == id, cancellationToken);
    public Task<bool> SlugExistsAsync(string slug, Guid? exceptId = null, CancellationToken cancellationToken = default) => _db.Products.AnyAsync(product => product.Slug == slug && (exceptId == null || product.Id != exceptId), cancellationToken);
    public async Task AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        _db.Products.Add(product);
        try { await _db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException exception) when (IsSlugConflict(exception)) { throw new ProductSlugConflictException(); }
    }
    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try { await _db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { throw new ProductConcurrencyException(); }
        catch (DbUpdateException exception) when (IsSlugConflict(exception)) { throw new ProductSlugConflictException(); }
    }
    private static bool IsSlugConflict(DbUpdateException exception)
    {
        var sqlException=exception.GetBaseException() as SqlException;
        return sqlException is { Number: 2601 or 2627 } && sqlException.Message.Contains("UX_Products_Slug", StringComparison.OrdinalIgnoreCase);
    }
}
