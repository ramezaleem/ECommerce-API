namespace ECommerce.Application.Features.Cart.Get;

using ECommerce.Application.Pricing;

public sealed record CurrentCartItemResponse(
    Guid CartItemId,
    Guid ProductId,
    string ProductName,
    string ProductSlug,
    decimal CurrentUnitPrice,
    int Quantity,
    decimal EstimatedLineTotal,
    int AvailableStock,
    bool IsAvailable);

public sealed record CurrentCartResponse(
    Guid? CartId,
    IReadOnlyList<CurrentCartItemResponse> Items,
    int TotalQuantity,
    decimal EstimatedSubtotal,
    DateTimeOffset? UpdatedAtUtc);

public sealed record CurrentCartSnapshot(
    Guid CartId,
    DateTimeOffset UpdatedAtUtc,
    IReadOnlyList<CurrentCartItemResponse> Items);

public interface ICurrentCartRepository
{
    Task<CurrentCartSnapshot?> FindForUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}

public interface IGetCurrentCartService
{
    Task<CurrentCartResponse> GetAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}

public sealed class GetCurrentCartService : IGetCurrentCartService
{
    private readonly ICurrentCartRepository _repository;
    private readonly IPricingCalculationService _pricing;

    public GetCurrentCartService(ICurrentCartRepository repository, IPricingCalculationService pricing)
    {
        _repository = repository;
        _pricing = pricing;
    }

    public async Task<CurrentCartResponse> GetAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var cart = await _repository.FindForUserAsync(userId, cancellationToken);
        if (cart is null)
        {
            return new CurrentCartResponse(null, Array.Empty<CurrentCartItemResponse>(), 0, 0m, null);
        }

        var calculation = _pricing.Calculate(cart.Items
            .Select(item => new PricingLineInput(item.CurrentUnitPrice, item.Quantity)));
        var items = cart.Items
            .Zip(calculation.Lines, (item, price) => item with { EstimatedLineTotal = price.LineTotal })
            .ToArray();
        var totalQuantity = items.Sum(item => item.Quantity);

        return new CurrentCartResponse(
            cart.CartId,
            items,
            totalQuantity,
            calculation.Subtotal,
            cart.UpdatedAtUtc);
    }
}
