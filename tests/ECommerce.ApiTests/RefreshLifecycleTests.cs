using ECommerce.Application.Abstractions.Identity;
using ECommerce.Application.Features.Auth.Refresh;
using ECommerce.Domain.Identity;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.ApiTests;

public class RefreshLifecycleTests
{
    [Fact]
    public async Task Refresh_rotates_once_and_reuse_revokes_the_token_family()
    {
        var now = DateTimeOffset.Parse("2030-01-01T00:00:00Z");
        var userId = Guid.NewGuid();
        const string oldSecret = "old-refresh-secret";
        var oldHash = RefreshTokenFingerprint.Compute(oldSecret);
        var familyId = Guid.NewGuid();
        var oldToken = RefreshToken.Create(userId, familyId, oldHash, now.AddDays(-1), now.AddDays(29));
        var repository = new FakeRefreshTokenRepository(oldToken);
        var tokenService = new FakeTokenService();
        var service = new RefreshTokenService(repository, tokenService, new FixedTimeProvider(now));

        var rotated = await service.RefreshAsync(new RefreshRequest { RefreshToken = oldSecret });
        var replacement = Assert.Single(repository.Tokens, token => token.TokenHash == RefreshTokenFingerprint.Compute(rotated.RefreshToken));
        Assert.NotNull(oldToken.RevokedAtUtc);
        Assert.Equal(replacement.TokenHash, oldToken.ReplacedByTokenHash);
        Assert.Equal(familyId, replacement.FamilyId);

        await Assert.ThrowsAsync<InvalidRefreshTokenException>(() => service.RefreshAsync(new RefreshRequest { RefreshToken = oldSecret }));
        Assert.All(repository.Tokens.Where(token => token.FamilyId == familyId), token => Assert.NotNull(token.RevokedAtUtc));
    }

    [Fact]
    public async Task Expired_and_logged_out_refresh_tokens_cannot_be_used()
    {
        var now = DateTimeOffset.Parse("2030-01-01T00:00:00Z");
        var expiredSecret = "expired-secret";
        var expired = RefreshToken.Create(Guid.NewGuid(), Guid.NewGuid(), RefreshTokenFingerprint.Compute(expiredSecret), now.AddDays(-2), now.AddDays(-1));
        var activeSecret = "active-secret";
        var active = RefreshToken.Create(Guid.NewGuid(), Guid.NewGuid(), RefreshTokenFingerprint.Compute(activeSecret), now.AddDays(-1), now.AddDays(29));
        var repository = new FakeRefreshTokenRepository(expired, active);
        var service = new RefreshTokenService(repository, new FakeTokenService(), new FixedTimeProvider(now));

        await Assert.ThrowsAsync<InvalidRefreshTokenException>(() => service.RefreshAsync(new RefreshRequest { RefreshToken = expiredSecret }));
        await service.RevokeAsync(new RefreshRequest { RefreshToken = activeSecret });
        await Assert.ThrowsAsync<InvalidRefreshTokenException>(() => service.RefreshAsync(new RefreshRequest { RefreshToken = activeSecret }));
        Assert.NotNull(active.RevokedAtUtc);
    }

    [Fact]
    public async Task Concurrent_reuse_has_at_most_one_success_and_revokes_the_family()
    {
        var now = DateTimeOffset.Parse("2030-01-01T00:00:00Z");
        const string secret = "concurrent-refresh";
        var familyId = Guid.NewGuid();
        var token = RefreshToken.Create(Guid.NewGuid(), familyId, RefreshTokenFingerprint.Compute(secret), now.AddDays(-1), now.AddDays(29));
        var repository = new FakeRefreshTokenRepository(token);
        var service = new RefreshTokenService(repository, new FakeTokenService(), new FixedTimeProvider(now));

        var outcomes = await Task.WhenAll(AttemptRefresh(service, secret), AttemptRefresh(service, secret));

        Assert.Equal(1, outcomes.Count(success => success));
        Assert.All(repository.Tokens.Where(item => item.FamilyId == familyId), item => Assert.NotNull(item.RevokedAtUtc));
    }

    [Fact]
    public void Refresh_token_hash_is_unique_and_migration_is_discoverable()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=(local);Database=NotConnected;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        using var context = new ApplicationDbContext(options);
        var entity = context.Model.FindEntityType(typeof(RefreshToken));
        var hashIndex = Assert.Single(entity!.GetIndexes(), index => index.Properties.Any(property => property.Name == nameof(RefreshToken.TokenHash)));

        Assert.True(hashIndex.IsUnique);
        Assert.Equal("UX_RefreshTokens_TokenHash", hashIndex.GetDatabaseName());
        Assert.Contains("20260622000001_CreateRefreshTokens", context.Database.GetMigrations());
    }

    private static async Task<bool> AttemptRefresh(IRefreshTokenService service, string token)
    {
        try
        {
            await service.RefreshAsync(new RefreshRequest { RefreshToken = token });
            return true;
        }
        catch (InvalidRefreshTokenException)
        {
            return false;
        }
    }

    private sealed class FakeRefreshTokenRepository : IRefreshTokenRepository
    {
        private readonly object _sync = new();
        public FakeRefreshTokenRepository(params RefreshToken[] tokens) => Tokens.AddRange(tokens);
        public List<RefreshToken> Tokens { get; } = new();

        public Task AddAsync(RefreshToken token, CancellationToken cancellationToken = default)
        {
            lock (_sync) Tokens.Add(token);
            return Task.CompletedTask;
        }

        public Task<ActiveRefreshToken?> FindActiveAsync(string tokenHash, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
        {
            lock (_sync)
            {
                var token = Tokens.SingleOrDefault(candidate => candidate.TokenHash == tokenHash && candidate.IsActiveAt(nowUtc));
                return Task.FromResult(token is null ? null : new ActiveRefreshToken(token.UserAccountId, token.FamilyId));
            }
        }

        public Task RevokeFamilyOnReuseAsync(string tokenHash, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
        {
            lock (_sync)
            {
                var token = Tokens.SingleOrDefault(candidate => candidate.TokenHash == tokenHash);
                if (token?.ReplacedByTokenHash is not null)
                    foreach (var familyToken in Tokens.Where(candidate => candidate.FamilyId == token.FamilyId)) familyToken.Revoke(nowUtc);
            }
            return Task.CompletedTask;
        }

        public Task<bool> TryRotateAsync(string tokenHash, DateTimeOffset nowUtc, RefreshToken replacement, CancellationToken cancellationToken = default)
        {
            lock (_sync)
            {
                var token = Tokens.SingleOrDefault(candidate => candidate.TokenHash == tokenHash);
                if (token is null || token.UserAccountId != replacement.UserAccountId || token.FamilyId != replacement.FamilyId)
                    return Task.FromResult(false);
                if (!token.IsActiveAt(nowUtc))
                {
                    if (token.ReplacedByTokenHash is not null)
                        foreach (var familyToken in Tokens.Where(candidate => candidate.FamilyId == token.FamilyId)) familyToken.Revoke(nowUtc);
                    return Task.FromResult(false);
                }
                token.Rotate(nowUtc, replacement.TokenHash);
                Tokens.Add(replacement);
                return Task.FromResult(true);
            }
        }

        public Task<bool> TryRevokeAsync(string tokenHash, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
        {
            lock (_sync)
            {
                var token = Tokens.SingleOrDefault(candidate => candidate.TokenHash == tokenHash);
                if (token is null || !token.IsActiveAt(nowUtc)) return Task.FromResult(false);
                token.Revoke(nowUtc);
                return Task.FromResult(true);
            }
        }
    }

    private sealed class FakeTokenService : ITokenService
    {
        private int _sequence;
        public IssuedTokenPair CreateTokenPair(TokenSubject subject)
        {
            var value = Interlocked.Increment(ref _sequence);
            return new IssuedTokenPair($"access-{value}", DateTimeOffset.Parse("2030-01-01T00:15:00Z"),
                $"next-refresh-{value}", DateTimeOffset.Parse("2030-01-31T00:00:00Z"));
        }
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;
        public FixedTimeProvider(DateTimeOffset now) => _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
    }
}
