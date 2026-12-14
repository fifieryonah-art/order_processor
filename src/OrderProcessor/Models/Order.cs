namespace OrderProcessor.Models;

public sealed record OrderItem(string Sku, int Quantity, decimal UnitPrice)
{
    public decimal LineTotal => Math.Round(Quantity * UnitPrice, 2, MidpointRounding.AwayFromZero);
}

public sealed record Order(
    string OrderId,
    string CustomerId,
    string CustomerName,
    DateOnly OrderDate,
    string? PromoCode,
    IReadOnlyList<OrderItem> Items);

public sealed record PricingAdjustment(string Rule, decimal Amount);

public sealed record PricedOrder(
    Order Order,
    decimal Subtotal,
    decimal Discount,
    decimal Tax,
    decimal Total,
    IReadOnlyList<PricingAdjustment> Adjustments);

public sealed record LoadIssue(string Source, string Message);

public sealed record LoadResult(IReadOnlyList<Order> Orders, IReadOnlyList<LoadIssue> Issues);