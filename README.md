# Order Processor

A .NET console application that reads orders from a JSON file, calculates totals using pluggable pricing rules, handles bad or missing data safely, and writes a LINQ-based sales report to a text file.

Repository: https://github.com/fifieryonah-art/order_processor

## Features

- Reads orders from a JSON file (an array of orders, or an object with an `orders` array)
- Calculates subtotal, discounts, 8% tax and grand total for each order
- Applies several pricing rules: bulk item discount, volume discount and promo codes
- Skips bad or missing data instead of crashing, and lists every problem in the report
- Produces LINQ reports: top customers, sales per day and top products
- Saves the report to a file
- Includes 14 automated xUnit tests

## Project structure

```
order_processor/
├── data/orders.json                 Sample input (includes deliberately bad records)
├── output/report.txt                Sample generated report
├── src/OrderProcessor/
│   ├── Program.cs                   Entry point
│   ├── Models/                      Order, item, priced order and report records
│   ├── Loading/OrderLoader.cs       Safe JSON parsing and validation
│   ├── Pricing/                     IPricingRule, the three rules, PricingEngine, Money
│   └── Reporting/                   ReportBuilder (LINQ) and ReportWriter
├── tests/OrderProcessor.Tests/      xUnit tests for pricing, loading and reporting
├── OrderProcessor.slnx
└── README.md
```

## Setup

Requires the [.NET SDK](https://dotnet.microsoft.com/download) (11.0 or newer) and Git.

```bash
git clone https://github.com/fifieryonah-art/order_processor.git
cd order_processor
dotnet build
dotnet test
dotnet run --project src/OrderProcessor
```

By default the app reads `data/orders.json` and writes `output/report.txt`. You can pass your own paths:

```bash
dotnet run --project src/OrderProcessor -- path/to/orders.json path/to/report.txt
```

The report is also printed to the console. A sample generated report is committed at `output/report.txt`.

## Input format

| Field | Required | Notes |
|---|---|---|
| `orderId` | yes | Must be unique |
| `customerId` | yes | |
| `customerName` | no | Defaults to `customerId` |
| `orderDate` | yes | Format `yyyy-MM-dd` |
| `promoCode` | no | `SAVE10` or `WELCOME15` |
| `items[]` | yes | Each item needs `sku`, `quantity` (whole number > 0) and `unitPrice` (>= 0) |

Example:

```json
{
  "orderId": "O-1001",
  "customerId": "C-01",
  "customerName": "Amina Nakato",
  "orderDate": "2026-12-01",
  "promoCode": "SAVE10",
  "items": [
    { "sku": "MOUSE", "quantity": 12, "unitPrice": 15.50 }
  ]
}
```

## Pricing rules

| Rule | Effect |
|---|---|
| Bulk item discount | 10% off each line with 10 or more units |
| Volume discount | 5% off when the subtotal is 500 or more |
| `SAVE10` | 10% off the subtotal |
| `WELCOME15` | 15 off when the subtotal is 50 or more |

Rules stack. The total discount can never exceed the subtotal. Tax (8%) is applied after discounts. Promo codes are case-insensitive, and unknown codes are ignored.

## Report contents

- **Summary**: orders processed, gross subtotal, total discounts, total tax, total revenue, average order value
- **Top customers**: ranked by revenue (the top 3)
- **Sales per day**: order count and revenue for each date, sorted by date
- **Top products**: ranked by units sold (the top 3)
- **Data issues**: every record or item that was skipped, with the reason

## Architecture and design

```
Program -> OrderLoader -> PricingEngine (IPricingRule[]) -> ReportBuilder (LINQ) -> ReportWriter
```

- **Loading**: `OrderLoader` parses with `JsonDocument` and validates field by field. Each problem becomes a `LoadIssue`, so one bad record never stops the run.
- **Pricing**: every rule implements `IPricingRule`, and `PricingEngine` sums the discounts, caps them at the subtotal and adds tax. A new rule is one new class and needs no change to the engine.
- **Reporting**: `ReportBuilder` uses LINQ (`GroupBy`, `SelectMany`, `OrderByDescending`, `Sum`) over priced orders. `ReportWriter` formats the text and saves the file.
- **Money**: all amounts use `decimal` with `MidpointRounding.AwayFromZero` to avoid floating-point errors.

## Error handling

| Problem | Behaviour |
|---|---|
| Missing file, unreadable file or invalid JSON | Reported as an issue; an empty report is still produced |
| Missing `orderId` or `customerId`, or a bad `orderDate` | Order rejected and logged |
| Bad item (quantity <= 0, non-numeric, missing `sku`, negative price) | Item skipped; the order is rejected only if no valid items remain |
| Duplicate `orderId` | First one kept, later ones ignored |
| Entry that is not a JSON object | Skipped and logged |
| Unknown promo code | Ignored |
| Report file cannot be written | Error message and exit code 1 |

## Testing

```bash
dotnet test
```

The tests cover:

- **Pricing**: tax, bulk and volume rules, promo codes (case-insensitive and unknown), and the discount cap
- **Loading**: malformed JSON, missing file, mixed good and bad records, and the wrapper-object format
- **Reporting**: top customer ordering, sales-per-day grouping and sorting, and an empty input

## Assumptions

- Single currency; prices are per unit.
- Tax is a flat 8% and is not configurable from the command line.
- Dates are plain calendar dates with no time zones.
- "Revenue" in the report means the order total including tax.
- A duplicate `orderId` means the first occurrence is the real order.

## Known limitations

- Only JSON input and plain-text output are supported.
- Discount rules stack and cannot be configured from a file.
- The whole input file is loaded into memory, which suits small and medium files.
- Product names, shipping, refunds and multiple currencies are not modelled.

## Git workflow

Work was done on feature branches and merged into `main` with merge commits:

| Branch | Purpose |
|---|---|
| `feature/models-and-loader` | Models, safe JSON loader, sample input |
| `feature/pricing-rules` | Pricing rules and engine |
| `feature/reports` | LINQ report builder, report writer, entry point |
| `feature/tests` | Automated tests |
| `docs/readme-and-sample-output` | README and generated sample report |