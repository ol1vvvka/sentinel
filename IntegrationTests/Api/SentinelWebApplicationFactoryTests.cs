using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Sentinel.Infrastructure.Persistence;
using Sentinel.IntegrationTests.Fixtures;
using Xunit;

namespace Sentinel.IntegrationTests.Api
{
    // проверка конфигурации и изоляции тестового HTTP-хоста
    public sealed class SentinelWebApplicationFactoryTests
        : IClassFixture<PostgreSqlFixture>
    {
        private readonly PostgreSqlFixture _fixture;

        public SentinelWebApplicationFactoryTests(
            PostgreSqlFixture fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task Factory_UsesIsolatedTestDatabase()
        {
            await using var factory =
                new SentinelWebApplicationFactory(_fixture);

            await using var scope =
                factory.Services.CreateAsyncScope();

            var context = scope.ServiceProvider
                .GetRequiredService<SentinelDbContext>();

            var environment = scope.ServiceProvider
                .GetRequiredService<IHostEnvironment>();

            Assert.Equal("Testing", environment.EnvironmentName);

            var expected = new NpgsqlConnectionStringBuilder(
                _fixture.ConnectionString);

            var actual = new NpgsqlConnectionStringBuilder(
                context.Database.GetDbConnection().ConnectionString);

            // проверяем фактическую конфигурацию EF Core до обращения
            // к БД, чтобы исключить работу с основной базой приложения
            Assert.Equal("sentinel_tests", actual.Database);
            Assert.Equal(expected.Host, actual.Host);
            Assert.Equal(expected.Port, actual.Port);
            Assert.Equal(expected.Username, actual.Username);

            Assert.True(
                string.Equals(
                    expected.Password,
                    actual.Password,
                    StringComparison.Ordinal),
                "Пароль подключения не соответствует тестовому окружению.");

            Assert.True(await context.Database.CanConnectAsync());

            // проверяем соответствие тестовой схемы миграциям приложения.
            var appliedMigrations =
                await context.Database.GetAppliedMigrationsAsync();

            var pendingMigrations =
                await context.Database.GetPendingMigrationsAsync();

            Assert.NotEmpty(appliedMigrations);
            Assert.Empty(pendingMigrations);
        }
    }
}