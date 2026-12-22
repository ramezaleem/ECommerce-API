using System.Data;
using ECommerce.Application.Abstractions.Inventory;
using ECommerce.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ECommerce.Infrastructure.Persistence;

public sealed class InventoryRepository : IInventoryRepository
{
    private readonly ApplicationDbContext _db;
    private readonly TimeProvider _clock;

    public InventoryRepository(ApplicationDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public Task<InventoryOperationResult> TryReserveAsync(
        InventoryAdjustment adjustment,
        CancellationToken cancellationToken = default) => adjustment is null
            ? Task.FromResult(InventoryOperationResult.InvalidRequest)
            : ApplyAsync(adjustment, InventoryTransactionReason.OrderReservation, -adjustment.Quantity, cancellationToken);

    public Task<InventoryOperationResult> TryReleaseAsync(
        InventoryAdjustment adjustment,
        CancellationToken cancellationToken = default) => adjustment is null
            ? Task.FromResult(InventoryOperationResult.InvalidRequest)
            : ApplyAsync(adjustment, InventoryTransactionReason.OrderCancellation, adjustment.Quantity, cancellationToken);

    public Task<InventoryOperationResult> TryRestoreReturnedAsync(
        InventoryAdjustment adjustment,
        CancellationToken cancellationToken = default) => adjustment is null || adjustment.ReturnRequestId is null
            ? Task.FromResult(InventoryOperationResult.InvalidRequest)
            : ApplyAsync(adjustment, InventoryTransactionReason.ReturnRestock, adjustment.Quantity, cancellationToken);

    private async Task<InventoryOperationResult> ApplyAsync(
        InventoryAdjustment adjustment,
        InventoryTransactionReason reason,
        int quantityDelta,
        CancellationToken cancellationToken)
    {
        IDbContextTransaction? ownedTransaction = null;
        if (_db.Database.CurrentTransaction is null)
        {
            ownedTransaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        }

        try
        {
            var alreadyApplied = await _db.InventoryTransactions.AsNoTracking()
                .AnyAsync(transaction => transaction.OrderId == adjustment.OrderId &&
                    transaction.ProductId == adjustment.ProductId && transaction.Reason == reason &&
                    transaction.ReturnRequestId == adjustment.ReturnRequestId,
                    cancellationToken);
            if (alreadyApplied)
            {
                if (ownedTransaction is not null) await ownedTransaction.CommitAsync(cancellationToken);
                return InventoryOperationResult.AlreadyApplied;
            }

            var updated = reason == InventoryTransactionReason.OrderReservation
                ? await _db.Products
                    .Where(product => product.Id == adjustment.ProductId && product.IsActive && product.StockQuantity >= adjustment.Quantity)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(product => product.StockQuantity, product => product.StockQuantity - adjustment.Quantity)
                        .SetProperty(product => product.Version, _ => Guid.NewGuid()), cancellationToken)
                : await _db.Products
                    .Where(product => product.Id == adjustment.ProductId && product.StockQuantity <= int.MaxValue - adjustment.Quantity)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(product => product.StockQuantity, product => product.StockQuantity + adjustment.Quantity)
                        .SetProperty(product => product.Version, _ => Guid.NewGuid()), cancellationToken);

            if (updated != 1)
            {
                var exists = await _db.Products.AsNoTracking()
                    .AnyAsync(product => product.Id == adjustment.ProductId &&
                        (reason == InventoryTransactionReason.OrderCancellation || product.IsActive),
                        cancellationToken);
                var failure = !exists
                    ? InventoryOperationResult.ProductUnavailable
                    : reason == InventoryTransactionReason.OrderReservation
                        ? InventoryOperationResult.InsufficientStock
                        : InventoryOperationResult.StockLimitExceeded;
                if (ownedTransaction is not null) await ownedTransaction.CommitAsync(cancellationToken);
                return failure;
            }

            _db.InventoryTransactions.Add(InventoryTransaction.Create(
                adjustment.ProductId,
                adjustment.OrderId,
                adjustment.ActorUserId,
                quantityDelta,
                reason,
                _clock.GetUtcNow(),
                adjustment.ReturnRequestId));
            await _db.SaveChangesAsync(cancellationToken);

            if (ownedTransaction is not null) await ownedTransaction.CommitAsync(cancellationToken);
            return InventoryOperationResult.Success;
        }
        catch
        {
            if (ownedTransaction is not null) await ownedTransaction.RollbackAsync(CancellationToken.None);
            throw;
        }
        finally
        {
            if (ownedTransaction is not null) await ownedTransaction.DisposeAsync();
        }
    }
}
