using ECommerce.Domain.Identity;
namespace ECommerce.Application.Features.Profile;
public interface IUserProfileRepository
{
    Task<UserAccount?> FindByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
public sealed class ProfileNotFoundException : Exception { public ProfileNotFoundException() : base("User profile was not found.") { } }
public interface IProfileService
{
    Task<ProfileResponse> GetAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<ProfileResponse> UpdateAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
}
public sealed class ProfileService : IProfileService
{
    private readonly IUserProfileRepository _repository;
    public ProfileService(IUserProfileRepository repository) => _repository = repository;
    public async Task<ProfileResponse> GetAsync(Guid userId, CancellationToken cancellationToken = default) => ToResponse(await GetAccount(userId, cancellationToken));
    public async Task<ProfileResponse> UpdateAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        var user = await GetAccount(userId, cancellationToken);
        user.UpdateProfile(request.DisplayName, request.PhoneNumber);
        await _repository.SaveChangesAsync(cancellationToken);
        return ToResponse(user);
    }
    private async Task<ECommerce.Domain.Identity.UserAccount> GetAccount(Guid userId, CancellationToken ct) =>
        await _repository.FindByIdAsync(userId, ct) ?? throw new ProfileNotFoundException();
    private static ProfileResponse ToResponse(ECommerce.Domain.Identity.UserAccount user) => new(user.Id, user.Email, user.DisplayName, user.PhoneNumber, user.CreatedAtUtc, user.EmailVerifiedAtUtc);
}
