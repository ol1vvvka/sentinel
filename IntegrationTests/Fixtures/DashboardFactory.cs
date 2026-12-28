extern alias dashboard;

using dashboard::Sentinel.Dashboard;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Text;

namespace Sentinel.IntegrationTests.Fixtures;

// Dashboard в Production с подставным API: проверяются боевые настройки cookie и сессий
public sealed class DashboardFactory : WebApplicationFactory<OwnerAccount>
{
    public const string Email = "owner@example.com";
    public const string Password = "correct horse battery";

    private readonly OwnerFile _file = OwnerFile.Missing();

    public DashboardFactory(bool configured = true)
    {
        if (!configured) return;
        OwnerAccount.Create(_file.Path, Email, Password);
        Owner = OwnerAccount.Load(_file.Path);
    }

    public OwnerAccount? Owner { get; }

    public ManualTime Time { get; } = new();

    public ApiStub Api { get; } = new();

    public HttpClient CreateBrowser(bool handleCookies = true) => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = handleCookies
    });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting(OwnerAccount.FileSetting, _file.Path);
        builder.UseSetting("Api:BaseUrl", "https://api.test/");
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Time);
            services.AddHttpClient("Sentinel").ConfigurePrimaryHttpMessageHandler(() => Api);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _file.Dispose();
    }

    public sealed class ManualTime : TimeProvider
    {
        private TimeSpan _offset;

        public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + _offset;

        public void Advance(TimeSpan value) => _offset += value;
    }

    public sealed class ApiStub : HttpMessageHandler
    {
        public List<(string Path, string? Authorization)> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            lock (Requests) Requests.Add((request.RequestUri!.AbsolutePath, request.Headers.Authorization?.ToString()));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("[]", Encoding.UTF8, "application/json")
            });
        }
    }
}
