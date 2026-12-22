using ECommerce.Application.Features.Cart;
using ECommerce.Application.Features.Cart.Add;
using ECommerce.Application.Features.Cart.Get;
using ECommerce.Application.Features.Cart.Remove;
using ECommerce.Application.Features.Cart.Update;

namespace ECommerce.ApiTests;

public sealed class CartMutationTests
{
    [Fact]
    public async Task Add_item_passes_authenticated_owner_and_quantity_and_returns_updated_cart()
    {
        var userId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var commands = new FakeCommands { AddStatus = CartCommandStatus.Success };
        var cart = new FakeCartService();
        var service = new AddCartItemService(commands, cart, new FixedClock());

        var response = await service.AddAsync(userId, new AddCartItemRequest { ProductId = productId, Quantity = 2 });

        Assert.Equal(userId, commands.UserId);
        Assert.Equal(productId, commands.ProductId);
        Assert.Equal(2, commands.Quantity);
        Assert.Equal(1, cart.ReadCount);
        Assert.Empty(response.Items);
    }

    [Fact]
    public async Task Add_item_rejects_insufficient_stock_and_invalid_quantities()
    {
        var commands = new FakeCommands { AddStatus = CartCommandStatus.InsufficientStock };
        var service = new AddCartItemService(commands, new FakeCartService(), new FixedClock());
        await Assert.ThrowsAsync<CartStockConflictException>(() => service.AddAsync(Guid.NewGuid(), new AddCartItemRequest { ProductId = Guid.NewGuid(), Quantity = 2 }));

        var validator = new AddCartItemRequestValidator();
        Assert.False(validator.Validate(new AddCartItemRequest { ProductId = Guid.Empty, Quantity = 0 }).IsValid);
        Assert.False(validator.Validate(new AddCartItemRequest { ProductId = Guid.NewGuid(), Quantity = 100 }).IsValid);
    }

    [Fact]
    public async Task Update_item_uses_owner_and_rejects_stale_stock_or_foreign_item()
    {
        var ownerId = Guid.NewGuid();
        var itemId = Guid.NewGuid();
        var commands = new FakeCommands { UpdateStatus = CartCommandStatus.InsufficientStock };
        var service = new UpdateCartItemService(commands, new FakeCartService(), new FixedClock());

        await Assert.ThrowsAsync<CartStockConflictException>(() => service.UpdateAsync(ownerId, itemId, new UpdateCartItemRequest { Quantity = 3 }));
        Assert.Equal(ownerId, commands.UserId);
        Assert.Equal(itemId, commands.CartItemId);
        Assert.Equal(3, commands.Quantity);

        commands.UpdateStatus = CartCommandStatus.CartItemNotFound;
        await Assert.ThrowsAsync<CartItemNotFoundException>(() => service.UpdateAsync(Guid.NewGuid(), itemId, new UpdateCartItemRequest { Quantity = 1 }));
        Assert.False(new UpdateCartItemRequestValidator().Validate(new UpdateCartItemRequest { Quantity = 0 }).IsValid);
    }

    [Fact]
    public async Task Remove_item_enforces_ownership_and_clear_is_idempotent()
    {
        var commands = new FakeCommands { RemoveStatus = CartCommandStatus.CartItemNotFound };
        var service = new RemoveCartItemService(commands, new FakeCartService(), new FixedClock());
        await Assert.ThrowsAsync<CartItemNotFoundException>(() => service.RemoveAsync(Guid.NewGuid(), Guid.NewGuid()));

        commands.RemoveStatus = CartCommandStatus.Success;
        await service.RemoveAsync(Guid.NewGuid(), Guid.NewGuid());
        var cleared = await service.ClearAsync(Guid.NewGuid());
        Assert.Equal(1, commands.ClearCount);
        Assert.Null(cleared.CartId);
    }

    private sealed class FakeCommands : ICartCommandRepository
    {
        public CartCommandStatus AddStatus { get; set; }
        public CartCommandStatus UpdateStatus { get; set; }
        public CartCommandStatus RemoveStatus { get; set; }
        public Guid UserId { get; private set; }
        public Guid ProductId { get; private set; }
        public Guid CartItemId { get; private set; }
        public int Quantity { get; private set; }
        public int ClearCount { get; private set; }

        public Task<CartCommandStatus> AddItemAsync(Guid userId, Guid productId, int quantity, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
        { UserId = userId; ProductId = productId; Quantity = quantity; return Task.FromResult(AddStatus); }
        public Task<CartCommandStatus> UpdateItemAsync(Guid userId, Guid cartItemId, int quantity, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
        { UserId = userId; CartItemId = cartItemId; Quantity = quantity; return Task.FromResult(UpdateStatus); }
        public Task<CartCommandStatus> RemoveItemAsync(Guid userId, Guid cartItemId, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
        { UserId = userId; CartItemId = cartItemId; return Task.FromResult(RemoveStatus); }
        public Task ClearAsync(Guid userId, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
        { UserId = userId; ClearCount++; return Task.CompletedTask; }
    }

    private sealed class FakeCartService : IGetCurrentCartService
    {
        public int ReadCount { get; private set; }
        public Task<CurrentCartResponse> GetAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            ReadCount++;
            return Task.FromResult(new CurrentCartResponse(null, Array.Empty<CurrentCartItemResponse>(), 0, 0m, null));
        }
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
    }
}
