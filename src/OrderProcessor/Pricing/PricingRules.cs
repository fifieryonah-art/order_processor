using OrderProcessor.Models;

namespace OrderProcessor.Pricing;

public interface IPricingRule
{
    string Name { get; }

    /// <summary>Returns the discount (>= 0) this rule gives for the order.</summary>
    decimal CalculateDiscount(Order order, decimal subtotal);
}

/// <summary>10% off any line with 10 or more units.</summary>
public sealed class BulkItemDiscountRule : IPricingRule
{
    public string Name => "Bulk item discount (10% on lines with 10+ units)";

    public decimal CalculateDiscount(Order order, decimal subtotal) =>
        Money.Round(order.Items.Where(i => i.Quantity >= 10).Sum(i => i.LineTotal) * 0.10m);
}

/// <summary>5% off orders with a subtotal of 500 or more.</summary>
public sealed class VolumeDiscountRule : IPricingRule
{
    public string Name => "Volume discount (5% on subtotal >= 500)";

    public decimal CalculateDiscount(Order order, decimal subtotal) =>
        subtotal >= 500m ? Money.Round(subtotal * 0.05m) : 0m;
}

/// <summary>SAVE10 = 10% off; WELCOME15 = flat 15 off orders of 50 or more. Unknown codes are ignored.</summary>
public sealed class PromoCodeRule : IPricingRule
{
    public string Name => "Promo code";

    public decimal CalculateDiscount(Order order, decimal subtotal) =>
        order.PromoCode?.Trim().ToUpperInvariant() switch
        {
            "SAVE10" => Money.Round(subtotal * 0.10m),
            "WELCOME15" => subtotal >= 50m ? 15m : 0m,
            _ => 0m
        };
}