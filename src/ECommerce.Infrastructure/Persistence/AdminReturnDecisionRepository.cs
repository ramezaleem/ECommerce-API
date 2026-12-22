using ECommerce.Application.Features.Returns.Admin;
using ECommerce.Application.Abstractions.Inventory;
using ECommerce.Domain.Orders;
using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace ECommerce.Infrastructure.Persistence;

public sealed class AdminReturnDecisionRepository : IAdminReturnDecisionRepository
{
    private readonly ApplicationDbContext _db;
    private readonly IInventoryService _inventory;
    public AdminReturnDecisionRepository(ApplicationDbContext db, IInventoryService inventory)
    {
        _db = db;
        _inventory = inventory;
    }

    public Task<ReturnRequest?> FindAsync(Guid returnRequestId, CancellationToken cancellationToken = default) =>
        _db.ReturnRequests.Include(request => request.Items)
            .SingleOrDefaultAsync(request => request.Id == returnRequestId, cancellationToken);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var approvedRequests = _db.ChangeTracker.Entries<ReturnRequest>()
            .Where(entry => entry.State == EntityState.Modified &&
                entry.Property(request => request.Status).OriginalValue == ReturnRequestStatus.Pending &&
                entry.Entity.Status == ReturnRequestStatus.Approved)
            .Select(entry => entry.Entity)
            .ToArray();
        await using var transaction = approvedRequests.Length == 0
            ? null
            : await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        try
        {
            foreach (var request in approvedRequests)
            {
                foreach (var item in request.Items)
                {
                    var result = await _inventory.RestoreReturnedAsync(
                        new InventoryAdjustment(request.OrderId, item.ProductId, item.Quantity,
                            request.DecidedByUserId!.Value, request.Id),
                        cancellationToken);
                    if (result is not (InventoryOperationResult.Success or InventoryOperationResult.AlreadyApplied))
                        throw new AdminReturnDecisionException(AdminReturnDecisionFailure.InventoryRestoreFailed);
                }
            }

            await _db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
                await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            if (transaction is not null) await transaction.RollbackAsync(CancellationToken.None);
            throw new AdminReturnDecisionException(AdminReturnDecisionFailure.ConcurrencyConflict);
        }
        catch (SqlException exception) when (exception.Number == 1205 ||
            (exception.Number is 2601 or 2627) && exception.Message.Contains("UX_InventoryTransactions_Order_Product_Reason", StringComparison.OrdinalIgnoreCase))
        {
            if (transaction is not null) await transaction.RollbackAsync(CancellationToken.None);
            throw new AdminReturnDecisionException(AdminReturnDecisionFailure.ConcurrencyConflict);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException sqlException &&
            (sqlException.Number == 1205 ||
                (sqlException.Number is 2601 or 2627) && sqlException.Message.Contains("UX_InventoryTransactions_Order_Product_Reason", StringComparison.OrdinalIgnoreCase)))
        {
            if (transaction is not null) await transaction.RollbackAsync(CancellationToken.None);
            throw new AdminReturnDecisionException(AdminReturnDecisionFailure.ConcurrencyConflict);
        }
        catch
        {
            if (transaction is not null) await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}
