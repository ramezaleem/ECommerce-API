using ECommerce.Application.Abstractions.Identity;
using ECommerce.Domain.Identity;

namespace ECommerce.Application.Features.Auth.Refresh;

public interface IRefreshTokenService
{
    Task<RefreshResponse> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken = default);
    Task RevokeAsync(RefreshRequest request, CancellationToken cancellationToken = default);
}

public sealed class RefreshTokenService : IRefreshTokenService
{
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly ITokenService _tokenService;
    private readonly TimeProvider _timeProvider;

    public RefreshTokenService(IRefreshTokenRepository refreshTokens, ITokenService tokenService, TimeProvider timeProvider)
    {
        _refreshTokens = refreshTokens;
        _tokenService = tokenService;
        _timeProvider = timeProvider;
    }

    public async Task<RefreshResponse> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken = default)
    {
        var oldHash = RefreshTokenFingerprint.Compute(request.RefreshToken);
        var now = _timeProvider.GetUtcNow();
        var current = await _refreshTokens.FindActiveAsync(oldHash, now, cancellationToken);
        if (current is null)
        {
            await _refreshTokens.RevokeFamilyOnReuseAsync(oldHash, now, cancellationToken);
            throw new InvalidRefreshTokenException();
        }

        var pair = _tokenService.CreateTokenPair(new TokenSubject(current.UserAccountId.ToString("D")));
        var replacementHash = RefreshTokenFingerprint.Compute(pair.RefreshToken);
        var replacement = RefreshToken.Create(
            current.UserAccountId,
            current.FamilyId,
            replacementHash,
            now,
            pair.RefreshTokenExpiresAtUtc);

        if (!await _refreshTokens.TryRotateAsync(oldHash, now, replacement, cancellationToken))
            throw new InvalidRefreshTokenException();

        return new RefreshResponse(pair.AccessToken, pair.AccessTokenExpiresAtUtc, pair.RefreshToken, pair.RefreshTokenExpiresAtUtc);
    }

    public async Task RevokeAsync(RefreshRequest request, CancellationToken cancellationToken = default)
    {
        var hash = RefreshTokenFingerprint.Compute(request.RefreshToken);
        await _refreshTokens.TryRevokeAsync(hash, _timeProvider.GetUtcNow(), cancellationToken);
    }
}
