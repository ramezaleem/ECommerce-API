using FluentValidation;
using ECommerce.Application.Features.Cart.Get;

namespace ECommerce.Application.Features.Cart.Update;

public sealed class UpdateCartItemRequest
{
    public int Quantity { get; set; }
}

public sealed class UpdateCartItemRequestValidator : AbstractValidator<UpdateCartItemRequest>
{
    public UpdateCartItemRequestValidator() => RuleFor(request => request.Quantity).InclusiveBetween(1, 99);
}

public interface IUpdateCartItemService
{
    Task<CurrentCartResponse> UpdateAsync(Guid userId, Guid cartItemId, UpdateCartItemRequest request, CancellationToken cancellationToken = default);
}

public sealed class UpdateCartItemService : IUpdateCartItemService
{
    private readonly ECommerce.Application.Features.Cart.ICartCommandRepository _commands;
    private readonly IGetCurrentCartService _cart;
    private readonly TimeProvider _clock;

    public UpdateCartItemService(ECommerce.Application.Features.Cart.ICartCommandRepository commands, IGetCurrentCartService cart, TimeProvider clock)
    {
        _commands = commands;
        _cart = cart;
        _clock = clock;
    }

    public async Task<CurrentCartResponse> UpdateAsync(Guid userId, Guid cartItemId, UpdateCartItemRequest request, CancellationToken cancellationToken = default)
    {
        var status = await _commands.UpdateItemAsync(userId, cartItemId, request.Quantity, _clock.GetUtcNow(), cancellationToken);
        status.ThrowIfFailed();
        return await _cart.GetAsync(userId, cancellationToken);
    }
}
