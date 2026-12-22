using ECommerce.Application.Abstractions.Identity;
namespace ECommerce.Application.Features.Auth.VerifyEmail;
public interface IVerifyEmailService { Task VerifyAsync(VerifyEmailRequest request, CancellationToken cancellationToken = default); }
public sealed class VerifyEmailService : IVerifyEmailService
{
    private readonly IEmailVerificationRepository _tokens; private readonly TimeProvider _clock;
    public VerifyEmailService(IEmailVerificationRepository tokens, TimeProvider clock) { _tokens = tokens; _clock = clock; }
    public async Task VerifyAsync(VerifyEmailRequest request, CancellationToken cancellationToken = default)
    { if (!await _tokens.ConsumeAsync(VerificationTokenFingerprint.Compute(request.Token), _clock.GetUtcNow(), cancellationToken)) throw new InvalidVerificationTokenException(); }
}
