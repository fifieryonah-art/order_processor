using OrderProcessor.Loading;
using OrderProcessor.Pricing;
using OrderProcessor.Reporting;

var inputPath = args.Length > 0 ? args[0] : Path.Combine("data", "orders.json");
var outputPath = args.Length > 1 ? args[1] : Path.Combine("output", "report.txt");

var load = OrderLoader.LoadFromFile(inputPath);
var engine = PricingEngine.CreateDefault();
var priced = load.Orders.Select(engine.Price).ToList();
var report = ReportBuilder.Build(priced, load.Issues);
var text = ReportWriter.Format(report);

try
{
    ReportWriter.Save(outputPath, text);
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Could not save report to '{outputPath}': {ex.Message}");
    return 1;
}

Console.WriteLine(text);
Console.WriteLine($"Report saved to {outputPath}");
return 0;
