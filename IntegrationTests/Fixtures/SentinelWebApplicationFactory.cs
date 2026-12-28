using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using System.Net.Http.Headers;

namespace Sentinel.IntegrationTests.Fixtures
{
    // фабрика тестового HTTP-хоста Sentinel API
    public sealed class SentinelWebApplicationFactory
        : WebApplicationFactory<Program>
    {
        private readonly PostgreSqlFixture _fixture;
        private readonly OwnerFile _owner = OwnerFile.WithKey();

        public SentinelWebApplicationFactory(PostgreSqlFixture fixture)
        {
            ArgumentNullException.ThrowIfNull(fixture);

            _fixture = fixture;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("SENTINEL_OWNER_FILE", _owner.Path);

            // подменяем строку подключения, чтобы HTTP-тесты не обращались к основной базе приложения.
            builder.UseSetting(
                "ConnectionStrings:SentinelDb",
                _fixture.ConnectionString);

            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:SentinelDb"] =
                            _fixture.ConnectionString
                    });
            });
        }

        protected override void ConfigureClient(HttpClient client)
        {
            base.ConfigureClient(client);
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _owner.Key);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) _owner.Dispose();
        }
    }
}
