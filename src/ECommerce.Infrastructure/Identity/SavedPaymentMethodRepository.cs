using ECommerce.Application.Features.PaymentMethods;
using ECommerce.Domain.Payments;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Identity;

public sealed class SavedPaymentMethodRepository : ISavedPaymentMethodRepository
{
    private readonly ApplicationDbContext _db;

    public SavedPaymentMethodRepository(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<SavedPaymentMethod>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await _db.SavedPaymentMethods.AsNoTracking()
            .Where(method => method.UserAccountId == userId)
            .OrderByDescending(method => method.CreatedAtUtc)
            .ThenBy(method => method.Id)
            .ToListAsync(cancellationToken);

    public Task<SavedPaymentMethod?> FindOwnedAsync(Guid methodId, Guid userId, CancellationToken cancellationToken = default) =>
        _db.SavedPaymentMethods.SingleOrDefaultAsync(
            method => method.Id == methodId && method.UserAccountId == userId,
            cancellationToken);

    public async Task AddAsync(SavedPaymentMethod method, CancellationToken cancellationToken = default)
    {
        _db.SavedPaymentMethods.Add(method);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(SavedPaymentMethod method, CancellationToken cancellationToken = default)
    {
        _db.SavedPaymentMethods.Remove(method);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
