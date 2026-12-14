using OrderProcessor.Models;

namespace OrderProcessor.Pricing;

public sealed class PricingEngine
{
    private readonly IReadOnlyList<IPricingRule> _rules;
    private readonly decimal _taxRate;

    public PricingEngine(IEnumerable<IPricingRule> rules, decimal taxRate)
    {
        if (taxRate < 0) throw new ArgumentOutOfRangeException(nameof(taxRate));
        _rules = rules.ToList();
        _taxRate = taxRate;
    }

    public static PricingEngine CreateDefault() =>
        new(new IPricingRule[] { new BulkItemDiscountRule(), new VolumeDiscountRule(), new PromoCodeRule() }, 0.08m);

    public PricedOrder Price(Order order)
    {
        var subtotal = Money.Round(order.Items.Sum(i => i.LineTotal));

        var adjustments = _rules
            .Select(r => new PricingAdjustment(r.Name, r.CalculateDiscount(order, subtotal)))
            .Where(a => a.Amount > 0)
            .ToList();

        // Discounts can never push the order below zero.
        var discount = Math.Min(adjustments.Sum(a => a.Amount), subtotal);
        var taxable = subtotal - discount;
        var tax = Money.Round(taxable * _taxRate);
        var total = taxable + tax;

        return new PricedOrder(order, subtotal, discount, tax, total, adjustments);
    }
}