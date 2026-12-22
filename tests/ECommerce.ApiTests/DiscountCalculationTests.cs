using ECommerce.Application.Coupons;

namespace ECommerce.ApiTests;

public sealed class DiscountCalculationTests
{
    private readonly DiscountCalculationService _service = new();

    [Theory]
    [InlineData(200, DiscountType.Percentage, 15, 30, 170)]
    [InlineData(200, DiscountType.FixedAmount, 25, 25, 175)]
    [InlineData(8, DiscountType.FixedAmount, 20, 8, 0)]
    public void Calculates_and_caps_discount(
        decimal subtotal,
        DiscountType type,
        decimal value,
        decimal expectedDiscount,
        decimal expectedTotal)
    {
        var result = _service.Calculate(subtotal, type, value);

        Assert.Equal(expectedDiscount, result.DiscountAmount);
        Assert.Equal(expectedTotal, result.TotalAfterDiscount);
    }

    [Fact]
    public void Rounds_percentage_discount_away_from_zero_to_currency_precision()
    {
        var result = _service.Calculate(10m, DiscountType.Percentage, 12.5m);

        Assert.Equal(1.25m, result.DiscountAmount);
        Assert.Equal(8.75m, result.TotalAfterDiscount);
    }

    [Theory]
    [InlineData(-1, DiscountType.FixedAmount, 1)]
    [InlineData(10, DiscountType.FixedAmount, 0)]
    [InlineData(10, DiscountType.Percentage, 100.01)]
    [InlineData(10, (DiscountType)99, 5)]
    public void Rejects_invalid_subtotal_or_discount(
        decimal subtotal,
        DiscountType type,
        decimal value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _service.Calculate(subtotal, type, value));
    }
}
