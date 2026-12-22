using ECommerce.Application.Features.Returns.Refund;
using ECommerce.Domain.Orders;

namespace ECommerce.ApiTests;

public sealed class RefundCalculationTests
{
    private static readonly DateTimeOffset Now = new(2030, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Allocates_discount_proportionally_and_full_return_equals_net_item_subtotal()
    {
        var firstProduct = Guid.NewGuid();
        var secondProduct = Guid.NewGuid();
        var order = CreateOrder(
            [new OrderItemInput(firstProduct, "First", 10m, 2), new OrderItemInput(secondProduct, "Second", 20m, 1)],
            subtotal: 40m,
            discount: 5m);
        var service = new RefundCalculationService();

        var result = service.Calculate(order, order.Items.Select(item => new RefundLineInput(item.Id, item.Quantity, 0)).ToArray());

        Assert.Equal(40m, result.EligibleSubtotal);
        Assert.Equal(5m, result.AllocatedDiscount);
        Assert.Equal(35m, result.RefundAmount);
        Assert.All(result.Items, item => Assert.Equal(2.50m, item.DiscountAmount));
    }

    [Fact]
    public void Partial_refunds_use_cumulative_rounding_and_cannot_exceed_remaining_quantity()
    {
        var order = CreateOrder([new OrderItemInput(Guid.NewGuid(), "Low price", 0.03m, 3)], subtotal: 0.09m, discount: 0.01m);
        var orderItem = Assert.Single(order.Items);
        var service = new RefundCalculationService();
        var first = service.Calculate(order, [new RefundLineInput(orderItem.Id, 1, 0)]);
        var second = service.Calculate(order, [new RefundLineInput(orderItem.Id, 1, 1)]);
        var third = service.Calculate(order, [new RefundLineInput(orderItem.Id, 1, 2)]);

        Assert.Equal(0.08m, first.RefundAmount + second.RefundAmount + third.RefundAmount);
        var exception = Assert.Throws<RefundCalculationException>(() =>
            service.Calculate(order, [new RefundLineInput(orderItem.Id, 2, 2)]));
        Assert.Equal(RefundCalculationFailure.ReturnQuantityUnavailable, exception.Failure);
    }

    [Fact]
    public void Rejects_return_lines_that_do_not_belong_to_order_or_are_duplicated()
    {
        var order = CreateOrder([new OrderItemInput(Guid.NewGuid(), "Item", 5m, 1)], 5m, 0m);
        var service = new RefundCalculationService();
        var itemId = Assert.Single(order.Items).Id;

        Assert.Throws<RefundCalculationException>(() => service.Calculate(order, [new RefundLineInput(Guid.NewGuid(), 1, 0)]));
        Assert.Throws<RefundCalculationException>(() => service.Calculate(order,
            [new RefundLineInput(itemId, 1, 0), new RefundLineInput(itemId, 1, 0)]));
    }

    private static Order CreateOrder(IReadOnlyList<OrderItemInput> items, decimal subtotal, decimal discount) => Order.Create(
        Guid.NewGuid(),
        new OrderShippingAddressSnapshot("Recipient", "5551000", "Street", null, "City", null, "10000", "US"),
        items,
        subtotal,
        discount,
        shipping: 5m,
        tax: 3m,
        serviceCharge: 2m,
        createdAtUtc: Now);
}
