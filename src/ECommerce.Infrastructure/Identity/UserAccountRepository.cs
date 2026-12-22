using ECommerce.Application.Abstractions.Identity;
using ECommerce.Application.Features.Auth.Register;
using ECommerce.Domain.Identity;
using ECommerce.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Identity;

public sealed class UserAccountRepository : IUserAccountRepository
{
    private const string EmailIndexName = "UX_UserAccounts_NormalizedEmail";
    private readonly ApplicationDbContext _dbContext;

    public UserAccountRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<UserAccount?> FindByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        _dbContext.UserAccounts.AsNoTracking().FirstOrDefaultAsync(user => user.NormalizedEmail == normalizedEmail, cancellationToken);

    public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        _dbContext.UserAccounts.AnyAsync(user => user.NormalizedEmail == normalizedEmail, cancellationToken);

    public async Task AddAsync(UserAccount account, CancellationToken cancellationToken = default)
    {
        _dbContext.UserAccounts.Add(account);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsNormalizedEmailConflict(exception))
        {
            throw new EmailAlreadyRegisteredException();
        }
    }

    private static bool IsNormalizedEmailConflict(DbUpdateException exception)
    {
        var sqlException = exception.GetBaseException() as SqlException;
        return sqlException is { Number: 2601 or 2627 } &&
            sqlException.Message.Contains(EmailIndexName, StringComparison.OrdinalIgnoreCase);
    }
}

