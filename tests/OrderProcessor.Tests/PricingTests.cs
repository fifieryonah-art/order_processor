using OrderProcessor.Models;
using OrderProcessor.Pricing;
using Xunit;

namespace OrderProcessor.Tests;

public class PricingTests
{
    private static Order MakeOrder(int qty, decimal price, string? promo = null) =>
        new("O-1", "C-1", "Test", new DateOnly(2026, 12, 1), promo,
            new[] { new OrderItem("SKU", qty, price) });

    [Fact]
    public void NoDiscount_AppliesTaxOnly()
    {
        var result = PricingEngine.CreateDefault().Price(MakeOrder(2, 10m));
        Assert.Equal(20m, result.Subtotal);
        Assert.Equal(0m, result.Discount);
        Assert.Equal(1.60m, result.Tax);
        Assert.Equal(21.60m, result.Total);
    }

    [Fact]
    public void BulkRule_GivesTenPercentOnLargeLines()
    {
        var result = PricingEngine.CreateDefault().Price(MakeOrder(10, 10m));
        Assert.Equal(10m, result.Discount);
        Assert.Equal(97.20m, result.Total);
    }

    [Fact]
    public void VolumeRule_GivesFivePercentAt500()
    {
        var result = PricingEngine.CreateDefault().Price(MakeOrder(5, 100m));
        Assert.Equal(25m, result.Discount);
        Assert.Equal(513m, result.Total);
    }

    [Theory]
    [InlineData("SAVE10", 10)]
    [InlineData("save10", 10)]
    [InlineData("UNKNOWN", 0)]
    public void PromoCodes_AreCaseInsensitive_AndUnknownIgnored(string code, decimal expectedDiscount)
    {
        var result = PricingEngine.CreateDefault().Price(MakeOrder(1, 100m, code));
        Assert.Equal(expectedDiscount, result.Discount);
    }

    [Fact]
    public void Discount_NeverExceedsSubtotal()
    {
        var engine = new PricingEngine(new IPricingRule[] { new HugeRule() }, 0.08m);
        var result = engine.Price(MakeOrder(1, 20m));
        Assert.Equal(20m, result.Discount);
        Assert.Equal(0m, result.Total);
    }

    private sealed class HugeRule : IPricingRule
    {
        public string Name => "Huge";
        public decimal CalculateDiscount(Order order, decimal subtotal) => 1000m;
    }
}