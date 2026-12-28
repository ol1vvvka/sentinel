using Microsoft.JSInterop;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;

namespace Sentinel.Dashboard.Components.Pages;

public partial class Home
{
    [Inject] private IHttpClientFactory Clients { get; set; } = default!;

    private record ValidationError(Dictionary<string, string[]>? Errors);
    private record Service(Guid Id, string Name, string Url, string? Description, bool IsEnabled, int CheckIntervalSeconds, int TimeoutSeconds);
    private record Measurement(DateTimeOffset CheckedAt, string Outcome, int? HttpStatus, long DurationMs);
    private record Report(int Count, double? AvailabilityPercent, double? MeanDurationMs, Measurement? Latest, Measurement[] History);
    private Service[]? services;
    private Service? selected;
    private Report? report;
    private string name = "", url = "", search = "", filter = "";
    private int hours = 24, page;
    private bool creating;
    private DateTimeOffset? updated;
    private Guid? newId;
    private static readonly string[] Pages = ["Обзор", "Сервисы", "История"];
    private static readonly string[] Icons = ["grid", "server", "history"];
    private IEnumerable<Service> Catalog => (services ?? []).Where(s =>
        (filter == "" || s.IsEnabled == (filter == "true")) &&
        (s.Name.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) ||
         s.Url.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)));
    private void CloseForm() { creating = false; error = null; }
    private ElementReference nameField;
    private bool focusName;
    private void NewService() { creating = focusName = true; error = null; }
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!focusName || !creating) return;
        focusName = false;
        await nameField.FocusAsync();
    }
    private void Navigate(int index) { page = index; search = filter = ""; }
    private void ResetFilters() { search = filter = ""; }
    protected override Task OnInitializedAsync()
    {
        if (!Demo) return Refresh();
        StartDemo();
        return Task.CompletedTask;
    }
    private async Task Load(HttpClient api)
    {
        services = await api.GetFromJsonAsync<Service[]>("api/services") ?? [];
        selected = services.FirstOrDefault(x => x.Id == (newId ?? selected?.Id)) ??
            services.FirstOrDefault(x => x.IsEnabled) ?? services.FirstOrDefault();
        newId = null;
        updated = DateTimeOffset.UtcNow;
        await GetReport(api);
    }
    private Task Refresh()
    {
        if (!Demo) return Run(Load);
        StartDemoRefresh();
        return Task.CompletedTask;
    }

    private void StartDemoRefresh()
    {
        if (selected is not null && selected.IsEnabled && examples.TryGetValue(selected.Id, out var rows))
        {
            var now = DateTimeOffset.UtcNow;
            if (now - rows[0].CheckedAt >= TimeSpan.FromSeconds(selected.CheckIntervalSeconds))
                examples[selected.Id] = rows.Prepend(rows[0] with { CheckedAt = now }).Take(100).ToArray();
        }
        DemoReport();
    }
    private Task ReloadReport()
    {
        if (!Demo) return Run(GetReport);
        DemoReport();
        return Task.CompletedTask;
    }
    private Task ChangeService(ChangeEventArgs args) =>
        Select(services!.Single(s => s.Id.ToString() == args.Value?.ToString()));
    private Task Select(Service s)
    {
        if (busy) return Task.CompletedTask;
        selected = s;
        page = 0;
        return ReloadReport();
    }
    private async Task GetReport(HttpClient api)
    {
        report = null;
        if (selected is null) return;
        report = await api.GetFromJsonAsync<Report>($"api/services/{selected.Id}/monitoring?hours={hours}");
        updated = DateTimeOffset.UtcNow;
    }
    private string interval = "60", timeout = "10";
    private string? error;
    private bool busy;
    private static string Metric(double? value, string unit) => value.HasValue ? $"{value:N1}{unit}" : "—";
    private static string Outcome(string value) => value switch { "up" => "Доступен", "timeout" => "Таймаут", "connection_error" => "Ошибка соединения", _ => "Ошибка HTTP" };

    private async Task Run(Func<HttpClient, Task> action)
    {
        if (busy) return;
        busy = true;
        error = null;
        try { using var api = Clients.CreateClient("Sentinel"); await action(api); }
        catch (HttpRequestException ex) { error = ex.StatusCode is null ? "API недоступен. Проверьте адрес и запуск API." : $"API вернул HTTP {(int)ex.StatusCode}. Проверьте данные и повторите запрос."; }
        catch (TaskCanceledException) { error = "Время ожидания API истекло."; }
        finally { busy = false; }
    }
    private void ValidateTiming()
    {
        error = int.TryParse(interval, out var seconds) && seconds > 0 &&
            int.TryParse(timeout, out var limit) && limit is >= 1 and <= 60
            ? null : "Введите целые секунды. Интервал от 1 до 2147483647, таймаут от 1 до 60.";
    }
    private Task Create()
    {
        if (!Demo) return CreateLive();
        ValidateTiming();
        if (error is not null) return Task.CompletedTask;
        if (string.IsNullOrWhiteSpace(name) || !Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https"))
        {
            error = "Введите название и корректный адрес HTTP или HTTPS.";
            return Task.CompletedTask;
        }
        selected = new Service(Guid.NewGuid(), name.Trim(), uri.AbsoluteUri, null, true, int.Parse(interval), int.Parse(timeout));
        services = [.. services!, selected];
        name = url = search = filter = "";
        CloseForm();
        page = 1;
        DemoReport();
        return Task.CompletedTask;
    }
    private Task CreateLive() => Run(async api => {
        ValidateTiming();
        if (error is not null) return;
        using var response = await api.PostAsJsonAsync("api/services", new {
            name, url, checkIntervalSeconds = int.Parse(interval), timeoutSeconds = int.Parse(timeout)
        });
        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            var problem = await response.Content.ReadFromJsonAsync<ValidationError>();
            error = problem?.Errors?.Values.SelectMany(messages => messages).FirstOrDefault()
                ?? "Проверьте название, адрес и время проверки.";
            return;
        }
        response.EnsureSuccessStatusCode();
        newId = (await response.Content.ReadFromJsonAsync<Service>())?.Id;
        name = url = search = filter = "";
        CloseForm();
        page = 1;
        await Load(api);
    });
    private Task Toggle(Service s)
    {
        if (!Demo) return ToggleLive(s);
        var changed = s with { IsEnabled = !s.IsEnabled };
        services = services!.Select(x => x.Id == s.Id ? changed : x).ToArray();
        if (selected?.Id == s.Id) selected = changed;
        return Task.CompletedTask;
    }
    private Task ToggleLive(Service s) => Run(async api => {
        using var response = await api.PatchAsync($"api/services/{s.Id}/{(s.IsEnabled ? "disable" : "enable")}", null);
        response.EnsureSuccessStatusCode();
        await Load(api);
    });
    private string Status => !selected!.IsEnabled ? "Отключён" :
        report?.Latest is null ? "Нет данных" : Outcome(report.Latest.Outcome);
    private string StateClass => !selected!.IsEnabled || report?.Latest == null ? "" :
        report.Latest.Outcome == "up" ? "ok" : "fail";
    private LatencyChart.Sample[] Series => report?.History.Reverse()
        .Select(row => new LatencyChart.Sample(row.CheckedAt, row.DurationMs, Outcome(row.Outcome))).ToArray() ?? [];
    private static string Number(double? value) =>
        value?.ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("ru-RU")) ?? "—";
    private static string Invariant(double value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    private static string PeriodName(int h) => h switch { 1 => "Час", 24 => "Сутки", 168 => "Неделя", _ => "30 дней" };
    private Task Period(int h) { hours = h; return ReloadReport(); }
    private async Task UseLight() => await JS.InvokeVoidAsync("sentinelTheme.set", "light");
    private async Task UseDark() => await JS.InvokeVoidAsync("sentinelTheme.set", "dark");
    private void HandleKey(Microsoft.AspNetCore.Components.Web.KeyboardEventArgs e)
    {
        if (e.Key == "Escape") CloseForm();
    }
}
