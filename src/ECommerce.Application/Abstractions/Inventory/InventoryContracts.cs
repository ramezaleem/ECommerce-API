namespace ECommerce.Application.Abstractions.Inventory;

public enum InventoryOperationResult
{
    Success,
    ProductUnavailable,
    InsufficientStock,
    StockLimitExceeded,
    AlreadyApplied,
    InvalidRequest
}

public sealed record InventoryAdjustment(Guid OrderId, Guid ProductId, int Quantity, Guid ActorUserId, Guid? ReturnRequestId = null);

public interface IInventoryService
{
    Task<InventoryOperationResult> ReserveAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default);
    Task<InventoryOperationResult> ReleaseAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default);
    Task<InventoryOperationResult> RestoreReturnedAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default);
}

public interface IInventoryRepository
{
    Task<InventoryOperationResult> TryReserveAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default);
    Task<InventoryOperationResult> TryReleaseAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default);
    Task<InventoryOperationResult> TryRestoreReturnedAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default);
}
