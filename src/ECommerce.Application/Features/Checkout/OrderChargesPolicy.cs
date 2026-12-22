namespace ECommerce.Application.Features.Checkout;

public sealed record OrderChargesPolicy(
    decimal TaxRatePercent,
    decimal ShippingFlatAmount,
    decimal? FreeShippingThreshold,
    decimal ServiceChargeFlatAmount,
    decimal ServiceChargeRatePercent)
{
    public static OrderChargesPolicy NoCharges { get; } = new(0m, 0m, null, 0m, 0m);
}

public sealed record OrderChargesBreakdown(
    decimal TaxableSubtotal,
    decimal Tax,
    decimal Shipping,
    decimal ServiceCharge,
    decimal Total);

public interface IOrderChargesCalculationService
{
    OrderChargesBreakdown Calculate(decimal subtotal, decimal discount, OrderChargesPolicy policy);
}

public sealed class OrderChargesCalculationService : IOrderChargesCalculationService
{
    public OrderChargesBreakdown Calculate(decimal subtotal, decimal discount, OrderChargesPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ValidateMoney(subtotal, nameof(subtotal));
        ValidateMoney(discount, nameof(discount));

        if (discount > subtotal)
        {
            throw new ArgumentOutOfRangeException(nameof(discount), "Discount cannot exceed subtotal.");
        }

        ValidateRate(policy.TaxRatePercent, nameof(policy.TaxRatePercent));
        ValidateRate(policy.ServiceChargeRatePercent, nameof(policy.ServiceChargeRatePercent));
        ValidateMoney(policy.ShippingFlatAmount, nameof(policy.ShippingFlatAmount));
        ValidateMoney(policy.ServiceChargeFlatAmount, nameof(policy.ServiceChargeFlatAmount));
        if (policy.FreeShippingThreshold is { } threshold)
        {
            ValidateMoney(threshold, nameof(policy.FreeShippingThreshold));
        }

        var taxableSubtotal = subtotal - discount;
        var tax = Round(taxableSubtotal * policy.TaxRatePercent / 100m);
        var shipping = policy.FreeShippingThreshold is { } freeAt && taxableSubtotal >= freeAt
            ? 0m
            : policy.ShippingFlatAmount;
        var serviceCharge = Round(
            policy.ServiceChargeFlatAmount + taxableSubtotal * policy.ServiceChargeRatePercent / 100m);
        var total = Round(taxableSubtotal + tax + shipping + serviceCharge);

        return new OrderChargesBreakdown(taxableSubtotal, tax, shipping, serviceCharge, total);
    }

    private static void ValidateMoney(decimal value, string parameterName)
    {
        if (value < 0m || decimal.Round(value, 2) != value)
        {
            throw new ArgumentOutOfRangeException(parameterName, "Amounts must be non-negative and have no more than two decimal places.");
        }
    }

    private static void ValidateRate(decimal value, string parameterName)
    {
        if (value < 0m || value > 100m || decimal.Round(value, 4) != value)
        {
            throw new ArgumentOutOfRangeException(parameterName, "Rates must be between 0 and 100 with no more than four decimal places.");
        }
    }

    private static decimal Round(decimal amount) => decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
}
