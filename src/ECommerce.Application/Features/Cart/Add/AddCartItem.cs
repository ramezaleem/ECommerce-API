using FluentValidation;
using ECommerce.Application.Features.Cart.Get;

namespace ECommerce.Application.Features.Cart.Add;

public sealed class AddCartItemRequest
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
}

public sealed class AddCartItemRequestValidator : AbstractValidator<AddCartItemRequest>
{
    public AddCartItemRequestValidator()
    {
        RuleFor(request => request.ProductId).NotEmpty();
        RuleFor(request => request.Quantity).InclusiveBetween(1, 99);
    }
}

public interface IAddCartItemService
{
    Task<CurrentCartResponse> AddAsync(Guid userId, AddCartItemRequest request, CancellationToken cancellationToken = default);
}

public sealed class AddCartItemService : IAddCartItemService
{
    private readonly ECommerce.Application.Features.Cart.ICartCommandRepository _commands;
    private readonly IGetCurrentCartService _cart;
    private readonly TimeProvider _clock;

    public AddCartItemService(ECommerce.Application.Features.Cart.ICartCommandRepository commands, IGetCurrentCartService cart, TimeProvider clock)
    {
        _commands = commands;
        _cart = cart;
        _clock = clock;
    }

    public async Task<CurrentCartResponse> AddAsync(Guid userId, AddCartItemRequest request, CancellationToken cancellationToken = default)
    {
        var status = await _commands.AddItemAsync(userId, request.ProductId, request.Quantity, _clock.GetUtcNow(), cancellationToken);
        status.ThrowIfFailed();
        return await _cart.GetAsync(userId, cancellationToken);
    }
}
