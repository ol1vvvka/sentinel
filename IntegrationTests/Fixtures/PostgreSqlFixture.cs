using Microsoft.EntityFrameworkCore;
using Sentinel.Infrastructure.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace Sentinel.IntegrationTests.Fixtures
{
    public sealed class PostgreSqlFixture : IAsyncLifetime
    {
        // изолированный контейнер PostgreSQL для тестирования.
        private readonly PostgreSqlContainer _container =
            new PostgreSqlBuilder("postgres:18.7")
                .WithDatabase("sentinel_tests")
                .WithUsername("sentinel_test")
                .WithPassword("sentinel_test_password")
                .Build();

        // запуск контейнера и подготовка схемы базы данных.
        public async Task InitializeAsync()
        {
            await _container.StartAsync();

            await using var context = CreateDbContext();

            await context.Database.MigrateAsync();
        }

        // создание независимого экземпляра контекста.
        public SentinelDbContext CreateDbContext()
        {
            var options =
                new DbContextOptionsBuilder<SentinelDbContext>()
                    .UseNpgsql(_container.GetConnectionString())
                    .Options;

            return new SentinelDbContext(options);
        }

        // освобождение ресурсов тестового окружения.
        public async Task DisposeAsync()
        {
            await _container.DisposeAsync();
        }

        // очистка тестовых данных перед выполнением очередного теста.
        public async Task ResetDatabaseAsync()
        {
            await using var context = CreateDbContext();

            await context.Database.ExecuteSqlRawAsync(
                "TRUNCATE TABLE public.monitored_services;");
        }
    }
}