using ECommerce.Application.Abstractions.Identity;
using ECommerce.Domain.Identity;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Identity;
public sealed class EmailVerificationRepository : IEmailVerificationRepository
{
    private readonly ApplicationDbContext _db;
    public EmailVerificationRepository(ApplicationDbContext db) => _db = db;
    public async Task AddAsync(EmailVerificationToken token, CancellationToken cancellationToken = default)
    { _db.EmailVerificationTokens.Add(token); await _db.SaveChangesAsync(cancellationToken); }
    public async Task<bool> ConsumeAsync(string tokenHash, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        var token = await _db.EmailVerificationTokens.SingleOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);
        if (token is null || !token.Consume(nowUtc)) return false;
        var account = await _db.UserAccounts.SingleOrDefaultAsync(x => x.Id == token.UserAccountId, cancellationToken);
        if (account is null) return false;
        account.MarkEmailVerified(nowUtc);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
