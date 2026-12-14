using OrderProcessor.Models;

namespace OrderProcessor.Reporting;

public static class ReportBuilder
{
    public static SalesReport Build(
        IReadOnlyList<PricedOrder> orders,
        IReadOnlyList<LoadIssue> issues,
        int topN = 3)
    {
        var topCustomers = orders
            .GroupBy(o => o.Order.CustomerId)
            .Select(g => new CustomerSummary(
                g.Key,
                g.First().Order.CustomerName,
                g.Count(),
                g.Sum(o => o.Total)))
            .OrderByDescending(c => c.Revenue)
            .ThenBy(c => c.CustomerId, StringComparer.Ordinal)
            .Take(topN)
            .ToList();

        var salesPerDay = orders
            .GroupBy(o => o.Order.OrderDate)
            .OrderBy(g => g.Key)
            .Select(g => new DailySales(g.Key, g.Count(), g.Sum(o => o.Total)))
            .ToList();

        var topProducts = orders
            .SelectMany(o => o.Order.Items)
            .GroupBy(i => i.Sku, StringComparer.OrdinalIgnoreCase)
            .Select(g => new ProductSummary(g.Key, g.Sum(i => i.Quantity), g.Sum(i => i.LineTotal)))
            .OrderByDescending(p => p.UnitsSold)
            .ThenBy(p => p.Sku, StringComparer.Ordinal)
            .Take(topN)
            .ToList();

        var totalRevenue = orders.Sum(o => o.Total);

        return new SalesReport(
            OrdersProcessed: orders.Count,
            GrossSubtotal: orders.Sum(o => o.Subtotal),
            TotalDiscounts: orders.Sum(o => o.Discount),
            TotalTax: orders.Sum(o => o.Tax),
            TotalRevenue: totalRevenue,
            AverageOrderValue: orders.Count == 0 ? 0m : Math.Round(totalRevenue / orders.Count, 2, MidpointRounding.AwayFromZero),
            TopCustomers: topCustomers,
            SalesPerDay: salesPerDay,
            TopProducts: topProducts,
            Issues: issues);
    }
}