using ECommerce.Application.Abstractions.Inventory;
using ECommerce.Application.Inventory;

namespace ECommerce.ApiTests;

public sealed class InventoryServiceTests
{
    [Fact]
    public async Task Delegates_valid_reservations_and_releases_to_atomic_repository()
    {
        var repository = new FakeRepository(InventoryOperationResult.Success);
        var service = new InventoryService(repository);
        var productId = Guid.NewGuid();
        var adjustment = new InventoryAdjustment(Guid.NewGuid(), productId, 3, Guid.NewGuid());

        var reserved = await service.ReserveAsync(adjustment);
        var released = await service.ReleaseAsync(adjustment);

        Assert.Equal(InventoryOperationResult.Success, reserved);
        Assert.Equal(InventoryOperationResult.Success, released);
        Assert.Equal(2, repository.Calls);
        Assert.Equal(adjustment, repository.LastAdjustment);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    [InlineData(false, 100)]
    public async Task Rejects_invalid_inventory_request_without_repository_mutation(bool emptyProduct, int quantity)
    {
        var repository = new FakeRepository(InventoryOperationResult.Success);
        var service = new InventoryService(repository);

        var result = await service.ReserveAsync(new InventoryAdjustment(Guid.NewGuid(), emptyProduct ? Guid.Empty : Guid.NewGuid(), quantity, Guid.NewGuid()));

        Assert.Equal(InventoryOperationResult.InvalidRequest, result);
        Assert.Equal(0, repository.Calls);
    }

    [Fact]
    public async Task Returns_insufficient_stock_result_without_retrying()
    {
        var repository = new FakeRepository(InventoryOperationResult.InsufficientStock);
        var service = new InventoryService(repository);

        var result = await service.ReserveAsync(new InventoryAdjustment(Guid.NewGuid(), Guid.NewGuid(), 2, Guid.NewGuid()));

        Assert.Equal(InventoryOperationResult.InsufficientStock, result);
        Assert.Equal(1, repository.Calls);
    }

    [Fact]
    public async Task Delegates_return_restock_only_when_request_id_is_present()
    {
        var repository = new FakeRepository(InventoryOperationResult.AlreadyApplied);
        var service = new InventoryService(repository);
        var adjustment = new InventoryAdjustment(Guid.NewGuid(), Guid.NewGuid(), 2, Guid.NewGuid(), Guid.NewGuid());

        var result = await service.RestoreReturnedAsync(adjustment);
        var invalid = await service.RestoreReturnedAsync(adjustment with { ReturnRequestId = null });

        Assert.Equal(InventoryOperationResult.AlreadyApplied, result);
        Assert.Equal(InventoryOperationResult.InvalidRequest, invalid);
        Assert.Equal(1, repository.Calls);
        Assert.Equal(adjustment, repository.LastAdjustment);
    }

    private sealed class FakeRepository(InventoryOperationResult result) : IInventoryRepository
    {
        public int Calls { get; private set; }
        public InventoryAdjustment? LastAdjustment { get; private set; }

        public Task<InventoryOperationResult> TryReserveAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default)
        {
            Calls++;
            LastAdjustment = adjustment;
            return Task.FromResult(result);
        }

        public Task<InventoryOperationResult> TryReleaseAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default)
        {
            Calls++;
            LastAdjustment = adjustment;
            return Task.FromResult(result);
        }

        public Task<InventoryOperationResult> TryRestoreReturnedAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default)
        {
            Calls++;
            LastAdjustment = adjustment;
            return Task.FromResult(result);
        }
    }
}
