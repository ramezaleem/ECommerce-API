using ECommerce.Application.Features.Categories;
using ECommerce.Domain.Catalog;
using ECommerce.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
namespace ECommerce.Infrastructure.Catalog;

public sealed class CategoryRepository : ICategoryRepository
{
    private readonly ApplicationDbContext _db;
    public CategoryRepository(ApplicationDbContext db) => _db = db;
    public async Task<IReadOnlyList<Category>> ListAsync(bool activeOnly, CancellationToken cancellationToken = default)
    {
        var query = _db.Categories.AsNoTracking().AsQueryable();
        if (activeOnly) query = query.Where(category => category.IsActive);
        return await query.OrderBy(category => category.DisplayOrder).ThenBy(category => category.Name).ToListAsync(cancellationToken);
    }
    public Task<Category?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) => _db.Categories.SingleOrDefaultAsync(category => category.Id == id, cancellationToken);
    public Task<Category?> FindActiveBySlugAsync(string slug, CancellationToken cancellationToken = default) => _db.Categories.AsNoTracking().SingleOrDefaultAsync(category => category.Slug == slug && category.IsActive, cancellationToken);
    public Task<bool> SlugExistsAsync(string slug, Guid? exceptId = null, CancellationToken cancellationToken = default) => _db.Categories.AnyAsync(category => category.Slug == slug && (exceptId == null || category.Id != exceptId), cancellationToken);
    public async Task AddAsync(Category category, CancellationToken cancellationToken = default)
    {
        _db.Categories.Add(category);
        try { await _db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException exception) when (IsSlugConflict(exception)) { throw new CategorySlugConflictException(); }
    }
    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try { await _db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException exception) when (IsSlugConflict(exception)) { throw new CategorySlugConflictException(); }
    }
    private static bool IsSlugConflict(DbUpdateException exception)
    {
        var sqlException = exception.GetBaseException() as SqlException;
        return sqlException is { Number: 2601 or 2627 } && sqlException.Message.Contains("UX_Categories_Slug", StringComparison.OrdinalIgnoreCase);
    }
}

