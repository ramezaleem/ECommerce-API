using ECommerce.Application.Features.Addresses;
using ECommerce.Domain.Customers;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
namespace ECommerce.Infrastructure.Identity;
public sealed class AddressRepository : IAddressRepository
{
    private readonly ApplicationDbContext _db;
    public AddressRepository(ApplicationDbContext db) => _db = db;
    public async Task<IReadOnlyList<Address>> ListForUserAsync(Guid userId, CancellationToken ct = default) => await _db.Addresses.AsNoTracking().Where(x => x.UserAccountId == userId).OrderBy(x => x.RecipientName).ThenBy(x => x.Id).ToListAsync(ct);
    public Task<Address?> FindOwnedAsync(Guid addressId, Guid userId, CancellationToken ct = default) => _db.Addresses.SingleOrDefaultAsync(x => x.Id == addressId && x.UserAccountId == userId, ct);
    public async Task AddAsync(Address address, CancellationToken ct = default) { _db.Addresses.Add(address); await _db.SaveChangesAsync(ct); }
    public async Task SaveChangesAsync(CancellationToken ct = default) => await _db.SaveChangesAsync(ct);
    public async Task DeleteAsync(Address address, CancellationToken ct = default) { _db.Addresses.Remove(address); await _db.SaveChangesAsync(ct); }
}
