using Microsoft.EntityFrameworkCore;
using Sentinel.Infrastructure.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace Sentinel.IntegrationTests.Fixtures
{
    // управление тестовым окружением PostgreSQL
    public sealed class PostgreSqlFixture : IAsyncLifetime
    {
        // изолированный контейнер исключает зависимость тестов от локальной БД.
        private readonly PostgreSqlContainer _container =
            new PostgreSqlBuilder("postgres:18.7")
                .WithDatabase("sentinel_tests")
                .WithUsername("sentinel_test")
                .WithPassword("sentinel_test_password")
                .Build();

        // строка подключения к запущенному тестовому контейнеру
        public string ConnectionString => _container.GetConnectionString();

        // запуск контейнера и подготовка схемы БД
        public async Task InitializeAsync()
        {
            await _container.StartAsync();

            await using var context = CreateDbContext();

            // используем миграции для проверки реальной схемы БД.
            await context.Database.MigrateAsync();
        }

        // создание независимого контекста тестовой БД
        public SentinelDbContext CreateDbContext()
        {
            var options =
                new DbContextOptionsBuilder<SentinelDbContext>()
                    .UseNpgsql(ConnectionString)
                    .Options;

            return new SentinelDbContext(options);
        }

        // освобождение ресурсов тестового контейнера
        public async Task DisposeAsync()
        {
            await _container.DisposeAsync();
        }

        // очистка данных между тестами
        public async Task ResetDatabaseAsync()
        {
            await using var context = CreateDbContext();

            // очищаем данные без пересоздания контейнера и схемы БД.
            await context.Database.ExecuteSqlRawAsync(
                "TRUNCATE TABLE public.check_results, public.monitored_services;");
        }
    }
}
