namespace ECommerce.Application.Coupons;

public enum DiscountType
{
    FixedAmount,
    Percentage
}

public sealed record DiscountCalculationResult(
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TotalAfterDiscount);

public interface IDiscountCalculationService
{
    DiscountCalculationResult Calculate(decimal subtotal, DiscountType discountType, decimal discountValue);
}

public sealed class DiscountCalculationService : IDiscountCalculationService
{
    public DiscountCalculationResult Calculate(
        decimal subtotal,
        DiscountType discountType,
        decimal discountValue)
    {
        if (subtotal < 0m || decimal.Round(subtotal, 2) != subtotal)
        {
            throw new ArgumentOutOfRangeException(nameof(subtotal), "Subtotal must be non-negative and have no more than two decimal places.");
        }

        if (discountValue <= 0m || decimal.Round(discountValue, 2) != discountValue)
        {
            throw new ArgumentOutOfRangeException(nameof(discountValue), "Discount value must be positive and have no more than two decimal places.");
        }

        decimal requestedDiscount = discountType switch
        {
            DiscountType.FixedAmount => discountValue,
            DiscountType.Percentage when discountValue <= 100m => subtotal * (discountValue / 100m),
            DiscountType.Percentage => throw new ArgumentOutOfRangeException(nameof(discountValue), "Percentage discount cannot exceed 100."),
            _ => throw new ArgumentOutOfRangeException(nameof(discountType))
        };

        var discount = decimal.Round(
            Math.Min(subtotal, requestedDiscount),
            2,
            MidpointRounding.AwayFromZero);

        return new DiscountCalculationResult(subtotal, discount, subtotal - discount);
    }
}
