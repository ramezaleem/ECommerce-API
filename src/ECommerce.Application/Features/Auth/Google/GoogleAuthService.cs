using ECommerce.Application.Abstractions.Identity;
using ECommerce.Domain.Identity;
namespace ECommerce.Application.Features.Auth.Google;
public sealed class GoogleAuthService : IGoogleAuthService
{
    private readonly IGoogleIdTokenValidator _validator; private readonly IUserAccountRepository _accounts; private readonly IPasswordHasher _hasher; private readonly ITokenService _tokens; private readonly IRefreshTokenRepository _refresh; private readonly TimeProvider _clock;
    public GoogleAuthService(IGoogleIdTokenValidator validator, IUserAccountRepository accounts, IPasswordHasher hasher, ITokenService tokens, IRefreshTokenRepository refresh, TimeProvider clock) { _validator=validator; _accounts=accounts; _hasher=hasher; _tokens=tokens; _refresh=refresh; _clock=clock; }
    public async Task<GoogleAuthResponse> AuthenticateAsync(GoogleAuthRequest request, CancellationToken cancellationToken = default)
    {
        var identity = await _validator.ValidateAsync(request.IdToken, cancellationToken);
        if (identity is null || !identity.EmailVerified || string.IsNullOrWhiteSpace(identity.Subject) || string.IsNullOrWhiteSpace(identity.Email)) throw new InvalidGoogleTokenException();
        var email = identity.Email.Trim(); var normalized = email.ToUpperInvariant();
        var account = await _accounts.FindByNormalizedEmailAsync(normalized, cancellationToken);
        if (account is null) { var now = _clock.GetUtcNow(); account = UserAccount.Register(email, normalized, _hasher.HashPassword(Guid.NewGuid().ToString("N")), now); account.MarkEmailVerified(now); await _accounts.AddAsync(account, cancellationToken); }
        else if (!account.IsEmailVerified) throw new InvalidGoogleTokenException();
        var pair = _tokens.CreateTokenPair(new TokenSubject(account.Id.ToString("D"), new[] { IdentityRoles.Customer }));
        await _refresh.AddAsync(RefreshToken.Create(account.Id, Guid.NewGuid(), RefreshTokenFingerprint.Compute(pair.RefreshToken), _clock.GetUtcNow(), pair.RefreshTokenExpiresAtUtc), cancellationToken);
        return new(account.Id, account.Email, pair.AccessToken, pair.AccessTokenExpiresAtUtc, pair.RefreshToken, pair.RefreshTokenExpiresAtUtc);
    }
}
