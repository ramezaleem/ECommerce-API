using ECommerce.Application.Features.Checkout;

namespace ECommerce.ApiTests;

public sealed class OrderChargesCalculationTests
{
    private readonly OrderChargesCalculationService _service = new();

    [Fact]
    public void Calculates_tax_free_shipping_and_service_charge_from_policy()
    {
        var policy = new OrderChargesPolicy(10m, 8m, 100m, 2m, 1m);

        var result = _service.Calculate(200m, 20m, policy);

        Assert.Equal(180m, result.TaxableSubtotal);
        Assert.Equal(18m, result.Tax);
        Assert.Equal(0m, result.Shipping);
        Assert.Equal(3.80m, result.ServiceCharge);
        Assert.Equal(201.80m, result.Total);
    }

    [Fact]
    public void Charges_shipping_below_free_shipping_threshold_and_uses_zero_defaults()
    {
        var result = _service.Calculate(50m, 0m, new OrderChargesPolicy(0m, 6m, 100m, 0m, 0m));
        var noCharges = _service.Calculate(50m, 0m, OrderChargesPolicy.NoCharges);

        Assert.Equal(6m, result.Shipping);
        Assert.Equal(56m, result.Total);
        Assert.Equal(50m, noCharges.Total);
    }

    [Theory]
    [InlineData(-1, 0, 0, 0, 0, 0)]
    [InlineData(100, 101, 0, 0, 0, 0)]
    [InlineData(100, 0, 100.01, 0, 0, 0)]
    [InlineData(100, 0, 0, 0, 0, 100.01)]
    public void Rejects_invalid_subtotals_discounts_or_policy(
        decimal subtotal,
        decimal discount,
        decimal taxRate,
        decimal shipping,
        decimal freeShippingThreshold,
        decimal serviceRate)
    {
        var policy = new OrderChargesPolicy(taxRate, shipping, freeShippingThreshold, 0m, serviceRate);

        Assert.Throws<ArgumentOutOfRangeException>(() => _service.Calculate(subtotal, discount, policy));
    }
}
