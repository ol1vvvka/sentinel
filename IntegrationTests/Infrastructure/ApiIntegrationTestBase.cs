using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Sentinel.Infrastructure.Persistence;
using Sentinel.IntegrationTests.Fixtures;
using Xunit;

namespace Sentinel.IntegrationTests.Infrastructure
{
    public abstract class ApiIntegrationTestBase : IAsyncLifetime
    {
        private readonly PostgreSqlFixture _fixture;
        private readonly SentinelWebApplicationFactory _factory;

        // HTTP-клиент для обращения к тестовому API
        protected HttpClient Client { get; }

        // изолированное окружение PostgreSQL
        protected PostgreSqlFixture Fixture => _fixture;

        protected ApiIntegrationTestBase(PostgreSqlFixture fixture)
        {
            ArgumentNullException.ThrowIfNull(fixture);

            _fixture = fixture;
            _factory = new SentinelWebApplicationFactory(fixture);

            // HTTPS исключает перенаправление запросов middleware,
            // а отключение редиректов позволяет проверять исходные HTTP-статусы
            Client = _factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    BaseAddress = new Uri("https://localhost"),
                    AllowAutoRedirect = false
                });
        }

        public async Task InitializeAsync()
        {
            await using var scope =
                _factory.Services.CreateAsyncScope();

            var context = scope.ServiceProvider
                .GetRequiredService<SentinelDbContext>();

            var expected = new NpgsqlConnectionStringBuilder(
                _fixture.ConnectionString);

            var actual = new NpgsqlConnectionStringBuilder(
                context.Database.GetDbConnection().ConnectionString);

            // проверяем подключение перед очисткой данных
            // при ошибочной конфигурации тест не должен выполнять операции с основной базой приложения
            if (actual.Database != "sentinel_tests" ||
                actual.Database != expected.Database ||
                actual.Host != expected.Host ||
                actual.Port != expected.Port ||
                actual.Username != expected.Username ||
                actual.Password != expected.Password)
            {
                throw new InvalidOperationException(
                    "HTTP-хост подключён не к тестовой базе данных.");
            }

            await _fixture.ResetDatabaseAsync();
        }

        // освобождение ресурсов HTTP-хоста после теста
        public async Task DisposeAsync()
        {
            Client.Dispose();

            await _factory.DisposeAsync();
        }
    }
}
