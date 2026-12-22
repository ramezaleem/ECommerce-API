using ECommerce.Application.Abstractions.Inventory;
using ECommerce.Application.Inventory;

namespace ECommerce.UnitTests;

public sealed class InventoryConcurrencyTests
{
    [Fact]
    public async Task Concurrent_reservations_never_deduct_more_than_available_stock()
    {
        const int availableStock = 23;
        const int reservationCount = 100;
        var productId = Guid.NewGuid();
        var repository = new AtomicInventoryRepository(availableStock);
        var service = new InventoryService(repository);

        var results = await Task.WhenAll(Enumerable.Range(0, reservationCount).Select(index =>
            service.ReserveAsync(new InventoryAdjustment(
                Guid.NewGuid(), productId, 1, Guid.NewGuid()))));

        Assert.Equal(availableStock, results.Count(result => result == InventoryOperationResult.Success));
        Assert.Equal(reservationCount - availableStock, results.Count(result => result == InventoryOperationResult.InsufficientStock));
        Assert.Equal(0, repository.Stock);
        Assert.True(repository.Stock >= 0);
        Assert.Equal(availableStock, repository.SuccessfulDeductionCount);
    }

    [Fact]
    public async Task Reservation_larger_than_remaining_stock_fails_without_changing_stock()
    {
        var repository = new AtomicInventoryRepository(2);
        var service = new InventoryService(repository);

        var first = await service.ReserveAsync(new InventoryAdjustment(Guid.NewGuid(), Guid.NewGuid(), 2, Guid.NewGuid()));
        var second = await service.ReserveAsync(new InventoryAdjustment(Guid.NewGuid(), Guid.NewGuid(), 1, Guid.NewGuid()));

        Assert.Equal(InventoryOperationResult.Success, first);
        Assert.Equal(InventoryOperationResult.InsufficientStock, second);
        Assert.Equal(0, repository.Stock);
        Assert.Equal(1, repository.SuccessfulDeductionCount);
    }

    private sealed class AtomicInventoryRepository(int initialStock) : IInventoryRepository
    {
        private int _stock = initialStock;
        private int _successfulDeductionCount;

        public int Stock => Volatile.Read(ref _stock);
        public int SuccessfulDeductionCount => Volatile.Read(ref _successfulDeductionCount);

        public Task<InventoryOperationResult> TryReserveAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default)
        {
            while (true)
            {
                var observed = Volatile.Read(ref _stock);
                if (observed < adjustment.Quantity)
                {
                    return Task.FromResult(InventoryOperationResult.InsufficientStock);
                }

                if (Interlocked.CompareExchange(ref _stock, observed - adjustment.Quantity, observed) == observed)
                {
                    Interlocked.Increment(ref _successfulDeductionCount);
                    return Task.FromResult(InventoryOperationResult.Success);
                }
            }
        }

        public Task<InventoryOperationResult> TryReleaseAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default)
        {
            Interlocked.Add(ref _stock, adjustment.Quantity);
            return Task.FromResult(InventoryOperationResult.Success);
        }

        public Task<InventoryOperationResult> TryRestoreReturnedAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default)
        {
            Interlocked.Add(ref _stock, adjustment.Quantity);
            return Task.FromResult(InventoryOperationResult.Success);
        }
    }
}
