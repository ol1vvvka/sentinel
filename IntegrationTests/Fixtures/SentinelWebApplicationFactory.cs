using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Sentinel.IntegrationTests.Fixtures
{
    // фабрика тестового HTTP-хоста Sentinel API
    public sealed class SentinelWebApplicationFactory
        : WebApplicationFactory<Program>
    {
        private readonly PostgreSqlFixture _fixture;

        public SentinelWebApplicationFactory(PostgreSqlFixture fixture)
        {
            ArgumentNullException.ThrowIfNull(fixture);

            _fixture = fixture;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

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
    }
}
