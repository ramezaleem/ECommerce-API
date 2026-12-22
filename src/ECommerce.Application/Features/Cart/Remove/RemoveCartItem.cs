using ECommerce.Application.Features.Cart.Get;

namespace ECommerce.Application.Features.Cart.Remove;

public interface IRemoveCartItemService
{
    Task RemoveAsync(Guid userId, Guid cartItemId, CancellationToken cancellationToken = default);
    Task<CurrentCartResponse> ClearAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed class RemoveCartItemService : IRemoveCartItemService
{
    private readonly ECommerce.Application.Features.Cart.ICartCommandRepository _commands;
    private readonly IGetCurrentCartService _cart;
    private readonly TimeProvider _clock;

    public RemoveCartItemService(ECommerce.Application.Features.Cart.ICartCommandRepository commands, IGetCurrentCartService cart, TimeProvider clock)
    {
        _commands = commands;
        _cart = cart;
        _clock = clock;
    }

    public async Task RemoveAsync(Guid userId, Guid cartItemId, CancellationToken cancellationToken = default)
    {
        var status = await _commands.RemoveItemAsync(userId, cartItemId, _clock.GetUtcNow(), cancellationToken);
        status.ThrowIfFailed();
    }

    public async Task<CurrentCartResponse> ClearAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await _commands.ClearAsync(userId, _clock.GetUtcNow(), cancellationToken);
        return await _cart.GetAsync(userId, cancellationToken);
    }
}
