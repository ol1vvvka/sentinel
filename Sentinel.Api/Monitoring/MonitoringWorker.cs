using Microsoft.EntityFrameworkCore;
using Sentinel.Domain.Entities;
using Sentinel.Infrastructure.Persistence;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace Sentinel.Api.Monitoring;

public sealed class MonitoringWorker(IServiceScopeFactory scopes, IConfiguration config,
    ILogger<MonitoringWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var targets = config.GetSection("Monitoring:Targets").GetChildren()
            .ToDictionary(x => new Uri(x["Url"]!).AbsoluteUri, x => IPAddress.Parse(x["Address"]!), StringComparer.Ordinal);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<SentinelDbContext>();
                var results = db.Set<CheckResult>();
                var services = await db.MonitoredServices.AsNoTracking().Where(s => s.IsEnabled)
                    .Select(s => new { Service = s, Last = results.Where(r => r.ServiceId == s.Id)
                        .Max(r => (DateTimeOffset?)r.CheckedAt) }).ToListAsync(stoppingToken);
                foreach (var item in services)
                {
                    var s = item.Service;
                    if (!targets.TryGetValue(s.Url, out var address) ||
                        item.Last > DateTimeOffset.UtcNow.AddSeconds(-s.CheckIntervalSeconds)) continue;
                    var result = await ProbeAsync(s, address, stoppingToken);
                    // за время запроса пользователь мог отключить или изменить сервис
                    if (!await db.MonitoredServices.AnyAsync(x => x.Id == s.Id && x.IsEnabled &&
                        x.Url == s.Url && x.UpdatedAt == s.UpdatedAt, stoppingToken)) continue;
                    results.Add(result);
                    await db.SaveChangesAsync(stoppingToken);
                    db.ChangeTracker.Clear();
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Ошибка цикла мониторинга");
            }
            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }
    }

    private static async Task<CheckResult> ProbeAsync(MonitoredService service, IPAddress address, CancellationToken stop)
    {
        var uri = new Uri(service.Url);
        using var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false, UseProxy = false, UseCookies = false,
            ConnectCallback = async (_, ct) =>
            {
                var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                try
                {
                    await socket.ConnectAsync(address, uri.Port, ct);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch { socket.Dispose(); throw; }
            }
        };
        using var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stop);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Min(service.TimeoutSeconds, 60)));
        var result = new CheckResult { ServiceId = service.Id, CheckedAt = DateTimeOffset.UtcNow };
        var timer = Stopwatch.StartNew();
        try
        {
            using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            result.HttpStatus = (int)response.StatusCode;
            result.Outcome = response.IsSuccessStatusCode ? "up" : "http_error";
        }
        catch (OperationCanceledException) when (!stop.IsCancellationRequested) { result.Outcome = "timeout"; }
        catch (HttpRequestException) { result.Outcome = "connection_error"; }
        result.DurationMs = timer.ElapsedMilliseconds;
        return result;
    }
}
