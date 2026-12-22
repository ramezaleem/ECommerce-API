using ECommerce.Application.Abstractions.Identity;

namespace ECommerce.Application.Features.Auth.Login;

public interface ILoginService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}

public sealed class LoginService : ILoginService
{
    private readonly IUserAccountRepository _accounts;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly TimeProvider _timeProvider;

    public LoginService(IUserAccountRepository accounts, IPasswordHasher passwordHasher, ITokenService tokenService, IRefreshTokenRepository refreshTokens, TimeProvider timeProvider)
    {
        _accounts = accounts;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _refreshTokens = refreshTokens;
        _timeProvider = timeProvider;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var account = await _accounts.FindByNormalizedEmailAsync(normalizedEmail, cancellationToken);
        if (account is null || !_passwordHasher.VerifyPassword(request.Password, account.PasswordHash))
            throw new InvalidCredentialsException();

        if (!account.IsEmailVerified) throw new EmailNotVerifiedException();

        var tokens = _tokenService.CreateTokenPair(new TokenSubject(account.Id.ToString("D"), new[] { IdentityRoles.Customer }));
        var now = _timeProvider.GetUtcNow();
        await _refreshTokens.AddAsync(ECommerce.Domain.Identity.RefreshToken.Create(
            account.Id, Guid.NewGuid(), RefreshTokenFingerprint.Compute(tokens.RefreshToken), now, tokens.RefreshTokenExpiresAtUtc), cancellationToken);
        return new LoginResponse(
            account.Id,
            account.Email,
            tokens.AccessToken,
            tokens.AccessTokenExpiresAtUtc,
            tokens.RefreshToken,
            tokens.RefreshTokenExpiresAtUtc);
    }
}




