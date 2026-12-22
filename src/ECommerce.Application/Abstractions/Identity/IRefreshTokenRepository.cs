namespace ECommerce.Application.Abstractions.Identity;

public sealed record ActiveRefreshToken(Guid UserAccountId, Guid FamilyId);

public interface IRefreshTokenRepository
{
    Task AddAsync(ECommerce.Domain.Identity.RefreshToken token, CancellationToken cancellationToken = default);
    Task<ActiveRefreshToken?> FindActiveAsync(string tokenHash, DateTimeOffset nowUtc, CancellationToken cancellationToken = default);
    Task RevokeFamilyOnReuseAsync(string tokenHash, DateTimeOffset nowUtc, CancellationToken cancellationToken = default);
    Task<bool> TryRotateAsync(string tokenHash, DateTimeOffset nowUtc, ECommerce.Domain.Identity.RefreshToken replacement, CancellationToken cancellationToken = default);
    Task<bool> TryRevokeAsync(string tokenHash, DateTimeOffset nowUtc, CancellationToken cancellationToken = default);
}

