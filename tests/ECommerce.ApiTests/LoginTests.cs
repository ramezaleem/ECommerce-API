using System.IdentityModel.Tokens.Jwt;
using System.Text.Json;
using ECommerce.API.Middleware;
using ECommerce.Application.Abstractions.Identity;
using ECommerce.Application.Features.Auth.Login;
using ECommerce.Domain.Identity;
using ECommerce.Infrastructure.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ECommerce.ApiTests;

public class LoginTests
{
    [Fact]
    public async Task Valid_credentials_return_tokens_and_persist_only_refresh_fingerprint()
    {
        var account = MakeAccount();
        var repository = new FakeUserAccountRepository(account);
        var hasher = new FakePasswordHasher(verify: true);
        var tokens = new FakeTokenService();
        var refreshTokens = new FakeRefreshTokenRepository();
        var now = DateTimeOffset.Parse("2030-01-01T00:00:00Z");
        var service = new LoginService(repository, hasher, tokens, refreshTokens, new FixedTimeProvider(now));

        var response = await service.LoginAsync(new LoginRequest { Email = " customer@example.test ", Password = "correct horse 123" });

        Assert.Equal(account.Id, response.UserId);
        Assert.Equal("access-test", response.AccessToken);
        Assert.Equal("refresh-test", response.RefreshToken);
        Assert.Equal("CUSTOMER@EXAMPLE.TEST", repository.LookedUpEmail);
        Assert.True(hasher.WasCalled);
        var stored = Assert.Single(refreshTokens.Tokens);
        Assert.NotEqual(response.RefreshToken, stored.TokenHash);
        Assert.Equal(RefreshTokenFingerprint.Compute(response.RefreshToken), stored.TokenHash);
        Assert.Equal(now, stored.CreatedAtUtc);
    }

    [Fact]
    public async Task Unknown_email_and_wrong_password_produce_the_same_generic_failure()
    {
        var hasher = new FakePasswordHasher(verify: false);
        var tokens = new FakeTokenService();
        var missingAccountService = new LoginService(new FakeUserAccountRepository(null), hasher, tokens,
            new FakeRefreshTokenRepository(), new FixedTimeProvider(DateTimeOffset.UtcNow));
        var wrongPasswordService = new LoginService(new FakeUserAccountRepository(MakeAccount()), hasher, tokens,
            new FakeRefreshTokenRepository(), new FixedTimeProvider(DateTimeOffset.UtcNow));

        var missing = await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            missingAccountService.LoginAsync(new LoginRequest { Email = "missing@example.test", Password = "wrong password" }));
        var wrong = await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            wrongPasswordService.LoginAsync(new LoginRequest { Email = "customer@example.test", Password = "wrong password" }));

        Assert.Equal(missing.Message, wrong.Message);
        Assert.False(tokens.WasCalled);
    }

    [Fact]
    public void Jwt_token_service_returns_signed_access_jwt_and_opaque_refresh_secret()
    {
        var service = new JwtTokenService(
            Options.Create(new JwtOptions
            {
                Key = "0123456789abcdef0123456789abcdef", Issuer = "ecommerce-api", Audience = "ecommerce-clients",
                ExpiryMinutes = 15, RefreshTokenExpiryDays = 30
            }),
            new FixedTimeProvider(DateTimeOffset.Parse("2030-01-01T00:00:00Z")));

        var pair = service.CreateTokenPair(new TokenSubject("user-42"));
        var access = new JwtSecurityTokenHandler().ReadJwtToken(pair.AccessToken);

        Assert.Equal("user-42", access.Subject);
        Assert.Equal("access", access.Claims.Single(claim => claim.Type == "token_use").Value);
        Assert.DoesNotContain('.', pair.RefreshToken);
        Assert.Equal(DateTimeOffset.Parse("2030-01-01T00:15:00Z"), pair.AccessTokenExpiresAtUtc);
        Assert.Equal(DateTimeOffset.Parse("2030-01-31T00:00:00Z"), pair.RefreshTokenExpiresAtUtc);
    }

    [Fact]
    public void Jwt_token_service_rejects_missing_signing_configuration()
    {
        var service = new JwtTokenService(Options.Create(new JwtOptions { Issuer = "ecommerce-api", Audience = "clients" }), TimeProvider.System);
        Assert.Throws<InvalidOperationException>(() => service.CreateTokenPair(new TokenSubject("user-42")));
    }

    [Fact]
    public async Task Invalid_login_is_returned_as_401_problem_details()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddProblemDetails();
        using var provider = services.BuildServiceProvider();
        using var responseBody = new MemoryStream();
        var context = new DefaultHttpContext { RequestServices = provider };
        context.Request.Path = "/api/auth/login";
        context.Response.Body = responseBody;
        var middleware = new GlobalExceptionMiddleware(
            _ => throw new InvalidCredentialsException(),
            provider.GetRequiredService<ILogger<GlobalExceptionMiddleware>>(),
            provider.GetRequiredService<IProblemDetailsService>());

        await middleware.InvokeAsync(context);
        responseBody.Position = 0;
        using var problem = await JsonDocument.ParseAsync(responseBody);
        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
        Assert.Equal("Invalid credentials", problem.RootElement.GetProperty("title").GetString());
    }

    private static UserAccount MakeAccount() { var account = UserAccount.Register(
        "Customer@Example.test", "CUSTOMER@EXAMPLE.TEST", "stored-hash", DateTimeOffset.Parse("2030-01-01T00:00:00Z")); account.MarkEmailVerified(DateTimeOffset.Parse("2030-01-01T00:00:00Z")); return account; }

    private sealed class FakeUserAccountRepository : IUserAccountRepository
    {
        private readonly UserAccount? _account;
        public FakeUserAccountRepository(UserAccount? account) => _account = account;
        public string? LookedUpEmail { get; private set; }
        public Task<UserAccount?> FindByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
        {
            LookedUpEmail = normalizedEmail;
            return Task.FromResult(_account?.NormalizedEmail == normalizedEmail ? _account : null);
        }
        public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task AddAsync(UserAccount account, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakePasswordHasher : IPasswordHasher
    {
        private readonly bool _verify;
        public FakePasswordHasher(bool verify) => _verify = verify;
        public bool WasCalled { get; private set; }
        public string HashPassword(string password) => throw new NotSupportedException();
        public bool VerifyPassword(string password, string passwordHash) { WasCalled = true; return _verify && passwordHash == "stored-hash"; }
    }

    private sealed class FakeTokenService : ITokenService
    {
        public bool WasCalled { get; private set; }
        public IssuedTokenPair CreateTokenPair(TokenSubject subject)
        {
            WasCalled = true;
            return new IssuedTokenPair("access-test", DateTimeOffset.Parse("2030-01-01T00:15:00Z"),
                "refresh-test", DateTimeOffset.Parse("2030-01-31T00:00:00Z"));
        }
    }

    private sealed class FakeRefreshTokenRepository : IRefreshTokenRepository
    {
        public List<RefreshToken> Tokens { get; } = new();
        public Task AddAsync(RefreshToken token, CancellationToken cancellationToken = default) { Tokens.Add(token); return Task.CompletedTask; }
        public Task<ActiveRefreshToken?> FindActiveAsync(string tokenHash, DateTimeOffset nowUtc, CancellationToken cancellationToken = default) =>
            Task.FromResult(Tokens.FirstOrDefault(token => token.TokenHash == tokenHash && token.IsActiveAt(nowUtc)) is { } token
                ? new ActiveRefreshToken(token.UserAccountId, token.FamilyId) : null);
        public Task<bool> TryRotateAsync(string tokenHash, DateTimeOffset nowUtc, RefreshToken replacement, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task RevokeFamilyOnReuseAsync(string tokenHash, DateTimeOffset nowUtc, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<bool> TryRevokeAsync(string tokenHash, DateTimeOffset nowUtc, CancellationToken cancellationToken = default) => Task.FromResult(false);
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;
        public FixedTimeProvider(DateTimeOffset now) => _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
    }
}


