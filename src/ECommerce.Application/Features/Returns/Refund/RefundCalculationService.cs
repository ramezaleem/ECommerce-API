using ECommerce.Domain.Orders;

namespace ECommerce.Application.Features.Returns.Refund;

public sealed record RefundLineInput(Guid OrderItemId, int Quantity, int PreviouslyRefundedQuantity);
public sealed record RefundLineCalculation(Guid OrderItemId, int Quantity, decimal GrossAmount, decimal DiscountAmount, decimal RefundAmount);
public sealed record RefundCalculationResult(decimal EligibleSubtotal, decimal AllocatedDiscount, decimal RefundAmount, IReadOnlyList<RefundLineCalculation> Items);

public enum RefundCalculationFailure
{
    InvalidInput,
    OrderItemNotFound,
    ReturnQuantityUnavailable
}

public sealed class RefundCalculationException : Exception
{
    public RefundCalculationException(RefundCalculationFailure failure) : base($"Refund calculation failed: {failure}.") => Failure = failure;
    public RefundCalculationFailure Failure { get; }
}

public interface IRefundCalculationService
{
    RefundCalculationResult Calculate(Order order, IReadOnlyCollection<RefundLineInput> items);
}

public sealed class RefundCalculationService : IRefundCalculationService
{
    public RefundCalculationResult Calculate(Order order, IReadOnlyCollection<RefundLineInput> items)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0 || items.Any(item => item.OrderItemId == Guid.Empty || item.Quantity <= 0 || item.PreviouslyRefundedQuantity < 0) ||
            items.Select(item => item.OrderItemId).Distinct().Count() != items.Count)
            throw new RefundCalculationException(RefundCalculationFailure.InvalidInput);

        var orderItems = order.Items.ToDictionary(item => item.Id);
        var discountByOrderItem = AllocateOrderDiscount(order);
        var results = new List<RefundLineCalculation>(items.Count);
        foreach (var input in items)
        {
            if (!orderItems.TryGetValue(input.OrderItemId, out var orderItem))
                throw new RefundCalculationException(RefundCalculationFailure.OrderItemNotFound);
            if (input.PreviouslyRefundedQuantity > orderItem.Quantity ||
                input.Quantity > orderItem.Quantity - input.PreviouslyRefundedQuantity)
                throw new RefundCalculationException(RefundCalculationFailure.ReturnQuantityUnavailable);

            var lineGrossCents = ToCents(orderItem.LineTotal);
            var lineNetCents = lineGrossCents - discountByOrderItem[orderItem.Id];
            var beforeCents = CumulativeNetCents(lineNetCents, input.PreviouslyRefundedQuantity, orderItem.Quantity);
            var afterCents = CumulativeNetCents(lineNetCents, input.PreviouslyRefundedQuantity + input.Quantity, orderItem.Quantity);
            var refundCents = afterCents - beforeCents;
            var grossAmount = decimal.Round(orderItem.UnitPrice * input.Quantity, 2, MidpointRounding.AwayFromZero);
            var refundAmount = FromCents(refundCents);
            results.Add(new RefundLineCalculation(
                orderItem.Id,
                input.Quantity,
                grossAmount,
                grossAmount - refundAmount,
                refundAmount));
        }

        return new RefundCalculationResult(
            results.Sum(item => item.GrossAmount),
            results.Sum(item => item.DiscountAmount),
            results.Sum(item => item.RefundAmount),
            results);
    }

    private static Dictionary<Guid, long> AllocateOrderDiscount(Order order)
    {
        var items = order.Items.OrderBy(item => item.Id).ToArray();
        var subtotalCents = ToCents(order.Subtotal);
        var discountCents = ToCents(order.Discount);
        var allocations = new Dictionary<Guid, long>(items.Length);
        var fractions = new List<(Guid Id, decimal Fraction)>();
        long allocatedCents = 0;

        foreach (var item in items)
        {
            var exactShare = discountCents * (decimal)ToCents(item.LineTotal) / subtotalCents;
            var wholeCents = decimal.ToInt64(decimal.Floor(exactShare));
            allocations[item.Id] = wholeCents;
            allocatedCents += wholeCents;
            fractions.Add((item.Id, exactShare - wholeCents));
        }

        var remainingCents = discountCents - allocatedCents;
        foreach (var fraction in fractions.OrderByDescending(item => item.Fraction).ThenBy(item => item.Id).Take(checked((int)remainingCents)))
            allocations[fraction.Id]++;

        return allocations;
    }

    private static long CumulativeNetCents(long lineNetCents, int cumulativeQuantity, int orderedQuantity) =>
        cumulativeQuantity == orderedQuantity
            ? lineNetCents
            : decimal.ToInt64(decimal.Floor(lineNetCents * (decimal)cumulativeQuantity / orderedQuantity));

    private static long ToCents(decimal amount) => decimal.ToInt64(amount * 100m);
    private static decimal FromCents(long cents) => cents / 100m;
}
