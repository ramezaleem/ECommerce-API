using ECommerce.Domain.Identity;
namespace ECommerce.Application.Abstractions.Identity;
public interface IEmailVerificationRepository
{
    Task AddAsync(EmailVerificationToken token, CancellationToken cancellationToken = default);
    Task<bool> ConsumeAsync(string tokenHash, DateTimeOffset nowUtc, CancellationToken cancellationToken = default);
}
