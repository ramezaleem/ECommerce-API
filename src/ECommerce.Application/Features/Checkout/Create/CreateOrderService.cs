using ECommerce.Application.Features.Checkout;
using ECommerce.Domain.Orders;

namespace ECommerce.Application.Features.Orders.Create;

public interface IOrderCreationRepository
{
    Task<Order> CreateAsync(
        Guid userId,
        Guid shippingAddressId,
        string? couponCode,
        DateTimeOffset createdAtUtc,
        CancellationToken cancellationToken = default);
}

public sealed class CheckoutNotReadyException : Exception
{
    public CheckoutNotReadyException(IReadOnlyList<CheckoutValidationFailure> failures)
        : base("Checkout validation failed.") => Failures = failures;

    public IReadOnlyList<CheckoutValidationFailure> Failures { get; }
}

public sealed class OrderCreationException : Exception
{
    public OrderCreationException(OrderCreationFailure failure)
        : base($"Order creation failed: {failure}.") => Failure = failure;

    public OrderCreationFailure Failure { get; }
}

public enum OrderCreationFailure
{
    InvalidUser,
    AddressNotFound,
    CartNotFound,
    EmptyCart,
    ProductUnavailable,
    InsufficientStock,
    CouponNotFound,
    CouponInvalid,
    CouponAlreadyUsed,
    ConcurrencyConflict
}

public interface ICreateOrderService
{
    Task<CheckoutResponse> CreateAsync(
        Guid userId,
        CheckoutRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class CreateOrderService : ICreateOrderService
{
    private readonly ICheckoutValidationService _checkoutValidation;
    private readonly IOrderCreationRepository _repository;
    private readonly TimeProvider _clock;

    public CreateOrderService(
        ICheckoutValidationService checkoutValidation,
        IOrderCreationRepository repository,
        TimeProvider clock)
    {
        _checkoutValidation = checkoutValidation;
        _repository = repository;
        _clock = clock;
    }

    public async Task<CheckoutResponse> CreateAsync(
        Guid userId,
        CheckoutRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await _checkoutValidation.ValidateAsync(userId, request, cancellationToken);
        if (!validation.CanProceed)
        {
            throw new CheckoutNotReadyException(validation.Failures);
        }

        var order = await _repository.CreateAsync(
            userId,
            request.ShippingAddressId,
            request.CouponCode,
            _clock.GetUtcNow(),
            cancellationToken);

        return new CheckoutResponse(
            order.Id,
            MapStatus(order.Status),
            order.Items.Select(item => new CheckoutItemResponse(
                item.ProductId,
                item.ProductName,
                item.UnitPrice,
                item.Quantity,
                item.LineTotal)).ToArray(),
            order.Subtotal,
            order.Discount,
            order.Shipping,
            order.Tax,
            order.ServiceCharge,
            order.Total,
            order.CreatedAtUtc);
    }

    private static CheckoutStatus MapStatus(OrderStatus status) => status switch
    {
        OrderStatus.PendingPayment => CheckoutStatus.PendingPayment,
        OrderStatus.Confirmed => CheckoutStatus.Confirmed,
        OrderStatus.PaymentFailed => CheckoutStatus.PaymentFailed,
        OrderStatus.Cancelled => CheckoutStatus.Cancelled,
        OrderStatus.Processing => CheckoutStatus.Processing,
        OrderStatus.Shipped => CheckoutStatus.Shipped,
        OrderStatus.Delivered => CheckoutStatus.Delivered,
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };
}
