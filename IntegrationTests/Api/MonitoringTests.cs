using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Sentinel.Domain.Entities;
using Sentinel.IntegrationTests.Fixtures;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Sentinel.IntegrationTests.Api;

public sealed class MonitoringTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Theory]
    [InlineData(302, "http_error")]
    [InlineData(200, "up")]
    [InlineData(null, "timeout")]
    public async Task Monitoring_RegisteredTarget_PersistsOutcome(int? status, string outcome)
    {
        await fixture.ResetDatabaseAsync();
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var target = $"http://127.0.0.1:{port}/health";
        await using var factory = new SentinelWebApplicationFactory(fixture);
        await using var host = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Monitoring:Enabled", "true");
            builder.UseSetting("Monitoring:Targets:0:Url", target);
            builder.UseSetting("Monitoring:Targets:0:Address", "127.0.0.1");
        });
        using var client = host.CreateClient();
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var ct = stop.Token;
        using var ignored = await client.PostAsJsonAsync("/api/services", new { name = "Other", url = target + "/other" }, ct);
        ignored.EnsureSuccessStatusCode();
        using var created = await client.PostAsJsonAsync("/api/services", new { name = "Probe", url = target, timeoutSeconds = 1 }, ct);
        created.EnsureSuccessStatusCode();
        var path = created.Headers.Location!.AbsolutePath;
        using var peer = await listener.AcceptTcpClientAsync(ct);
        using var stream = peer.GetStream();
        using var reader = new StreamReader(stream);
        Assert.StartsWith("GET /health ", await reader.ReadLineAsync(ct));
        while (!string.IsNullOrEmpty(await reader.ReadLineAsync(ct))) { }
        if (status.HasValue)
            await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {status} Response\r\nLocation: {target}/other\r\nContent-Length: 0\r\n\r\n"), ct);
        await using var db = fixture.CreateDbContext();
        while (!await db.Set<CheckResult>().AnyAsync(ct)) await Task.Delay(100, ct);
        var report = await client.GetFromJsonAsync<JsonElement>(path + "/monitoring", ct);
        var latest = report.GetProperty("latest");
        Assert.Equal(outcome, latest.GetProperty("outcome").GetString());
        Assert.Equal(status, latest.GetProperty("httpStatus").Deserialize<int?>());
        Assert.Equal(status == 200 ? 100 : 0, report.GetProperty("availabilityPercent").GetDouble());
        Assert.False(listener.Pending());
        using var deleted = await client.DeleteAsync(path, ct);
        deleted.EnsureSuccessStatusCode();
        Assert.False(await db.Set<CheckResult>().AnyAsync(ct));
    }

    [Fact]
    public async Task Report_AggregatesFullWindowAndLimitsHistory()
    {
        await fixture.ResetDatabaseAsync();
        await using var factory = new SentinelWebApplicationFactory(fixture);
        using var client = factory.CreateClient();
        await using var db = fixture.CreateDbContext();
        var service = new MonitoredService("Report", "https://example.org");
        db.MonitoredServices.Add(service);
        await db.SaveChangesAsync();
        var path = $"/api/services/{service.Id}/monitoring";
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(path + "?hours=721")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/services/{Guid.NewGuid()}/monitoring")).StatusCode);
        var empty = await client.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal(JsonValueKind.Null, empty.GetProperty("availabilityPercent").ValueKind);
        var now = DateTimeOffset.UtcNow;
        for (int i = 1; i <= 102; i++)
            db.Set<CheckResult>().Add(new CheckResult { ServiceId = service.Id, CheckedAt = now.AddSeconds(-i),
                DurationMs = i, Outcome = i % 2 == 0 ? "up" : "timeout" });
        db.Set<CheckResult>().Add(new CheckResult { ServiceId = service.Id, CheckedAt = now.AddHours(-2), Outcome = "up" });
        await db.SaveChangesAsync();
        var report = await client.GetFromJsonAsync<JsonElement>(path + "?hours=1");
        Assert.Equal(102, report.GetProperty("count").GetInt32());
        Assert.Equal(50, report.GetProperty("availabilityPercent").GetDouble());
        Assert.Equal(51.5, report.GetProperty("meanDurationMs").GetDouble());
        Assert.Equal(100, report.GetProperty("history").GetArrayLength());
        Assert.Equal("timeout", report.GetProperty("latest").GetProperty("outcome").GetString());
    }
}
