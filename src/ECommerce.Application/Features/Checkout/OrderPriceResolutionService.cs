using ECommerce.Application.Features.Cart.Get;
using ECommerce.Application.Pricing;

namespace ECommerce.Application.Features.Checkout;

public sealed record OrderPriceLine(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

public sealed record OrderPriceSnapshot(
    Guid CartId,
    IReadOnlyList<OrderPriceLine> Items,
    decimal Subtotal,
    decimal Discount,
    decimal Shipping,
    decimal Tax,
    decimal ServiceCharge,
    decimal Total,
    DateTimeOffset ResolvedAtUtc);

public enum OrderPriceResolutionFailure
{
    InvalidUser,
    EmptyCart,
    UnavailableItems
}

public sealed class OrderPriceResolutionException : Exception
{
    public OrderPriceResolutionException(OrderPriceResolutionFailure failure)
        : base($"Order price resolution failed: {failure}.") => Failure = failure;

    public OrderPriceResolutionFailure Failure { get; }
}

public interface IOrderPriceResolutionService
{
    Task<OrderPriceSnapshot> ResolveAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed class OrderPriceResolutionService : IOrderPriceResolutionService
{
    private readonly IGetCurrentCartService _cartService;
    private readonly IPricingCalculationService _pricing;
    private readonly IOrderChargesCalculationService _charges;
    private readonly OrderChargesPolicy _chargesPolicy;
    private readonly TimeProvider _clock;

    public OrderPriceResolutionService(
        IGetCurrentCartService cartService,
        IPricingCalculationService pricing,
        IOrderChargesCalculationService charges,
        OrderChargesPolicy chargesPolicy,
        TimeProvider clock)
    {
        _cartService = cartService;
        _pricing = pricing;
        _charges = charges;
        _chargesPolicy = chargesPolicy;
        _clock = clock;
    }

    public async Task<OrderPriceSnapshot> ResolveAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            throw new OrderPriceResolutionException(OrderPriceResolutionFailure.InvalidUser);
        }

        var cart = await _cartService.GetAsync(userId, cancellationToken);
        if (cart.Items.Count == 0)
        {
            throw new OrderPriceResolutionException(OrderPriceResolutionFailure.EmptyCart);
        }

        if (cart.Items.Any(item => !item.IsAvailable || item.Quantity > item.AvailableStock))
        {
            throw new OrderPriceResolutionException(OrderPriceResolutionFailure.UnavailableItems);
        }

        var calculation = _pricing.Calculate(cart.Items
            .Select(item => new PricingLineInput(item.CurrentUnitPrice, item.Quantity)));
        var items = cart.Items
            .Zip(calculation.Lines, (item, price) => new OrderPriceLine(
                item.ProductId,
                item.ProductName,
                price.UnitPrice,
                price.Quantity,
                price.LineTotal))
            .ToArray();
        var charges = _charges.Calculate(calculation.Subtotal, 0m, _chargesPolicy);

        return new OrderPriceSnapshot(
            cart.CartId ?? throw new InvalidOperationException("A cart with items must have a cart ID."),
            items,
            calculation.Subtotal,
            0m,
            charges.Shipping,
            charges.Tax,
            charges.ServiceCharge,
            charges.Total,
            _clock.GetUtcNow());
    }
}
