namespace OrderProcessor.Models;

public sealed record CustomerSummary(string CustomerId, string CustomerName, int OrderCount, decimal Revenue);

public sealed record DailySales(DateOnly Date, int OrderCount, decimal Revenue);

public sealed record ProductSummary(string Sku, int UnitsSold, decimal GrossRevenue);

public sealed record SalesReport(
    int OrdersProcessed,
    decimal GrossSubtotal,
    decimal TotalDiscounts,
    decimal TotalTax,
    decimal TotalRevenue,
    decimal AverageOrderValue,
    IReadOnlyList<CustomerSummary> TopCustomers,
    IReadOnlyList<DailySales> SalesPerDay,
    IReadOnlyList<ProductSummary> TopProducts,
    IReadOnlyList<LoadIssue> Issues);