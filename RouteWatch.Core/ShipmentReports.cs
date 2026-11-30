using System.Globalization;
using System.Text;

namespace RouteWatch.Core;

public sealed record ShipmentSummary(
    int Total,
    int Pending,
    int InTransit,
    int Delivered,
    int Exception);

public static class ShipmentReports
{
    public static IReadOnlyList<Shipment> Filter(
        IEnumerable<Shipment> branchShipments,
        string status) =>
        branchShipments
            .Where(x => status == "All" || x.Status == status)
            .ToList();

    public static ShipmentSummary Summarize(
        IEnumerable<Shipment> branchShipments)
    {
        var all = branchShipments.ToList();

        return new ShipmentSummary(
            all.Count,
            all.Count(s => s.Status == "Pending"),
            all.Count(s => s.Status == "InTransit"),
            all.Count(s => s.Status == "Delivered"),
            all.Count(s => s.Status == "Exception"));
    }

    private static string Escape(string? value)
    {
        value ??= "";

        if (value.Contains(',') ||
            value.Contains('"') ||
            value.Contains('\r') ||
            value.Contains('\n'))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        return value;
    }

    public static string Csv(IEnumerable<Shipment> displayed)
    {
        var result = new StringBuilder(
            "TrackingNumber,Origin,Destination,Status,LastUpdatedUtc\r\n");

        foreach (var shipment in displayed)
        {
            result.AppendJoin(',',
                Escape(shipment.TrackingNumber),
                Escape(shipment.Origin),
                Escape(shipment.Destination),
                Escape(shipment.Status),
                Escape(shipment.LastUpdatedUtc.UtcDateTime.ToString(
                    "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'",
                    CultureInfo.InvariantCulture)));

            result.Append("\r\n");
        }

        return result.ToString();
    }
}