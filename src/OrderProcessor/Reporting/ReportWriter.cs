using System.Globalization;
using System.Text;
using OrderProcessor.Models;

namespace OrderProcessor.Reporting;

public static class ReportWriter
{
    private static string M(decimal v) => v.ToString("N2", CultureInfo.InvariantCulture);

    public static string Format(SalesReport r)
    {
        var sb = new StringBuilder();
        sb.AppendLine("ORDER PROCESSING REPORT");
        sb.AppendLine("=======================");
        sb.AppendLine();
        sb.AppendLine("SUMMARY");
        sb.AppendLine($"  Orders processed : {r.OrdersProcessed}");
        sb.AppendLine($"  Gross subtotal   : {M(r.GrossSubtotal)}");
        sb.AppendLine($"  Total discounts  : {M(r.TotalDiscounts)}");
        sb.AppendLine($"  Total tax        : {M(r.TotalTax)}");
        sb.AppendLine($"  Total revenue    : {M(r.TotalRevenue)}");
        sb.AppendLine($"  Average order    : {M(r.AverageOrderValue)}");
        sb.AppendLine();

        sb.AppendLine("TOP CUSTOMERS (by revenue)");
        if (r.TopCustomers.Count == 0) sb.AppendLine("  (none)");
        var rank = 1;
        foreach (var c in r.TopCustomers)
            sb.AppendLine($"  {rank++}. {c.CustomerName} ({c.CustomerId}) - {c.OrderCount} order(s), {M(c.Revenue)}");
        sb.AppendLine();

        sb.AppendLine("SALES PER DAY");
        if (r.SalesPerDay.Count == 0) sb.AppendLine("  (none)");
        foreach (var d in r.SalesPerDay)
            sb.AppendLine($"  {d.Date:yyyy-MM-dd} - {d.OrderCount} order(s), {M(d.Revenue)}");
        sb.AppendLine();

        sb.AppendLine("TOP PRODUCTS (by units sold)");
        if (r.TopProducts.Count == 0) sb.AppendLine("  (none)");
        foreach (var p in r.TopProducts)
            sb.AppendLine($"  {p.Sku} - {p.UnitsSold} unit(s), gross {M(p.GrossRevenue)}");
        sb.AppendLine();

        sb.AppendLine($"DATA ISSUES ({r.Issues.Count})");
        if (r.Issues.Count == 0) sb.AppendLine("  (none)");
        foreach (var i in r.Issues)
            sb.AppendLine($"  [{i.Source}] {i.Message}");

        return sb.ToString();
    }

    public static void Save(string path, string content)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(path, content, new UTF8Encoding(false));
    }
}