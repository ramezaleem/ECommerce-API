using ECommerce.Application.Abstractions.Identity;
using ECommerce.Application.Features.Auth.Google;
using ECommerce.Domain.Identity;

namespace ECommerce.ApiTests;
public class GoogleAuthTests
{
    [Fact]
    public async Task Verified_google_identity_creates_verified_account_and_issues_tokens()
    {
        var accounts = new Accounts(); var refresh = new Refresh(); var now = DateTimeOffset.UtcNow;
        var service = new GoogleAuthService(new Validator(new GoogleIdentity("buyer@example.test", true, "google-sub")), accounts, new Hasher(), new Tokens(), refresh, new Clock(now));
        var result = await service.AuthenticateAsync(new GoogleAuthRequest { IdToken = "signed-token" });
        var account = Assert.Single(accounts.Items);
        Assert.True(account.IsEmailVerified); Assert.Equal(account.Id, result.UserId); Assert.Single(refresh.Items);
    }
    [Fact]
    public async Task Unverified_google_email_is_rejected_without_creating_an_account()
    {
        var accounts = new Accounts(); var refresh = new Refresh();
        var service = new GoogleAuthService(new Validator(new GoogleIdentity("buyer@example.test", false, "google-sub")), accounts, new Hasher(), new Tokens(), refresh, new Clock(DateTimeOffset.UtcNow));
        await Assert.ThrowsAsync<InvalidGoogleTokenException>(() => service.AuthenticateAsync(new GoogleAuthRequest { IdToken = "token" }));
        Assert.Empty(accounts.Items); Assert.Empty(refresh.Items);
    }
    private sealed class Validator(GoogleIdentity? identity) : IGoogleIdTokenValidator { public Task<GoogleIdentity?> ValidateAsync(string token, CancellationToken ct = default) => Task.FromResult(identity); }
    private sealed class Accounts : IUserAccountRepository
    {
        public List<UserAccount> Items { get; } = new();
        public Task<UserAccount?> FindByNormalizedEmailAsync(string email, CancellationToken ct = default) => Task.FromResult(Items.SingleOrDefault(x => x.NormalizedEmail == email));
        public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default) => Task.FromResult(Items.Any(x => x.NormalizedEmail == email));
        public Task AddAsync(UserAccount account, CancellationToken ct = default) { Items.Add(account); return Task.CompletedTask; }
    }
    private sealed class Hasher : IPasswordHasher { public string HashPassword(string password) => "unusable:" + password; public bool VerifyPassword(string password, string hash) => false; }
    private sealed class Tokens : ITokenService { public IssuedTokenPair CreateTokenPair(TokenSubject subject) => new("access", DateTimeOffset.UtcNow.AddMinutes(5), "refresh-token", DateTimeOffset.UtcNow.AddDays(2)); }
    private sealed class Refresh : IRefreshTokenRepository
    {
        public List<RefreshToken> Items { get; } = new();
        public Task AddAsync(RefreshToken token, CancellationToken ct = default) { Items.Add(token); return Task.CompletedTask; }
        public Task<ActiveRefreshToken?> FindActiveAsync(string hash, DateTimeOffset now, CancellationToken ct = default) => Task.FromResult<ActiveRefreshToken?>(null);
        public Task RevokeFamilyOnReuseAsync(string hash, DateTimeOffset now, CancellationToken ct = default) => Task.CompletedTask;
        public Task<bool> TryRotateAsync(string hash, DateTimeOffset now, RefreshToken replacement, CancellationToken ct = default) => Task.FromResult(false);
        public Task<bool> TryRevokeAsync(string hash, DateTimeOffset now, CancellationToken ct = default) => Task.FromResult(false);
    }
    private sealed class Clock(DateTimeOffset now) : TimeProvider { public override DateTimeOffset GetUtcNow() => now; }
}
