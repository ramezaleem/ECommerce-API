namespace ECommerce.Application.Pricing;

public sealed record PricingLineInput(decimal UnitPrice, int Quantity);

public sealed record PricingLineResult(decimal UnitPrice, int Quantity, decimal LineTotal);

public sealed record PricingCalculationResult(
    IReadOnlyList<PricingLineResult> Lines,
    decimal Subtotal);

public interface IPricingCalculationService
{
    PricingCalculationResult Calculate(IEnumerable<PricingLineInput> lines);
}

public sealed class PricingCalculationService : IPricingCalculationService
{
    public PricingCalculationResult Calculate(IEnumerable<PricingLineInput> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var results = new List<PricingLineResult>();
        decimal subtotal = 0m;

        foreach (var line in lines)
        {
            if (line.UnitPrice < 0.01m || line.UnitPrice > 999_999_999m ||
                decimal.Round(line.UnitPrice, 2) != line.UnitPrice)
            {
                throw new ArgumentOutOfRangeException(nameof(lines), "Unit price must be between 0.01 and 999,999,999 with no more than two decimal places.");
            }

            if (line.Quantity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(lines), "Quantity must be greater than zero.");
            }

            var lineTotal = decimal.Round(
                line.UnitPrice * line.Quantity,
                2,
                MidpointRounding.AwayFromZero);

            subtotal = decimal.Round(subtotal + lineTotal, 2, MidpointRounding.AwayFromZero);
            results.Add(new PricingLineResult(line.UnitPrice, line.Quantity, lineTotal));
        }

        return new PricingCalculationResult(results, subtotal);
    }
}
