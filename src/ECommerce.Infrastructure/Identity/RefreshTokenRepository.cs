using System.Data;
using ECommerce.Application.Abstractions.Identity;
using ECommerce.Application.Features.Auth.Refresh;
using ECommerce.Domain.Identity;
using ECommerce.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Identity;

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly ApplicationDbContext _dbContext;

    public RefreshTokenRepository(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public async Task AddAsync(RefreshToken token, CancellationToken cancellationToken = default)
    {
        _dbContext.RefreshTokens.Add(token);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ActiveRefreshToken?> FindActiveAsync(string tokenHash, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
    {
        var token = await _dbContext.RefreshTokens.AsNoTracking()
            .Where(candidate => candidate.TokenHash == tokenHash && candidate.RevokedAtUtc == null && candidate.ExpiresAtUtc > nowUtc)
            .Select(candidate => new ActiveRefreshToken(candidate.UserAccountId, candidate.FamilyId))
            .SingleOrDefaultAsync(cancellationToken);
        return token;
    }

    public async Task RevokeFamilyOnReuseAsync(string tokenHash, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
    {
        var used = await _dbContext.RefreshTokens.AsNoTracking()
            .Where(token => token.TokenHash == tokenHash && token.RevokedAtUtc != null && token.ReplacedByTokenHash != null)
            .Select(token => new { token.FamilyId })
            .SingleOrDefaultAsync(cancellationToken);
        if (used is null)
            return;

        await _dbContext.RefreshTokens
            .Where(token => token.FamilyId == used.FamilyId && token.RevokedAtUtc == null)
            .ExecuteUpdateAsync(update => update.SetProperty(token => token.RevokedAtUtc, nowUtc), cancellationToken);
    }
    public async Task<bool> TryRotateAsync(string tokenHash, DateTimeOffset nowUtc, RefreshToken replacement, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var current = await _dbContext.RefreshTokens.SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);
        if (current is null || current.UserAccountId != replacement.UserAccountId || current.FamilyId != replacement.FamilyId)
            return false;

        if (!current.IsActiveAt(nowUtc))
        {
            if (current.RevokedAtUtc is not null && current.ReplacedByTokenHash is not null)
            {
                await _dbContext.RefreshTokens
                    .Where(token => token.FamilyId == current.FamilyId && token.RevokedAtUtc == null)
                    .ExecuteUpdateAsync(update => update.SetProperty(token => token.RevokedAtUtc, nowUtc), cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            return false;
        }

        current.Rotate(nowUtc, replacement.TokenHash);
        _dbContext.RefreshTokens.Add(replacement);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 1205 })
        {
            return false;
        }
    }

    public async Task<bool> TryRevokeAsync(string tokenHash, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
    {
        var count = await _dbContext.RefreshTokens
            .Where(token => token.TokenHash == tokenHash && token.RevokedAtUtc == null && token.ExpiresAtUtc > nowUtc)
            .ExecuteUpdateAsync(update => update.SetProperty(token => token.RevokedAtUtc, nowUtc), cancellationToken);
        return count == 1;
    }
}
