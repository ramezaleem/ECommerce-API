using ECommerce.Application.Pricing;

namespace ECommerce.ApiTests;

public sealed class PricingCalculationTests
{
    private readonly PricingCalculationService _service = new();

    [Fact]
    public void Calculates_line_totals_and_subtotal_for_multiple_items()
    {
        var result = _service.Calculate(
        [
            new PricingLineInput(12.50m, 2),
            new PricingLineInput(8m, 3)
        ]);

        Assert.Equal(25m, result.Lines[0].LineTotal);
        Assert.Equal(24m, result.Lines[1].LineTotal);
        Assert.Equal(49m, result.Subtotal);
    }

    [Fact]
    public void Empty_cart_has_zero_subtotal()
    {
        var result = _service.Calculate(Array.Empty<PricingLineInput>());

        Assert.Empty(result.Lines);
        Assert.Equal(0m, result.Subtotal);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(1, 0)]
    [InlineData(1, -2)]
    public void Rejects_nonpositive_prices_or_quantities(decimal price, int quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _service.Calculate([new PricingLineInput(price, quantity)]));
    }

    [Fact]
    public void Rejects_price_with_more_than_two_decimal_places()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _service.Calculate([new PricingLineInput(1.234m, 1)]));
    }

    [Fact]
    public void Rejects_null_lines()
    {
        Assert.Throws<ArgumentNullException>(() => _service.Calculate(null!));
    }
}
