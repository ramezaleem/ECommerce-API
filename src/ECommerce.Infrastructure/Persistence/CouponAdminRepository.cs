using ECommerce.Application.Features.Coupons.Admin;
using ECommerce.Application.Coupons;
using ECommerce.Domain.Coupons;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Persistence;

public sealed class CouponAdminRepository : ICouponAdminRepository, ICouponLookupRepository
{
    private readonly ApplicationDbContext _db;

    public CouponAdminRepository(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<Coupon>> ListAsync(CancellationToken cancellationToken = default) =>
        await _db.Coupons.AsNoTracking()
            .OrderBy(coupon => coupon.Code)
            .ThenBy(coupon => coupon.Id)
            .ToListAsync(cancellationToken);

    public Task<Coupon?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Coupons.SingleOrDefaultAsync(coupon => coupon.Id == id, cancellationToken);

    public Task<Coupon?> FindByCodeAsync(string normalizedCode, CancellationToken cancellationToken = default) =>
        _db.Coupons.AsNoTracking().SingleOrDefaultAsync(coupon => coupon.Code == normalizedCode, cancellationToken);

    public Task<bool> CodeExistsAsync(string normalizedCode, Guid? exceptId = null, CancellationToken cancellationToken = default) =>
        _db.Coupons.AnyAsync(coupon => coupon.Code == normalizedCode &&
            (exceptId == null || coupon.Id != exceptId), cancellationToken);

    public async Task AddAsync(Coupon coupon, CancellationToken cancellationToken = default)
    {
        _db.Coupons.Add(coupon);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsCodeConflict(exception))
        {
            throw new CouponCodeConflictException();
        }
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new CouponConcurrencyException();
        }
        catch (DbUpdateException exception) when (IsCodeConflict(exception))
        {
            throw new CouponCodeConflictException();
        }
    }

    private static bool IsCodeConflict(DbUpdateException exception)
    {
        var sqlException = exception.GetBaseException() as SqlException;
        return sqlException is { Number: 2601 or 2627 } &&
            sqlException.Message.Contains("UX_Coupons_Code", StringComparison.OrdinalIgnoreCase);
    }
}
