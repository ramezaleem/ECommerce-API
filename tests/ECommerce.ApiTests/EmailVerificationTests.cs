using ECommerce.Application.Abstractions.Identity;
using ECommerce.Application.Features.Auth.VerifyEmail;

namespace ECommerce.ApiTests;
public class EmailVerificationTests
{
    [Fact]
    public async Task Valid_verification_token_is_consumed_once()
    {
        var now = DateTimeOffset.Parse("2030-01-01T00:00:00Z");
        var token = "verification-secret";
        var repo = new FakeRepository(VerificationTokenFingerprint.Compute(token), true);
        var service = new VerifyEmailService(repo, new FixedClock(now));
        await service.VerifyAsync(new VerifyEmailRequest { Token = token });
        Assert.Equal(1, repo.Calls);
        await Assert.ThrowsAsync<InvalidVerificationTokenException>(() => service.VerifyAsync(new VerifyEmailRequest { Token = token }));
    }

    [Fact]
    public async Task Expired_or_unknown_token_is_rejected()
    {
        var repo = new FakeRepository("other-hash", false);
        var service = new VerifyEmailService(repo, new FixedClock(DateTimeOffset.UtcNow));
        await Assert.ThrowsAsync<InvalidVerificationTokenException>(() => service.VerifyAsync(new VerifyEmailRequest { Token = "bad-token" }));
    }

    private sealed class FakeRepository : IEmailVerificationRepository
    {
        private readonly string _hash; private bool _active;
        public int Calls { get; private set; }
        public FakeRepository(string hash, bool active) { _hash = hash; _active = active; }
        public Task AddAsync(ECommerce.Domain.Identity.EmailVerificationToken token, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<bool> ConsumeAsync(string tokenHash, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
        { Calls++; var valid = _active && tokenHash == _hash; _active = false; return Task.FromResult(valid); }
    }
    private sealed class FixedClock : TimeProvider
    { private readonly DateTimeOffset _now; public FixedClock(DateTimeOffset now) => _now = now; public override DateTimeOffset GetUtcNow() => _now; }
}
