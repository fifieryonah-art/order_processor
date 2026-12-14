using System.Globalization;
using System.Text.Json;
using OrderProcessor.Models;

namespace OrderProcessor.Loading;

/// <summary>
/// Reads orders leniently: bad entries are recorded as issues and skipped,
/// so one broken record never stops the whole run.
/// </summary>
public static class OrderLoader
{
    public static LoadResult LoadFromFile(string path)
    {
        if (!File.Exists(path))
            return Fail("file", $"Input file not found: {path}");

        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Fail("file", $"Could not read input file: {ex.Message}");
        }

        return LoadFromJson(json);
    }

    public static LoadResult LoadFromJson(string json)
    {
        var orders = new List<Order>();
        var issues = new List<LoadIssue>();

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            return Fail("file", $"Input is not valid JSON: {ex.Message}");
        }

        using (doc)
        {
            var root = doc.RootElement;
            JsonElement array;

            if (root.ValueKind == JsonValueKind.Array)
                array = root;
            else if (root.ValueKind == JsonValueKind.Object &&
                     root.TryGetProperty("orders", out var inner) &&
                     inner.ValueKind == JsonValueKind.Array)
                array = inner;
            else
                return Fail("file", "Expected a JSON array of orders, or an object with an 'orders' array.");

            var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var index = 0;

            foreach (var element in array.EnumerateArray())
            {
                index++;
                if (!TryParseOrder(element, $"entry #{index}", issues, out var order) || order is null)
                    continue;

                if (!seenIds.Add(order.OrderId))
                {
                    issues.Add(new LoadIssue($"order {order.OrderId}", "Duplicate orderId; later entry ignored."));
                    continue;
                }

                orders.Add(order);
            }
        }

        return new LoadResult(orders, issues);
    }

    private static bool TryParseOrder(JsonElement el, string label, List<LoadIssue> issues, out Order? order)
    {
        order = null;

        if (el.ValueKind != JsonValueKind.Object)
        {
            issues.Add(new LoadIssue(label, "Entry is not a JSON object."));
            return false;
        }

        var orderId = GetString(el, "orderId");
        if (orderId is null)
        {
            issues.Add(new LoadIssue(label, "Missing or empty 'orderId'; order rejected."));
            return false;
        }

        label = $"order {orderId}";

        var customerId = GetString(el, "customerId");
        if (customerId is null)
        {
            issues.Add(new LoadIssue(label, "Missing or empty 'customerId'; order rejected."));
            return false;
        }

        var customerName = GetString(el, "customerName") ?? customerId;

        var dateText = GetString(el, "orderDate");
        if (dateText is null ||
            !DateOnly.TryParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date))
        {
            issues.Add(new LoadIssue(label, "Missing or invalid 'orderDate' (expected yyyy-MM-dd); order rejected."));
            return false;
        }

        var promo = GetString(el, "promoCode");

        if (!el.TryGetProperty("items", out var itemsEl) || itemsEl.ValueKind != JsonValueKind.Array)
        {
            issues.Add(new LoadIssue(label, "Missing 'items' array; order rejected."));
            return false;
        }

        var items = new List<OrderItem>();
        var itemIndex = 0;
        foreach (var itemEl in itemsEl.EnumerateArray())
        {
            itemIndex++;
            if (TryParseItem(itemEl, out var item, out var problem) && item is not null)
                items.Add(item);
            else
                issues.Add(new LoadIssue(label, $"Item {itemIndex} skipped: {problem}"));
        }

        if (items.Count == 0)
        {
            issues.Add(new LoadIssue(label, "No valid items; order rejected."));
            return false;
        }

        order = new Order(orderId, customerId, customerName, date, promo, items);
        return true;
    }

    private static bool TryParseItem(JsonElement el, out OrderItem? item, out string problem)
    {
        item = null;
        problem = "";

        if (el.ValueKind != JsonValueKind.Object)
        {
            problem = "not a JSON object.";
            return false;
        }

        var sku = GetString(el, "sku");
        if (sku is null)
        {
            problem = "missing 'sku'.";
            return false;
        }

        if (!el.TryGetProperty("quantity", out var q) || q.ValueKind != JsonValueKind.Number ||
            !q.TryGetInt32(out var quantity) || quantity <= 0)
        {
            problem = $"'quantity' for {sku} must be a positive whole number.";
            return false;
        }

        if (!el.TryGetProperty("unitPrice", out var p) || p.ValueKind != JsonValueKind.Number ||
            !p.TryGetDecimal(out var price) || price < 0)
        {
            problem = $"'unitPrice' for {sku} must be a non-negative number.";
            return false;
        }

        item = new OrderItem(sku, quantity, price);
        return true;
    }

    private static string? GetString(JsonElement el, string name)
    {
        if (!el.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String)
            return null;
        var text = value.GetString()?.Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }

    private static LoadResult Fail(string source, string message) =>
        new(Array.Empty<Order>(), new[] { new LoadIssue(source, message) });
}