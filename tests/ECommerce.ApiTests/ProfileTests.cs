using ECommerce.Application.Features.Profile;
using ECommerce.Domain.Identity;
namespace ECommerce.ApiTests;
public sealed class ProfileTests
{
    [Fact]
    public async Task Profile_read_and_update_operate_on_the_authenticated_users_account()
    {
        var account = UserAccount.Register("own@example.test", "OWN@EXAMPLE.TEST", "hash", DateTimeOffset.UtcNow);
        var other = UserAccount.Register("other@example.test", "OTHER@EXAMPLE.TEST", "hash", DateTimeOffset.UtcNow);
        var repository = new FakeProfileRepository(account, other);
        var service = new ProfileService(repository);
        var updated = await service.UpdateAsync(account.Id, new UpdateProfileRequest { DisplayName = "Buyer One", PhoneNumber = "+1 555 0100" });
        Assert.Equal("Buyer One", updated.DisplayName); Assert.Equal("+1 555 0100", updated.PhoneNumber);
        Assert.Null(other.DisplayName); Assert.Equal("own@example.test", (await service.GetAsync(account.Id)).Email);
    }
    [Fact]
    public async Task Profile_update_for_unknown_user_is_rejected()
    {
        var service = new ProfileService(new FakeProfileRepository());
        await Assert.ThrowsAsync<ProfileNotFoundException>(() => service.UpdateAsync(Guid.NewGuid(), new UpdateProfileRequest { DisplayName = "Someone" }));
    }
    [Fact]
    public void Profile_validator_rejects_missing_or_oversized_fields()
    {
        var validator = new UpdateProfileRequestValidator();
        Assert.False(validator.Validate(new UpdateProfileRequest { DisplayName = "   " }).IsValid);
        Assert.False(validator.Validate(new UpdateProfileRequest { DisplayName = new string('x', 101), PhoneNumber = new string('1', 33) }).IsValid);
    }
    private sealed class FakeProfileRepository(params UserAccount[] users) : IUserProfileRepository
    {
        private readonly List<UserAccount> _users = users.ToList();
        public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(_users.SingleOrDefault(x => x.Id == id));
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }
}
