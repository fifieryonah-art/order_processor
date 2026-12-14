using OrderProcessor.Loading;
using Xunit;

namespace OrderProcessor.Tests;

public class LoaderTests
{
    [Fact]
    public void MalformedJson_ReturnsIssue_NotException()
    {
        var result = OrderLoader.LoadFromJson("{ not json");
        Assert.Empty(result.Orders);
        Assert.Single(result.Issues);
    }

    [Fact]
    public void MissingFile_ReturnsIssue()
    {
        var result = OrderLoader.LoadFromFile("does-not-exist.json");
        Assert.Empty(result.Orders);
        Assert.Single(result.Issues);
    }

    [Fact]
    public void MixedBatch_KeepsGoodOrders_AndReportsBadOnes()
    {
        const string json = """
        [
          { "orderId": "A", "customerId": "C1", "orderDate": "2026-12-01",
            "items": [ { "sku": "X", "quantity": 1, "unitPrice": 5 } ] },
          { "orderId": "B", "orderDate": "2026-12-01",
            "items": [ { "sku": "X", "quantity": 1, "unitPrice": 5 } ] },
          { "orderId": "A", "customerId": "C2", "orderDate": "2026-12-01",
            "items": [ { "sku": "X", "quantity": 1, "unitPrice": 5 } ] },
          { "orderId": "D", "customerId": "C3", "orderDate": "2026-12-01",
            "items": [ { "sku": "X", "quantity": 0, "unitPrice": 5 },
                       { "sku": "Y", "quantity": 2, "unitPrice": 5 } ] }
        ]
        """;

        var result = OrderLoader.LoadFromJson(json);

        Assert.Equal(new[] { "A", "D" }, result.Orders.Select(o => o.OrderId).ToArray());
        Assert.Single(result.Orders[1].Items);   // bad item skipped
        Assert.Equal(3, result.Issues.Count);    // missing customer, duplicate, bad item
    }

    [Fact]
    public void WrapperObject_WithOrdersArray_IsAccepted()
    {
        const string json = """
        { "orders": [ { "orderId": "A", "customerId": "C1", "orderDate": "2026-12-01",
          "items": [ { "sku": "X", "quantity": 1, "unitPrice": 5 } ] } ] }
        """;
        Assert.Single(OrderLoader.LoadFromJson(json).Orders);
    }
}