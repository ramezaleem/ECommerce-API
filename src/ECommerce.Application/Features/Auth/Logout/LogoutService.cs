using ECommerce.Application.Abstractions.Identity;
namespace ECommerce.Application.Features.Auth.Logout;
public interface ILogoutService { Task LogoutAsync(LogoutRequest request, CancellationToken cancellationToken = default); }
public sealed class LogoutService : ILogoutService
{
    private readonly IRefreshTokenRepository _tokens;
    private readonly TimeProvider _clock;
    public LogoutService(IRefreshTokenRepository tokens, TimeProvider clock) { _tokens = tokens; _clock = clock; }
    public async Task LogoutAsync(LogoutRequest request, CancellationToken cancellationToken = default)
    {
        var fingerprint = RefreshTokenFingerprint.Compute(request.RefreshToken);
        await _tokens.TryRevokeAsync(fingerprint, _clock.GetUtcNow(), cancellationToken);
    }
}
