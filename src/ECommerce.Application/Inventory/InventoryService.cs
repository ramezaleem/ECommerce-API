using ECommerce.Application.Abstractions.Inventory;

namespace ECommerce.Application.Inventory;

public sealed class InventoryService : IInventoryService
{
    private readonly IInventoryRepository _repository;

    public InventoryService(IInventoryRepository repository) => _repository = repository;

    public Task<InventoryOperationResult> ReserveAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default) =>
        IsValid(adjustment)
            ? _repository.TryReserveAsync(adjustment, cancellationToken)
            : Task.FromResult(InventoryOperationResult.InvalidRequest);

    public Task<InventoryOperationResult> ReleaseAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default) =>
        IsValid(adjustment)
            ? _repository.TryReleaseAsync(adjustment, cancellationToken)
            : Task.FromResult(InventoryOperationResult.InvalidRequest);

    public Task<InventoryOperationResult> RestoreReturnedAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default) =>
        IsValid(adjustment) && adjustment.ReturnRequestId is { } returnRequestId && returnRequestId != Guid.Empty
            ? _repository.TryRestoreReturnedAsync(adjustment, cancellationToken)
            : Task.FromResult(InventoryOperationResult.InvalidRequest);

    private static bool IsValid(InventoryAdjustment adjustment) =>
        adjustment is not null && adjustment.OrderId != Guid.Empty && adjustment.ProductId != Guid.Empty &&
        adjustment.ActorUserId != Guid.Empty && adjustment.Quantity is >= 1 and <= 99 &&
        (adjustment.ReturnRequestId is null || adjustment.ReturnRequestId != Guid.Empty);
}
