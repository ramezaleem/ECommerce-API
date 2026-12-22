using ECommerce.Domain.Identity;

namespace ECommerce.Application.Abstractions.Identity;

/// <summary>Persists accounts using the normalized email as the uniqueness key.</summary>
public interface IUserAccountRepository
{
    Task<UserAccount?> FindByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task AddAsync(UserAccount account, CancellationToken cancellationToken = default);
}

