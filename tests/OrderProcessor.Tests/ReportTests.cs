using OrderProcessor.Models;
using OrderProcessor.Pricing;
using OrderProcessor.Reporting;
using Xunit;

namespace OrderProcessor.Tests;

public class ReportTests
{
    private static PricedOrder P(string id, string cust, int day, decimal price) =>
        PricingEngine.CreateDefault().Price(new Order(id, cust, cust, new DateOnly(2026, 12, day), null,
            new[] { new OrderItem("SKU", 1, price) }));

    [Fact]
    public void TopCustomers_AreOrderedByRevenue()
    {
        var orders = new[] { P("1", "C1", 1, 100m), P("2", "C2", 1, 200m), P("3", "C1", 2, 50m) };
        var report = ReportBuilder.Build(orders, Array.Empty<LoadIssue>());

        Assert.Equal("C2", report.TopCustomers[0].CustomerId);
        Assert.Equal(216m, report.TopCustomers[0].Revenue);
        Assert.Equal(162m, report.TopCustomers[1].Revenue);
        Assert.Equal(2, report.TopCustomers[1].OrderCount);
    }

    [Fact]
    public void SalesPerDay_GroupsAndSortsByDate()
    {
        var orders = new[] { P("1", "C1", 2, 50m), P("2", "C2", 1, 200m), P("3", "C1", 1, 100m) };
        var report = ReportBuilder.Build(orders, Array.Empty<LoadIssue>());

        Assert.Equal(2, report.SalesPerDay.Count);
        Assert.Equal(new DateOnly(2026, 12, 1), report.SalesPerDay[0].Date);
        Assert.Equal(2, report.SalesPerDay[0].OrderCount);
        Assert.Equal(324m, report.SalesPerDay[0].Revenue);
    }

    [Fact]
    public void EmptyInput_ProducesEmptyReport_WithoutErrors()
    {
        var report = ReportBuilder.Build(Array.Empty<PricedOrder>(), Array.Empty<LoadIssue>());
        Assert.Equal(0, report.OrdersProcessed);
        Assert.Equal(0m, report.AverageOrderValue);
        Assert.Empty(report.TopCustomers);
    }
}