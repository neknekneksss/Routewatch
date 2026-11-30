using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RouteWatch.Core;
using Xunit;

namespace RouteWatch.Tests;

public sealed class ShipmentTests
{
    private const string BaseAddress = "http://localhost:5000";
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private static string Response(
        string branch,
        params object[] shipments)
    {
        return JsonSerializer.Serialize(new
        {
            branchCode = branch,
            shipments
        }, JsonOptions);
    }

    private static object MakeShipment(
        string tracking,
        string branch = "BR-001",
        string origin = "Cagayan de Oro",
        string destination = "Valencia",
        string status = "Pending",
        string updated = "2026-11-10T08:30:00Z")
    {
        return new
        {
            trackingNumber = tracking,
            branchCode = branch,
            origin,
            destination,
            status,
            lastUpdatedUtc = updated
        };
    }

    [Fact]
    public async Task TC01_ValidResponseIsSavedAndBranchIsFiltered()
    {
        using var env = new TestEnvironment();
        await env.InitializeAsync();

        env.SetResponse(Response(
            "BR-001",
            MakeShipment("TRACK-01"),
            MakeShipment("TRACK-02", origin: "Depot, North",
                destination: "Dock A", status: "InTransit")));

        var count = await env.Service.RefreshAsync(BaseAddress, "BR-001");

        Assert.Equal(2, count);

        var saved = await env.Service.GetBranchAsync("BR-001");

        Assert.Equal(2, saved.Count);
        Assert.All(saved, x => Assert.Equal("BR-001", x.BranchCode));
        Assert.Equal("TRACK-01", saved[0].TrackingNumber);
        Assert.Equal("Cagayan de Oro", saved[0].Origin);
        Assert.Equal("Valencia", saved[0].Destination);
        Assert.Equal("InTransit", saved[1].Status);

        Assert.Contains("branchCode=BR-001",
            env.Handler.LastRequest!.Query);

        env.SetResponse(Response(
            "BR-002",
            MakeShipment("TRACK-99", branch: "BR-002")));

        await Assert.ThrowsAsync<InvalidDataException>(
            () => env.Service.RefreshAsync(BaseAddress, "BR-001"));

        saved = await env.Service.GetBranchAsync("BR-001");
        Assert.Equal(2, saved.Count);
    }

    [Fact]
    public async Task TC02_HttpFailurePreservesSavedData()
    {
        using var env = new TestEnvironment();
        await env.InitializeAsync();

        env.SetResponse(Response(
            "BR-001",
            MakeShipment("TRACK-01")));

        await env.Service.RefreshAsync(BaseAddress, "BR-001");

        env.Handler.StatusCode = HttpStatusCode.ServiceUnavailable;

        await Assert.ThrowsAsync<HttpRequestException>(
            () => env.Service.RefreshAsync(BaseAddress, "BR-001"));

        var saved = await env.Service.GetBranchAsync("BR-001");

        Assert.Single(saved);
        Assert.Equal("TRACK-01", saved[0].TrackingNumber);
    }

    [Fact]
    public async Task TC03_InvalidJsonPreservesSavedData()
    {
        using var env = new TestEnvironment();
        await env.InitializeAsync();

        env.SetResponse(Response(
            "BR-001",
            MakeShipment("TRACK-01")));

        await env.Service.RefreshAsync(BaseAddress, "BR-001");

        env.SetResponse("{\"branchCode\":");

        await Assert.ThrowsAsync<InvalidDataException>(
            () => env.Service.RefreshAsync(BaseAddress, "BR-001"));

        var saved = await env.Service.GetBranchAsync("BR-001");

        Assert.Single(saved);
        Assert.Equal("TRACK-01", saved[0].TrackingNumber);
    }

    [Fact]
    public async Task TC04_RefreshUpdatesExistingRecordsWithoutDuplicates()
    {
        using var env = new TestEnvironment();
        await env.InitializeAsync();

        env.SetResponse(Response(
            "BR-001",
            MakeShipment("TRACK-01"),
            MakeShipment("TRACK-02", status: "InTransit")));

        await env.Service.RefreshAsync(BaseAddress, "BR-001");

        env.SetResponse(Response(
            "BR-001",
            MakeShipment(
                "TRACK-01",
                status: "Delivered",
                updated: "2026-11-12T10:00:00Z"),
            MakeShipment(
                "TRACK-03",
                origin: "Iligan",
                destination: "Butuan",
                status: "Exception",
                updated: "2026-11-12T11:00:00Z")));

        var count = await env.Service.RefreshAsync(BaseAddress, "BR-001");

        Assert.Equal(2, count);

        var saved = await env.Service.GetBranchAsync("BR-001");

        Assert.Equal(3, saved.Count);

        var updated = saved.Single(x => x.TrackingNumber == "TRACK-01");
        Assert.Equal("Delivered", updated.Status);
        Assert.Equal(
            DateTimeOffset.Parse("2026-11-12T10:00:00Z"),
            updated.LastUpdatedUtc);

        Assert.Contains(saved, x => x.TrackingNumber == "TRACK-02");
        Assert.Contains(saved, x => x.TrackingNumber == "TRACK-03");

        env.SetResponse(Response("BR-001"));

        await env.Service.RefreshAsync(BaseAddress, "BR-001");

        saved = await env.Service.GetBranchAsync("BR-001");

        Assert.Equal(3, saved.Count);
    }

    [Fact]
    public async Task TC05_BranchesRemainIsolated()
    {
        using var env = new TestEnvironment();
        await env.InitializeAsync();

        env.SetResponse(Response(
            "BR-001",
            MakeShipment("TRACK-01", branch: "BR-001")));

        await env.Service.RefreshAsync(BaseAddress, "BR-001");

        env.SetResponse(Response(
            "BR-002",
            MakeShipment(
                "TRACK-01",
                branch: "BR-002",
                origin: "Davao",
                destination: "Tagum",
                status: "Delivered")));

        await env.Service.RefreshAsync(BaseAddress, "BR-002");

        var branch1 = await env.Service.GetBranchAsync("BR-001");
        var branch2 = await env.Service.GetBranchAsync("BR-002");

        Assert.Single(branch1);
        Assert.Single(branch2);

        Assert.Equal("BR-001", branch1[0].BranchCode);
        Assert.Equal("BR-002", branch2[0].BranchCode);

        Assert.Equal("Pending", branch1[0].Status);
        Assert.Equal("Delivered", branch2[0].Status);
    }

    [Fact]
    public void TC06_FilterAndSummaryReturnCorrectResults()
    {
        var shipments = new List<Shipment>
        {
            new()
            {
                TrackingNumber = "TRACK-01",
                BranchCode = "BR-001",
                Status = "Pending"
            },
            new()
            {
                TrackingNumber = "TRACK-02",
                BranchCode = "BR-001",
                Status = "InTransit"
            },
            new()
            {
                TrackingNumber = "TRACK-03",
                BranchCode = "BR-001",
                Status = "Delivered"
            },
            new()
            {
                TrackingNumber = "TRACK-04",
                BranchCode = "BR-001",
                Status = "Exception"
            }
        };

        var filtered = ShipmentReports.Filter(shipments, "InTransit");

        Assert.Single(filtered);
        Assert.Equal("TRACK-02", filtered[0].TrackingNumber);

        var all = ShipmentReports.Filter(shipments, "All");
        Assert.Equal(4, all.Count);

        var summary = ShipmentReports.Summarize(shipments);

        Assert.Equal(4, summary.Total);
        Assert.Equal(1, summary.Pending);
        Assert.Equal(1, summary.InTransit);
        Assert.Equal(1, summary.Delivered);
        Assert.Equal(1, summary.Exception);
    }

    [Fact]
    public void TC07_CsvEscapesSpecialCharacters()
    {
        var shipment = new Shipment
        {
            TrackingNumber = "TRACK-01",
            BranchCode = "BR-001",
            Origin = "Depot, North",
            Destination = "Dock \"A\"\nSecond Floor",
            Status = "InTransit",
            LastUpdatedUtc =
                DateTimeOffset.Parse("2026-11-10T09:15:00Z")
        };

        var csv = ShipmentReports.Csv(new[] { shipment });

        Assert.Contains(
            "\"Depot, North\"",
            csv);

        Assert.Contains(
            "\"Dock \"\"A\"\"\nSecond Floor\"",
            csv);

        Assert.Contains(
            "2026-11-10T09:15:00Z",
            csv);

        Assert.StartsWith(
            "TrackingNumber,Origin,Destination,Status,LastUpdatedUtc\r\n",
            csv);
    }

    [Fact]
    public async Task TC08_SavedDataPersistsAcrossServiceInstances()
    {
        using var env = new TestEnvironment();
        await env.InitializeAsync();

        env.SetResponse(Response(
            "BR-001",
            MakeShipment("TRACK-01"),
            MakeShipment("TRACK-02", status: "Delivered")));

        await env.Service.RefreshAsync(BaseAddress, "BR-001");

        var secondService = new ShipmentService(
            new HttpClient(),
            env.DatabaseOptions);

        var saved = await secondService.GetBranchAsync("BR-001");

        Assert.Equal(2, saved.Count);
        Assert.Contains(saved, x => x.TrackingNumber == "TRACK-01");
        Assert.Contains(saved, x => x.TrackingNumber == "TRACK-02");
    }

    private sealed class TestEnvironment : IDisposable
    {
        private readonly string _directory;

        public DbContextOptions<ShipmentDb> DatabaseOptions { get; }
        public FakeHttpHandler Handler { get; }
        public ShipmentService Service { get; }

        private readonly HttpClient _client;

        public TestEnvironment()
        {
            _directory = Path.Combine(
                Path.GetTempPath(),
                "RouteWatchTests",
                Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(_directory);

            var databasePath = Path.Combine(_directory, "test.db");

            DatabaseOptions =
                new DbContextOptionsBuilder<ShipmentDb>()
                    .UseSqlite(
                        $"Data Source={databasePath};Pooling=False")
                    .Options;

            Handler = new FakeHttpHandler();
            _client = new HttpClient(Handler);

            Service = new ShipmentService(_client, DatabaseOptions);
        }

        public async Task InitializeAsync()
        {
            await Service.InitializeAsync();
        }

        public void SetResponse(
            string body,
            HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            Handler.Body = body;
            Handler.StatusCode = statusCode;
        }

        public void Dispose()
        {
            _client.Dispose();

            try
            {
                if (Directory.Exists(_directory))
                    Directory.Delete(_directory, recursive: true);
            }
            catch
            {
                // Temporary test files can be cleaned up by the OS.
            }
        }
    }

    private sealed class FakeHttpHandler : HttpMessageHandler
    {
        public string Body { get; set; } = "";
        public HttpStatusCode StatusCode { get; set; } =
            HttpStatusCode.OK;

        public Uri? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LastRequest = request.RequestUri;

            var response = new HttpResponseMessage(StatusCode)
            {
                Content = new StringContent(
                    Body,
                    Encoding.UTF8,
                    "application/json")
            };

            return Task.FromResult(response);
        }
    }
}