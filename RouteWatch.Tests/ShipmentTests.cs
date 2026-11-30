using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using RouteWatch.Core;
using Xunit;

namespace RouteWatch.Tests;

public sealed class ShipmentTests
{
    private static void AssertShipmentEqual(Shipment expected, Shipment actual)
    {
        Assert.Equal(expected.TrackingNumber, actual.TrackingNumber);
        Assert.Equal(expected.BranchCode, actual.BranchCode);
        Assert.Equal(expected.Origin, actual.Origin);
        Assert.Equal(expected.Destination, actual.Destination);
        Assert.Equal(expected.Status, actual.Status);
        Assert.Equal(expected.LastUpdatedUtc, actual.LastUpdatedUtc);
    }

    private static List<List<string>> ParseCsv(string csv)
    {
        var rows = new List<List<string>>();
        var currentRow = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < csv.Length; i++)
        {
            var c = csv[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < csv.Length && csv[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(c);
                }
            }
            else
            {
                if (c == '"')
                {
                    inQuotes = true;
                }
                else if (c == ',')
                {
                    currentRow.Add(field.ToString());
                    field.Clear();
                }
                else if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && i + 1 < csv.Length && csv[i + 1] == '\n') i++;
                    currentRow.Add(field.ToString());
                    field.Clear();
                    rows.Add(currentRow);
                    currentRow = [];
                }
                else
                {
                    field.Append(c);
                }
            }
        }

        if (field.Length > 0 || currentRow.Count > 0)
        {
            currentRow.Add(field.ToString());
            rows.Add(currentRow);
        }

        return rows;
    }

    [Fact]
    public async Task TC01()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();

        env.Handler.Status = HttpStatusCode.OK;
        env.Handler.Body = TestEnvironment.Fixture("branch-001.json");

        var count = await env.Service.RefreshAsync("http://hublink.test", "BR-001");

        Assert.Equal(2, count);
        Assert.NotNull(env.Handler.LastRequest);
        Assert.Contains("branchCode=BR-001", env.Handler.LastRequest!.Query);

        var saved = await env.Service.GetBranchAsync("BR-001");
        Assert.Equal(2, saved.Count);

        var t1 = saved.Single(s => s.TrackingNumber == "TRACK-01");
        Assert.Equal("BR-001", t1.BranchCode);
        Assert.Equal("Cagayan de Oro", t1.Origin);
        Assert.Equal("Valencia", t1.Destination);
        Assert.Equal("Pending", t1.Status);
        Assert.Equal(DateTimeOffset.Parse("2026-11-10T08:30:00Z"), t1.LastUpdatedUtc);

        var t2 = saved.Single(s => s.TrackingNumber == "TRACK-02");
        Assert.Equal("BR-001", t2.BranchCode);
        Assert.Equal("Depot, North", t2.Origin);
        Assert.Equal("Dock \"A\"", t2.Destination);
        Assert.Equal("InTransit", t2.Status);
        Assert.Equal(DateTimeOffset.Parse("2026-11-10T09:15:00Z"), t2.LastUpdatedUtc);

        env.Handler.Body = TestEnvironment.Fixture("branch-002.json");
        await Assert.ThrowsAsync<InvalidDataException>(() => env.Service.RefreshAsync("http://hublink.test", "BR-001"));

        var afterMismatch = await env.Service.GetBranchAsync("BR-001");
        Assert.Equal(2, afterMismatch.Count);
        AssertShipmentEqual(t1, afterMismatch.Single(s => s.TrackingNumber == "TRACK-01"));
        AssertShipmentEqual(t2, afterMismatch.Single(s => s.TrackingNumber == "TRACK-02"));
    }

    [Fact]
    public async Task TC02()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();

        env.Handler.Status = HttpStatusCode.OK;
        env.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        await env.Service.RefreshAsync("http://hublink.test", "BR-001");
        var before = await env.Service.GetBranchAsync("BR-001");

        env.Handler.Status = HttpStatusCode.ServiceUnavailable;
        env.Handler.Body = TestEnvironment.Fixture("empty-001.json");

        await Assert.ThrowsAnyAsync<HttpRequestException>(() => env.Service.RefreshAsync("http://hublink.test", "BR-001"));

        var after = await env.Service.GetBranchAsync("BR-001");
        Assert.Equal(before.Count, after.Count);
        for (var i = 0; i < before.Count; i++)
        {
            AssertShipmentEqual(before[i], after[i]);
        }
    }

    [Fact]
    public async Task TC03()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();

        env.Handler.Status = HttpStatusCode.OK;
        env.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        await env.Service.RefreshAsync("http://hublink.test", "BR-001");
        var before = await env.Service.GetBranchAsync("BR-001");

        env.Handler.Status = HttpStatusCode.OK;
        env.Handler.Body = TestEnvironment.Fixture("invalid.json");

        var ex = await Assert.ThrowsAnyAsync<Exception>(() => env.Service.RefreshAsync("http://hublink.test", "BR-001"));
        Assert.True(ex is InvalidDataException or System.Text.Json.JsonException);

        var after = await env.Service.GetBranchAsync("BR-001");
        Assert.Equal(before.Count, after.Count);
        for (var i = 0; i < before.Count; i++)
        {
            AssertShipmentEqual(before[i], after[i]);
        }
    }

    [Fact]
    public async Task TC04()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();

        env.Handler.Status = HttpStatusCode.OK;
        env.Handler.Body = TestEnvironment.Fixture("branch-001.json");

        await env.Service.RefreshAsync("http://hublink.test", "BR-001");
        await env.Service.RefreshAsync("http://hublink.test", "BR-001");

        var afterRepeat = await env.Service.GetBranchAsync("BR-001");
        Assert.Equal(2, afterRepeat.Count);
        Assert.Equal(["TRACK-01", "TRACK-02"], afterRepeat.Select(s => s.TrackingNumber).ToArray());

        env.Handler.Body = TestEnvironment.Fixture("branch-001-update.json");
        await env.Service.RefreshAsync("http://hublink.test", "BR-001");

        var afterUpdate = await env.Service.GetBranchAsync("BR-001");
        Assert.Equal(3, afterUpdate.Count);
        Assert.Equal(["TRACK-01", "TRACK-02", "TRACK-03"], afterUpdate.Select(s => s.TrackingNumber).ToArray());

        var t1 = afterUpdate.Single(s => s.TrackingNumber == "TRACK-01");
        Assert.Equal("Delivered", t1.Status);
        Assert.Equal(DateTimeOffset.Parse("2026-11-12T10:00:00Z"), t1.LastUpdatedUtc);

        var t2 = afterUpdate.Single(s => s.TrackingNumber == "TRACK-02");
        Assert.Equal("InTransit", t2.Status);

        var t3 = afterUpdate.Single(s => s.TrackingNumber == "TRACK-03");
        Assert.Equal("Iligan", t3.Origin);
        Assert.Equal("Butuan", t3.Destination);
        Assert.Equal("Exception", t3.Status);

        env.Handler.Body = TestEnvironment.Fixture("empty-001.json");
        var emptyCount = await env.Service.RefreshAsync("http://hublink.test", "BR-001");
        Assert.Equal(0, emptyCount);

        var afterEmpty = await env.Service.GetBranchAsync("BR-001");
        Assert.Equal(3, afterEmpty.Count);
    }

    [Fact]
    public async Task TC05()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();

        env.Handler.Status = HttpStatusCode.OK;
        env.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        await env.Service.RefreshAsync("http://hublink.test", "BR-001");

        env.Handler.Body = TestEnvironment.Fixture("branch-002.json");
        await env.Service.RefreshAsync("http://hublink.test", "BR-002");

        var br1 = await env.Service.GetBranchAsync("BR-001");
        Assert.Equal(2, br1.Count);
        Assert.All(br1, s => Assert.Equal("BR-001", s.BranchCode));
        Assert.Equal("Cagayan de Oro", br1.Single(s => s.TrackingNumber == "TRACK-01").Origin);

        var br2 = await env.Service.GetBranchAsync("BR-002");
        Assert.Single(br2);
        Assert.All(br2, s => Assert.Equal("BR-002", s.BranchCode));
        Assert.Equal("Davao", br2.Single(s => s.TrackingNumber == "TRACK-01").Origin);

        var br2Summary = ShipmentReports.Summarize(br2);
        Assert.Equal(1, br2Summary.Total);
        Assert.Equal(1, br2Summary.Delivered);
        Assert.Equal(0, br2Summary.Pending);

        var br2Filtered = ShipmentReports.Filter(br2, "Pending");
        Assert.Empty(br2Filtered);
    }

    [Fact]
    public async Task TC06()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();

        env.Handler.Status = HttpStatusCode.OK;
        env.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        await env.Service.RefreshAsync("http://hublink.test", "BR-001");

        var branch = await env.Service.GetBranchAsync("BR-001");
        var inTransit = ShipmentReports.Filter(branch, "InTransit");
        Assert.Single(inTransit);
        Assert.Equal("TRACK-02", inTransit[0].TrackingNumber);

        var summary = ShipmentReports.Summarize(branch);
        Assert.Equal(2, summary.Total);
        Assert.Equal(1, summary.Pending);
        Assert.Equal(1, summary.InTransit);
        Assert.Equal(0, summary.Delivered);
        Assert.Equal(0, summary.Exception);

        var all = ShipmentReports.Filter(branch, "All");
        Assert.Equal(2, all.Count);
        Assert.Equal(["TRACK-01", "TRACK-02"], all.Select(s => s.TrackingNumber).ToArray());
    }

    [Fact]
    public void TC07()
    {
        var timestamp1 = DateTimeOffset.Parse("2026-11-10T09:15:00Z");
        var timestamp2 = DateTimeOffset.Parse("2026-11-12T10:00:00Z");
        var displayed = new List<Shipment>
        {
            new()
            {
                TrackingNumber = "TRACK-02",
                BranchCode = "BR-001",
                Origin = "Depot, North",
                Destination = "Dock \"A\"",
                Status = "InTransit",
                LastUpdatedUtc = timestamp1
            },
            new()
            {
                TrackingNumber = "TRACK-99",
                BranchCode = "BR-001",
                Origin = "Line 1\nLine 2",
                Destination = "Pier 4",
                Status = "Pending",
                LastUpdatedUtc = timestamp2
            }
        };

        var csv = ShipmentReports.Csv(displayed);
        var rows = ParseCsv(csv);

        Assert.Equal(3, rows.Count);
        Assert.Equal(["TrackingNumber", "Origin", "Destination", "Status", "LastUpdatedUtc"], rows[0]);

        Assert.Equal("TRACK-02", rows[1][0]);
        Assert.Equal("Depot, North", rows[1][1]);
        Assert.Equal("Dock \"A\"", rows[1][2]);
        Assert.Equal("InTransit", rows[1][3]);
        Assert.Equal("2026-11-10T09:15:00Z", rows[1][4]);

        Assert.Equal("TRACK-99", rows[2][0]);
        Assert.Equal("Line 1\nLine 2", rows[2][1]);
        Assert.Equal("Pier 4", rows[2][2]);
        Assert.Equal("Pending", rows[2][3]);
        Assert.Equal("2026-11-12T10:00:00Z", rows[2][4]);
    }

    [Fact]
    public async Task TC08()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "routewatch-tc08-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        var dbPath = Path.Combine(tempDir, "shipments.db");
        try
        {
            var options1 = new DbContextOptionsBuilder<ShipmentDb>()
                .UseSqlite($"Data Source={dbPath};Pooling=False")
                .Options;
            using (var handler = new FakeHttpHandler { Status = HttpStatusCode.OK, Body = TestEnvironment.Fixture("branch-001.json") })
            using (var client = new HttpClient(handler))
            {
                var service1 = new ShipmentService(client, options1);
                await service1.InitializeAsync();
                await service1.RefreshAsync("http://hublink.test", "BR-001");
            }

            var options2 = new DbContextOptionsBuilder<ShipmentDb>()
                .UseSqlite($"Data Source={dbPath};Pooling=False")
                .Options;
            using var handler2 = new FakeHttpHandler();
            using var client2 = new HttpClient(handler2);
            var service2 = new ShipmentService(client2, options2);

            var persisted = await service2.GetBranchAsync("BR-001");
            Assert.Equal(2, persisted.Count);
            Assert.Equal("Cagayan de Oro", persisted.Single(s => s.TrackingNumber == "TRACK-01").Origin);
            Assert.Equal("InTransit", persisted.Single(s => s.TrackingNumber == "TRACK-02").Status);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }
}
