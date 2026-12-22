using ECommerce.Application.Features.Profile;
using ECommerce.Domain.Identity;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
namespace ECommerce.Infrastructure.Identity;
public sealed class UserProfileRepository : IUserProfileRepository
{
    private readonly ApplicationDbContext _db;
    public UserProfileRepository(ApplicationDbContext db) => _db = db;
    public Task<UserAccount?> FindByIdAsync(Guid userId, CancellationToken cancellationToken = default) => _db.UserAccounts.SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => _db.SaveChangesAsync(cancellationToken);
}
