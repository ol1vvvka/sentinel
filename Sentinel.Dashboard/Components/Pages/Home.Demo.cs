namespace Sentinel.Dashboard.Components.Pages;

public partial class Home
{
    [Microsoft.AspNetCore.Components.Parameter] public bool Demo { get; set; }
    private readonly Dictionary<Guid, Measurement[]> examples = [];

    private void StartDemo()
    {
        services = [
            new(Guid.NewGuid(), "API Gateway", "https://api.example.com/health", "Основной шлюз", true, 60, 10),
            new(Guid.NewGuid(), "Auth Service", "https://auth.example.com/status", null, true, 30, 5),
            new(Guid.NewGuid(), "Cloud Storage", "https://storage.example.com/", null, true, 120, 10),
            new(Guid.NewGuid(), "Payments API", "https://pay.example.com/health", null, true, 60, 2),
            new(Guid.NewGuid(), "Web Client", "https://app.example.com/", null, false, 60, 10)
        ];
        var now = DateTimeOffset.UtcNow;
        for (int i = 0; i < services.Length; i++)
        {
            var service = services[i];
            if (!service.IsEnabled) continue;
            examples[service.Id] = Enumerable.Range(0, 100).Select(j =>
            {
                var time = now.AddSeconds(-j * service.CheckIntervalSeconds);
                if (i == 3 && j < 3) return new Measurement(time, "timeout", null, 2000);
                if (j == 46 + i || j == 76 + i) return new Measurement(time, "http_error", 503, 185);
                var ms = 115 + i * 36 + 34 * Math.Cos(j * .31) + 11 * Math.Sin(j * .86)
                    + 55 / (1 + Math.Pow((j - 21d) / 2, 2)) + Random.Shared.Next(20);
                return new Measurement(time, "up", 200, (long)ms);
            }).ToArray();
        }
        selected = services[0];
        DemoReport();
    }

    private void DemoReport()
    {
        updated = DateTimeOffset.UtcNow;
        if (selected is null) return;
        var rows = examples.GetValueOrDefault(selected.Id) ?? [];
        var from = updated.Value.AddHours(-hours);
        var history = rows.Where(x => x.CheckedAt >= from).ToArray();
        report = new Report(history.Length,
            history.Length == 0 ? null : history.Count(x => x.Outcome == "up") * 100d / history.Length,
            history.Length == 0 ? null : history.Average(x => x.DurationMs), rows.FirstOrDefault(), history);
    }
}
