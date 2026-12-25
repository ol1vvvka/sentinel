using Sentinel.Domain.Entities;
using Sentinel.Infrastructure.Persistence.Repositories;
using Sentinel.IntegrationTests.Fixtures;
using Xunit;

namespace Sentinel.IntegrationTests.Persistence.Repositories
{
    public class MonitoredServiceRepositoryTests
        : IClassFixture<PostgreSqlFixture>, IAsyncLifetime
    {
        private readonly PostgreSqlFixture _fixture;

        public MonitoredServiceRepositoryTests(
            PostgreSqlFixture fixture)
        {
            _fixture = fixture;
        }

        // подготовка чистого состояния БД перед каждым тестом.
        public async Task InitializeAsync()
        {
            await _fixture.ResetDatabaseAsync();
        }

        // контейнер освобождается на уровне Fixture.
        public Task DisposeAsync()
        {
            return Task.CompletedTask;
        }

        [Fact]
        public async Task AddAsync_ValidService_PersistsService()
        {
            var service = new MonitoredService(
                name: "Sentinel API",
                url: "https://example.com/api",
                description: "Integration test service",
                checkIntervalSeconds: 60,
                timeoutSeconds: 10);

            await using (var context = _fixture.CreateDbContext())
            {
                var repository =
                    new MonitoredServiceRepository(context);

                await repository.AddAsync(service);

                var affectedRows =
                    await repository.SaveChangesAsync();

                Assert.Equal(1, affectedRows);
            }

            await using (var context = _fixture.CreateDbContext())
            {
                var repository =
                    new MonitoredServiceRepository(context);

                var savedService =
                    await repository.GetByIdAsync(service.Id);

                Assert.NotNull(savedService);
                Assert.NotSame(service, savedService);

                Assert.Equal(service.Id, savedService.Id);
                Assert.Equal(service.Name, savedService.Name);
                Assert.Equal(service.Url, savedService.Url);

                Assert.Equal(
                    service.Description,
                    savedService.Description);

                Assert.Equal(
                    service.CheckIntervalSeconds,
                    savedService.CheckIntervalSeconds);

                Assert.Equal(
                    service.TimeoutSeconds,
                    savedService.TimeoutSeconds);

                Assert.Equal(
                    service.IsEnabled,
                    savedService.IsEnabled);

                Assert.Equal(
                    service.CreatedAt,
                    savedService.CreatedAt,
                    TimeSpan.FromMicroseconds(1));

                Assert.Equal(
                    TimeSpan.Zero,
                    savedService.CreatedAt.Offset);

                Assert.Null(savedService.UpdatedAt);
            }
        }

        [Fact]
        public async Task GetByIdAsync_NonExistingService_ReturnsNull()
        {
            await using var context = _fixture.CreateDbContext();

            var repository = new MonitoredServiceRepository(context);
            var nonExistingId = Guid.NewGuid();

            var result = await repository.GetByIdAsync(nonExistingId);

            Assert.Null(result);
        }

        [Fact]
        public async Task GetAllAsync_EmptyDatabase_ReturnsEmptyList()
        {
            await using var context = _fixture.CreateDbContext();

            var repository = new MonitoredServiceRepository(context);

            var result = await repository.GetAllAsync();

            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetAllAsync_ExistingServices_ReturnsSortedList()
        {
            var firstService = new MonitoredService(
                "Zeta API",
                "https://example.com/zeta");

            var secondService = new MonitoredService(
                "Alpha API",
                "https://example.com/alpha");

            var thirdService = new MonitoredService(
                "Beta API",
                "https://example.com/beta");

            await using (var context = _fixture.CreateDbContext())
            {
                var repository = new MonitoredServiceRepository(context);

                await repository.AddAsync(firstService);
                await repository.AddAsync(secondService);
                await repository.AddAsync(thirdService);

                await repository.SaveChangesAsync();
            }

            await using var readContext = _fixture.CreateDbContext();

            var readRepository =
                new MonitoredServiceRepository(readContext);

            var result = await readRepository.GetAllAsync();

            Assert.Equal(3, result.Count);

            Assert.Collection(
                result,
                service => Assert.Equal(secondService.Id, service.Id),
                service => Assert.Equal(thirdService.Id, service.Id),
                service => Assert.Equal(firstService.Id, service.Id));

            // проверка отсутствия отслеживаемых сущностей.
            Assert.Empty(readContext.ChangeTracker.Entries());
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task ExistsAsync_ServiceExistence_ReturnsExpectedResult(
    bool serviceExists)
        {
            var service = new MonitoredService(
                "Sentinel API",
                "https://example.com/api");

            if (serviceExists)
            {
                await using var context = _fixture.CreateDbContext();

                var repository = new MonitoredServiceRepository(context);

                await repository.AddAsync(service);
                await repository.SaveChangesAsync();
            }

            await using var readContext = _fixture.CreateDbContext();

            var readRepository =
                new MonitoredServiceRepository(readContext);

            var result = await readRepository.ExistsAsync(service.Id);

            Assert.Equal(serviceExists, result);
            Assert.Empty(readContext.ChangeTracker.Entries());
        }

        // cохранение набора тестовых сервисов в PostgreSQL.
        private async Task SeedServicesAsync(
            params MonitoredService[] services)
        {
            await using var context = _fixture.CreateDbContext();

            var repository = new MonitoredServiceRepository(context);

            foreach (var service in services)
            {
                await repository.AddAsync(service);
            }

            await repository.SaveChangesAsync();
        }

        [Theory]
        [InlineData("Sentinel", 1)]
        [InlineData("sentinel", 1)]
        [InlineData("SENTINEL", 1)]
        [InlineData("  Sentinel  ", 1)]
        [InlineData("example.com/monitoring", 1)]
        [InlineData("non-existing-service", 0)]
        public async Task SearchAsync_SearchTerm_ReturnsMatchingServices(
    string searchTerm,
    int expectedCount)
        {
            var targetService = new MonitoredService(
                "Sentinel API",
                "https://example.com/monitoring");

            var anotherService = new MonitoredService(
                "Payment Gateway",
                "https://example.com/payment");

            await SeedServicesAsync(targetService, anotherService);

            await using var context = _fixture.CreateDbContext();

            var repository = new MonitoredServiceRepository(context);

            var result = await repository.SearchAsync(searchTerm);

            Assert.Equal(expectedCount, result.Count);

            if (expectedCount > 0)
            {
                Assert.Equal(targetService.Id, Assert.Single(result).Id);
            }

            Assert.Empty(context.ChangeTracker.Entries());
        }

        [Theory]
        [InlineData(true, 2)]
        [InlineData(false, 1)]
        [InlineData(null, 3)]
        public async Task SearchAsync_IsEnabledFilter_ReturnsExpectedServices(
    bool? isEnabled,
    int expectedCount)
        {
            var firstService = new MonitoredService(
                "Sentinel API",
                "https://example.com/api");

            var secondService = new MonitoredService(
                "Payment Gateway",
                "https://example.com/payment");

            var thirdService = new MonitoredService(
                "Notification Service",
                "https://example.com/notifications");

            thirdService.Disable();

            await SeedServicesAsync(
                firstService,
                secondService,
                thirdService);

            await using var context = _fixture.CreateDbContext();

            var repository = new MonitoredServiceRepository(context);

            var result = await repository.SearchAsync(
                isEnabled: isEnabled);

            Assert.Equal(expectedCount, result.Count);

            if (isEnabled.HasValue)
            {
                Assert.All(result, service =>
                    Assert.Equal(isEnabled.Value, service.IsEnabled));
            }
        }

        [Fact]
        public async Task SearchAsync_CombinedFilters_ReturnsMatchingServices()
        {
            var activeApi = new MonitoredService(
                "Active API",
                "https://example.com/active");

            var disabledApi = new MonitoredService(
                "Disabled API",
                "https://example.com/disabled");

            var activeWebsite = new MonitoredService(
                "Website",
                "https://example.com/website");

            disabledApi.Disable();

            await SeedServicesAsync(
                activeApi,
                disabledApi,
                activeWebsite);

            await using var context = _fixture.CreateDbContext();

            var repository = new MonitoredServiceRepository(context);

            var result = await repository.SearchAsync(
                searchTerm: "API",
                isEnabled: true);

            var service = Assert.Single(result);

            Assert.Equal(activeApi.Id, service.Id);
            Assert.True(service.IsEnabled);
        }

        [Theory]
        [InlineData("%", "Availability 100%")]
        [InlineData("_", "Internal_API")]
        [InlineData("\\", "Path\\Service")]
        public async Task SearchAsync_SpecialCharacters_SearchesLiterally(
    string searchTerm,
    string expectedName)
        {
            await SeedServicesAsync(
                new MonitoredService(
                    "Availability 100%",
                    "https://example.com/availability"),

                new MonitoredService(
                    "Internal_API",
                    "https://example.com/internal"),

                new MonitoredService(
                    "Path\\Service",
                    "https://example.com/path"),

                new MonitoredService(
                    "Regular Service",
                    "https://example.com/regular"));

            await using var context = _fixture.CreateDbContext();

            var repository = new MonitoredServiceRepository(context);

            var result = await repository.SearchAsync(searchTerm);

            var service = Assert.Single(result);

            Assert.Equal(expectedName, service.Name);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task SearchAsync_EmptySearchTerm_ReturnsAllServices(
    string? searchTerm)
        {
            await SeedServicesAsync(
                new MonitoredService(
                    "Sentinel API",
                    "https://example.com/api"),

                new MonitoredService(
                    "Website",
                    "https://example.com/website"));

            await using var context = _fixture.CreateDbContext();

            var repository = new MonitoredServiceRepository(context);

            var result = await repository.SearchAsync(searchTerm);

            Assert.Equal(2, result.Count);
        }

        [Fact]
        public async Task Update_TrackedService_PersistsChanges()
        {
            var service = new MonitoredService(
                "Original API",
                "https://example.com/original");

            await SeedServicesAsync(service);

            await using (var context = _fixture.CreateDbContext())
            {
                var repository = new MonitoredServiceRepository(context);

                var existingService =
                    await repository.GetByIdAsync(service.Id);

                Assert.NotNull(existingService);

                existingService.Update(
                    name: "Updated API",
                    url: "https://example.com/updated",
                    description: "Updated description",
                    checkIntervalSeconds: 120,
                    timeoutSeconds: 20);

                existingService.Disable();

                repository.Update(existingService);

                Assert.Equal(1, await repository.SaveChangesAsync());
            }

            await using var readContext = _fixture.CreateDbContext();

            var readRepository =
                new MonitoredServiceRepository(readContext);

            var updatedService =
                await readRepository.GetByIdAsync(service.Id);

            Assert.NotNull(updatedService);

            Assert.Equal(service.Id, updatedService.Id);
            Assert.Equal("Updated API", updatedService.Name);
            Assert.Equal("https://example.com/updated", updatedService.Url);
            Assert.Equal("Updated description", updatedService.Description);
            Assert.Equal(120, updatedService.CheckIntervalSeconds);
            Assert.Equal(20, updatedService.TimeoutSeconds);

            Assert.False(updatedService.IsEnabled);
            Assert.NotNull(updatedService.UpdatedAt);

            Assert.Equal(
                service.CreatedAt,
                updatedService.CreatedAt,
                TimeSpan.FromMicroseconds(1));

            Assert.Equal(
                TimeSpan.Zero,
                updatedService.UpdatedAt.Value.Offset);
        }

        [Fact]
        public async Task Update_DetachedService_PersistsChanges()
        {
            var service = new MonitoredService(
                "Original API",
                "https://example.com/api");

            await SeedServicesAsync(service);

            service.Disable();

            await using (var context = _fixture.CreateDbContext())
            {
                var repository = new MonitoredServiceRepository(context);

                repository.Update(service);

                Assert.Equal(1, await repository.SaveChangesAsync());
            }

            await using var readContext = _fixture.CreateDbContext();

            var readRepository =
                new MonitoredServiceRepository(readContext);

            var updatedService =
                await readRepository.GetByIdAsync(service.Id);

            Assert.NotNull(updatedService);
            Assert.False(updatedService.IsEnabled);
            Assert.NotNull(updatedService.UpdatedAt);

            Assert.Equal(
                service.UpdatedAt!.Value,
                updatedService.UpdatedAt.Value,
                TimeSpan.FromMicroseconds(1));
        }

        [Fact]
        public async Task Update_UnchangedTrackedService_DoesNotModifyDatabase()
        {
            var service = new MonitoredService(
                "Sentinel API",
                "https://example.com/api");

            await SeedServicesAsync(service);

            await using var context = _fixture.CreateDbContext();

            var repository = new MonitoredServiceRepository(context);

            var existingService =
                await repository.GetByIdAsync(service.Id);

            Assert.NotNull(existingService);

            existingService.Update(
                existingService.Name,
                existingService.Url,
                existingService.Description,
                existingService.CheckIntervalSeconds,
                existingService.TimeoutSeconds);

            repository.Update(existingService);

            var affectedRows = await repository.SaveChangesAsync();

            Assert.Equal(0, affectedRows);
            Assert.Null(existingService.UpdatedAt);
        }

        [Fact]
        public async Task Delete_ExistingService_RemovesService()
        {
            var service = new MonitoredService(
                "Sentinel API",
                "https://example.com/api");

            await SeedServicesAsync(service);

            await using (var context = _fixture.CreateDbContext())
            {
                var repository = new MonitoredServiceRepository(context);

                var existingService =
                    await repository.GetByIdAsync(service.Id);

                Assert.NotNull(existingService);

                repository.Delete(existingService);

                Assert.Equal(1, await repository.SaveChangesAsync());
            }

            await using var readContext = _fixture.CreateDbContext();

            var readRepository =
                new MonitoredServiceRepository(readContext);

            Assert.False(await readRepository.ExistsAsync(service.Id));

            Assert.Null(await readRepository.GetByIdAsync(service.Id));

            Assert.Empty(await readRepository.GetAllAsync());
        }

        [Fact]
        public async Task GetAllAsync_CancelledToken_ThrowsOperationCanceledException()
        {
            await using var context = _fixture.CreateDbContext();

            var repository = new MonitoredServiceRepository(context);

            using var cancellationTokenSource =
                new CancellationTokenSource();

            cancellationTokenSource.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => repository.GetAllAsync(
                    cancellationTokenSource.Token));
        }

        [Fact]
        public async Task GetAllAsync_ServicesWithSameName_ReturnsSortedById()
        {
            var firstService = new MonitoredService(
                "Sentinel API",
                "https://example.com/first");

            var secondService = new MonitoredService(
                "Sentinel API",
                "https://example.com/second");

            var thirdService = new MonitoredService(
                "Sentinel API",
                "https://example.com/third");

            await SeedServicesAsync(
                firstService,
                secondService,
                thirdService);

            var expectedIds = new[]
            {
                firstService.Id,
                secondService.Id,
                thirdService.Id
            }
            .OrderBy(id => id)
            .ToArray();

            await using var context = _fixture.CreateDbContext();

            var repository = new MonitoredServiceRepository(context);

            var result = await repository.GetAllAsync();

            var actualIds = result
                .Select(service => service.Id)
                .ToArray();

            Assert.Equal(expectedIds, actualIds);
        }
    }
}