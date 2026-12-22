using ECommerce.Domain.Orders;

namespace ECommerce.Application.Features.Orders.Details;

public sealed record OrderShippingAddressResponse(
    string RecipientName,
    string PhoneNumber,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string? StateOrProvince,
    string PostalCode,
    string CountryCode);

public sealed record OrderItemDetailsResponse(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

public sealed record OrderDetailsResponse(
    Guid OrderId,
    OrderStatus Status,
    OrderShippingAddressResponse ShippingAddress,
    IReadOnlyList<OrderItemDetailsResponse> Items,
    decimal Subtotal,
    decimal Discount,
    decimal Shipping,
    decimal Tax,
    decimal ServiceCharge,
    decimal Total,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public interface IOrderDetailsRepository
{
    Task<Order?> FindForOwnerAsync(
        Guid orderId,
        Guid userId,
        CancellationToken cancellationToken = default);
}

public sealed class OrderDetailsNotFoundException : Exception
{
    public OrderDetailsNotFoundException() : base("Order was not found for the authenticated user.") { }
}

public interface IOrderDetailsService
{
    Task<OrderDetailsResponse> GetAsync(
        Guid orderId,
        Guid userId,
        CancellationToken cancellationToken = default);
}

public sealed class OrderDetailsService : IOrderDetailsService
{
    private readonly IOrderDetailsRepository _repository;

    public OrderDetailsService(IOrderDetailsRepository repository) => _repository = repository;

    public async Task<OrderDetailsResponse> GetAsync(
        Guid orderId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (orderId == Guid.Empty || userId == Guid.Empty)
        {
            throw new OrderDetailsNotFoundException();
        }

        var order = await _repository.FindForOwnerAsync(orderId, userId, cancellationToken)
            ?? throw new OrderDetailsNotFoundException();

        return new OrderDetailsResponse(
            order.Id,
            order.Status,
            new OrderShippingAddressResponse(
                order.ShippingRecipientName,
                order.ShippingPhoneNumber,
                order.ShippingAddressLine1,
                order.ShippingAddressLine2,
                order.ShippingCity,
                order.ShippingStateOrProvince,
                order.ShippingPostalCode,
                order.ShippingCountryCode),
            order.Items.OrderBy(item => item.Id)
                .Select(item => new OrderItemDetailsResponse(
                    item.ProductId,
                    item.ProductName,
                    item.UnitPrice,
                    item.Quantity,
                    item.LineTotal))
                .ToArray(),
            order.Subtotal,
            order.Discount,
            order.Shipping,
            order.Tax,
            order.ServiceCharge,
            order.Total,
            order.CreatedAtUtc,
            order.UpdatedAtUtc);
    }
}
