using System.Security.Cryptography;

using ECommerce.Application.Abstractions.Identity;
using ECommerce.Domain.Identity;
namespace ECommerce.Application.Features.Auth.Register;

public interface IRegistrationService
{
    Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
}

public sealed class RegistrationService : IRegistrationService
{
    private readonly IUserAccountRepository _accounts;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IEmailVerificationRepository _verificationTokens;
    private readonly IEmailSender _emailSender;
    private readonly TimeProvider _timeProvider;
    public RegistrationService(IUserAccountRepository accounts, IPasswordHasher passwordHasher, IEmailVerificationRepository verificationTokens, IEmailSender emailSender, TimeProvider timeProvider)
    { _accounts = accounts; _passwordHasher = passwordHasher; _verificationTokens = verificationTokens; _emailSender = emailSender; _timeProvider = timeProvider; }
    public async Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim(); var normalizedEmail = email.ToUpperInvariant();
        if (await _accounts.EmailExistsAsync(normalizedEmail, cancellationToken)) throw new EmailAlreadyRegisteredException();
        var now = _timeProvider.GetUtcNow();
        var account = UserAccount.Register(email, normalizedEmail, _passwordHasher.HashPassword(request.Password), now);
        await _accounts.AddAsync(account, cancellationToken);
        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        await _verificationTokens.AddAsync(EmailVerificationToken.Create(account.Id, VerificationTokenFingerprint.Compute(rawToken), now, now.AddHours(24)), cancellationToken);
        await _emailSender.SendAsync(new EmailMessage(email, "Verify your email", $"Submit this token to POST /api/auth/verify-email within 24 hours: {rawToken}"), cancellationToken);
        return new RegisterResponse(account.Id, account.Email, account.CreatedAtUtc);
    }
}



