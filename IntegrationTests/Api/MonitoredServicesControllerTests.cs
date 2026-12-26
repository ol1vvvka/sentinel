using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Sentinel.Application.DTOs.MonitoredServices;
using Sentinel.IntegrationTests.Fixtures;
using Sentinel.IntegrationTests.Infrastructure;
using Xunit;
using Sentinel.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Sentinel.Domain.Constants;
using System.Text;

namespace Sentinel.IntegrationTests.Api
{
    // Интеграционные тесты REST API управления контролируемыми сервисами
    public sealed class MonitoredServicesControllerTests
        : ApiIntegrationTestBase, IClassFixture<PostgreSqlFixture>
    {
        private const string BaseUrl = "/api/services";

        public MonitoredServicesControllerTests(
            PostgreSqlFixture fixture)
            : base(fixture)
        {
        }

        [Fact]
        public async Task GetAll_EmptyDatabase_ReturnsEmptyList()
        {
            using var response = await Client.GetAsync(BaseUrl);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var services = await response.Content
                .ReadFromJsonAsync<MonitoredServiceDto[]>();

            Assert.NotNull(services);
            Assert.Empty(services);
        }

        [Fact]
        public async Task Create_ValidRequest_ReturnsCreated()
        {
            var request = new CreateMonitoredServiceDto(
                Name: "GitHub API",
                Url: "https://api.github.com",
                Description: "Сервис для проверки доступности GitHub",
                CheckIntervalSeconds: 120,
                TimeoutSeconds: 15);

            using var response =
                await Client.PostAsJsonAsync(BaseUrl, request);

            Assert.Equal(
                HttpStatusCode.Created,
                response.StatusCode);

            var service = await response.Content
                .ReadFromJsonAsync<MonitoredServiceDto>();

            Assert.NotNull(service);
            Assert.NotEqual(Guid.Empty, service.Id);
            Assert.Equal(request.Name, service.Name);
            Assert.Equal(request.Description, service.Description);
            Assert.Equal("https://api.github.com/", service.Url);
            Assert.Equal(120, service.CheckIntervalSeconds);
            Assert.Equal(15, service.TimeoutSeconds);
            Assert.True(service.IsEnabled);
            Assert.NotEqual(default(DateTimeOffset), service.CreatedAt);
            Assert.Null(service.UpdatedAt);

            // Location должен указывать на ресурс, созданный POST-запросом
            Assert.NotNull(response.Headers.Location);

            var location = new Uri(
                Client.BaseAddress!,
                response.Headers.Location);

            Assert.Equal(
                $"{BaseUrl}/{service.Id}",
                location.AbsolutePath);

            // Проверяем сохранение через независимый контекст EF Core,
            // чтобы исключить проверку только возвращённого HTTP-ответа
            await using var context = Fixture.CreateDbContext();

            var storedService = await context.MonitoredServices
                .AsNoTracking()
                .SingleAsync(x => x.Id == service.Id);

            Assert.Equal(service.Name, storedService.Name);
            Assert.Equal(service.Description, storedService.Description);
            Assert.Equal(service.Url, storedService.Url);
            Assert.Equal(
                service.CheckIntervalSeconds,
                storedService.CheckIntervalSeconds);
            Assert.Equal(
                service.TimeoutSeconds,
                storedService.TimeoutSeconds);
            Assert.Equal(service.IsEnabled, storedService.IsEnabled);
            Assert.Null(storedService.UpdatedAt);
        }

        [Fact]
        public async Task GetById_NonExistingService_ReturnsNotFound()
        {
            var id = Guid.NewGuid();

            using var response =
                await Client.GetAsync($"{BaseUrl}/{id}");

            Assert.Equal(
                HttpStatusCode.NotFound,
                response.StatusCode);
        }

        [Fact]
        public async Task GetAll_ExistingServices_ReturnsSortedList()
        {
            var first = new MonitoredService(
                "Zebra API",
                "https://zebra.example.com");

            var second = new MonitoredService(
                "Alpha API",
                "https://alpha.example.com");

            await SeedServicesAsync(first, second);

            using var response = await Client.GetAsync(BaseUrl);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var services = await response.Content
                .ReadFromJsonAsync<MonitoredServiceDto[]>();

            Assert.NotNull(services);
            Assert.Equal(2, services.Length);

            // Порядок добавления отличается от ожидаемого порядка выдачи,
            // поэтому тест проверяет фактическую сортировку результатов
            Assert.Equal(second.Id, services[0].Id);
            Assert.Equal(first.Id, services[1].Id);
        }

        [Fact]
        public async Task GetById_ExistingService_ReturnsService()
        {
            var expected = new MonitoredService(
                "GitHub API",
                "https://api.github.com",
                "Тестовый сервис",
                120,
                15);

            expected.Disable();

            await SeedServicesAsync(expected);

            using var response =
                await Client.GetAsync($"{BaseUrl}/{expected.Id}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var actual = await response.Content
                .ReadFromJsonAsync<MonitoredServiceDto>();

            Assert.NotNull(actual);
            Assert.Equal(expected.Id, actual.Id);
            Assert.Equal(expected.Name, actual.Name);
            Assert.Equal(expected.Description, actual.Description);
            Assert.Equal(expected.Url, actual.Url);
            Assert.Equal(expected.CheckIntervalSeconds,
                actual.CheckIntervalSeconds);
            Assert.Equal(expected.TimeoutSeconds,
                actual.TimeoutSeconds);
            Assert.Equal(expected.IsEnabled, actual.IsEnabled);

            // PostgreSQL хранит временные метки с точностью до микросекунд,
            // поэтому допускаем потерю точности менее одной микросекунды
            Assert.InRange(
                (actual.CreatedAt - expected.CreatedAt).Duration().Ticks,
                0L,
                9L);

            Assert.NotNull(actual.UpdatedAt);

            Assert.InRange(
                (actual.UpdatedAt.Value -
                 expected.UpdatedAt!.Value).Duration().Ticks,
                0L,
                9L);
        }

        [Fact]
        public async Task Create_MinimalRequest_UsesDefaultValues()
        {
            // Отправляем только обязательные поля, чтобы проверить
            // значения по умолчанию при десериализации HTTP-запроса
            var request = new
            {
                name = "Minimal API",
                url = "https://example.com"
            };

            using var response =
                await Client.PostAsJsonAsync(BaseUrl, request);

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var service = await response.Content
                .ReadFromJsonAsync<MonitoredServiceDto>();

            Assert.NotNull(service);
            Assert.NotEqual(Guid.Empty, service.Id);
            Assert.Equal("Minimal API", service.Name);
            Assert.Equal("https://example.com/", service.Url);
            Assert.Null(service.Description);
            Assert.Equal(60, service.CheckIntervalSeconds);
            Assert.Equal(10, service.TimeoutSeconds);
            Assert.True(service.IsEnabled);
            Assert.Null(service.UpdatedAt);

            await using var context = Fixture.CreateDbContext();

            var stored = await context.MonitoredServices
                .AsNoTracking()
                .SingleAsync(x => x.Id == service.Id);

            Assert.Equal(60, stored.CheckIntervalSeconds);
            Assert.Equal(10, stored.TimeoutSeconds);
            Assert.True(stored.IsEnabled);
            Assert.Null(stored.Description);
        }

        [Fact]
        public async Task Update_ExistingService_PersistsChanges()
        {
            var original = new MonitoredService(
                "Original API",
                "https://original.example.com");

            original.Disable();

            await SeedServicesAsync(original);

            var request = new UpdateMonitoredServiceDto(
                Name: "Updated API",
                Url: "https://updated.example.com",
                Description: "Обновлённое описание",
                CheckIntervalSeconds: 180,
                TimeoutSeconds: 20);

            using var response = await Client.PutAsJsonAsync(
                $"{BaseUrl}/{original.Id}",
                request);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var updated = await response.Content
                .ReadFromJsonAsync<MonitoredServiceDto>();

            Assert.NotNull(updated);
            Assert.Equal(original.Id, updated.Id);
            Assert.Equal(request.Name, updated.Name);
            Assert.Equal(request.Description, updated.Description);
            Assert.Equal("https://updated.example.com/", updated.Url);
            Assert.Equal(180, updated.CheckIntervalSeconds);
            Assert.Equal(20, updated.TimeoutSeconds);

            // Обновление параметров мониторинга не должно
            // автоматически активировать отключённый сервис
            Assert.False(updated.IsEnabled);
            Assert.NotNull(updated.UpdatedAt);

            Assert.InRange(
                (updated.CreatedAt - original.CreatedAt).Duration().Ticks,
                0L,
                9L);

            await using var context = Fixture.CreateDbContext();

            var stored = await context.MonitoredServices
                .AsNoTracking()
                .SingleAsync(x => x.Id == original.Id);

            Assert.Equal(updated.Name, stored.Name);
            Assert.Equal(updated.Description, stored.Description);
            Assert.Equal(updated.Url, stored.Url);
            Assert.Equal(updated.CheckIntervalSeconds,
                stored.CheckIntervalSeconds);
            Assert.Equal(updated.TimeoutSeconds,
                stored.TimeoutSeconds);
            Assert.False(stored.IsEnabled);
            Assert.NotNull(stored.UpdatedAt);

            Assert.InRange(
                (stored.UpdatedAt.Value -
                 updated.UpdatedAt.Value).Duration().Ticks,
                0L,
                9L);
        }

        [Fact]
        public async Task Update_NonExistingService_ReturnsNotFound()
        {
            var id = Guid.NewGuid();

            var request = new UpdateMonitoredServiceDto(
                Name: "Missing API",
                Url: "https://example.com",
                Description: null,
                CheckIntervalSeconds: 60,
                TimeoutSeconds: 10);

            using var response = await Client.PutAsJsonAsync(
                $"{BaseUrl}/{id}",
                request);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            // PUT не должен создавать отсутствующий ресурс
            await using var context = Fixture.CreateDbContext();

            Assert.False(await context.MonitoredServices.AnyAsync());
        }

        [Fact]
        public async Task Delete_ExistingService_RemovesService()
        {
            var service = new MonitoredService(
                "Deleted API",
                "https://example.com");

            await SeedServicesAsync(service);

            using var response =
                await Client.DeleteAsync($"{BaseUrl}/{service.Id}");

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Empty(await response.Content.ReadAsByteArrayAsync());

            await using var context = Fixture.CreateDbContext();

            Assert.False(
                await context.MonitoredServices
                    .AnyAsync(x => x.Id == service.Id));

            // После удаления ресурс должен стать недоступным через API
            using var getResponse =
                await Client.GetAsync($"{BaseUrl}/{service.Id}");

            Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
        }

        [Fact]
        public async Task Delete_NonExistingService_ReturnsNotFound()
        {
            var existing = new MonitoredService(
                "Existing API",
                "https://example.com");

            await SeedServicesAsync(existing);

            var missingId = Guid.NewGuid();

            using var response =
                await Client.DeleteAsync($"{BaseUrl}/{missingId}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            // Ошибочное удаление не должно затрагивать другие записи
            await using var context = Fixture.CreateDbContext();

            var stored = await context.MonitoredServices
                .AsNoTracking()
                .SingleAsync();

            Assert.Equal(existing.Id, stored.Id);
        }

        private async Task SeedServicesAsync(
            params MonitoredService[] services)
        {
            // Подготавливаем данные напрямую через EF Core,
            // чтобы GET, PUT и DELETE не зависели от корректности POST
            await using var context = Fixture.CreateDbContext();

            await context.MonitoredServices.AddRangeAsync(services);

            await context.SaveChangesAsync();
        }

        [Theory]
        [InlineData("GitHub API")]
        [InlineData("github api")]
        [InlineData("GitHub")]
        [InlineData("  GitHub API  ")]
        public async Task Search_ByName_ReturnsMatchingServices(
            string searchTerm)
        {
            var expected = new MonitoredService(
                "GitHub API",
                "https://api.github.com");

            var unrelated = new MonitoredService(
                "GitLab API",
                "https://gitlab.com");

            await SeedServicesAsync(expected, unrelated);

            using var response = await Client.GetAsync(
                $"{BaseUrl}?searchTerm={Uri.EscapeDataString(searchTerm)}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var services = await response.Content
                .ReadFromJsonAsync<MonitoredServiceDto[]>();

            Assert.NotNull(services);

            var service = Assert.Single(services);

            Assert.Equal(expected.Id, service.Id);
        }

        [Fact]
        public async Task Search_ByUrl_ReturnsMatchingServices()
        {
            var expected = new MonitoredService(
                "Source Control",
                "https://api.github.com");

            var unrelated = new MonitoredService(
                "Company Portal",
                "https://portal.example.com");

            await SeedServicesAsync(expected, unrelated);

            using var response = await Client.GetAsync(
                $"{BaseUrl}?searchTerm=api.github.com");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var services = await response.Content
                .ReadFromJsonAsync<MonitoredServiceDto[]>();

            Assert.NotNull(services);

            var service = Assert.Single(services);

            Assert.Equal(expected.Id, service.Id);
        }

        [Fact]
        public async Task Search_NoMatches_ReturnsEmptyList()
        {
            await SeedServicesAsync(
                new MonitoredService(
                    "GitHub API",
                    "https://api.github.com"));

            using var response = await Client.GetAsync(
                $"{BaseUrl}?searchTerm=nonexistent");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var services = await response.Content
                .ReadFromJsonAsync<MonitoredServiceDto[]>();

            Assert.NotNull(services);
            Assert.Empty(services);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Filter_ByStatus_ReturnsMatchingServices(
            bool isEnabled)
        {
            var enabled = new MonitoredService(
                "Enabled API",
                "https://enabled.example.com");

            var disabled = new MonitoredService(
                "Disabled API",
                "https://disabled.example.com");

            disabled.Disable();

            await SeedServicesAsync(enabled, disabled);

            var expectedId = isEnabled
                ? enabled.Id
                : disabled.Id;

            using var response = await Client.GetAsync(
                $"{BaseUrl}?isEnabled={isEnabled.ToString().ToLowerInvariant()}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var services = await response.Content
                .ReadFromJsonAsync<MonitoredServiceDto[]>();

            Assert.NotNull(services);

            var service = Assert.Single(services);

            Assert.Equal(expectedId, service.Id);
            Assert.Equal(isEnabled, service.IsEnabled);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Search_WithStatusFilter_ReturnsMatchingServices(
            bool isEnabled)
        {
            var enabled = new MonitoredService(
                "GitHub Production",
                "https://production.example.com");

            var disabled = new MonitoredService(
                "GitHub Development",
                "https://development.example.com");

            disabled.Disable();

            var unrelatedEnabled = new MonitoredService(
                "GitLab Production",
                "https://gitlab-production.example.com");

            var unrelatedDisabled = new MonitoredService(
                "GitLab Development",
                "https://gitlab-development.example.com");

            unrelatedDisabled.Disable();

            await SeedServicesAsync(
                enabled,
                disabled,
                unrelatedEnabled,
                unrelatedDisabled);

            var expectedId = isEnabled
                ? enabled.Id
                : disabled.Id;

            using var response = await Client.GetAsync(
                $"{BaseUrl}?searchTerm=GitHub&isEnabled={isEnabled.ToString().ToLowerInvariant()}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var services = await response.Content
                .ReadFromJsonAsync<MonitoredServiceDto[]>();

            Assert.NotNull(services);

            // В исходных данных есть записи, удовлетворяющие только одному условию,
            // поэтому тест проверяет совместную работу фильтров по принципу AND
            var service = Assert.Single(services);

            Assert.Equal(expectedId, service.Id);
            Assert.Equal(isEnabled, service.IsEnabled);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task Search_EmptyTerm_ReturnsAllServices(
            string searchTerm)
        {
            var first = new MonitoredService(
                "Alpha API",
                "https://alpha.example.com");

            var second = new MonitoredService(
                "Beta API",
                "https://beta.example.com");

            second.Disable();

            await SeedServicesAsync(first, second);

            using var response = await Client.GetAsync(
                $"{BaseUrl}?searchTerm={Uri.EscapeDataString(searchTerm)}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var services = await response.Content
                .ReadFromJsonAsync<MonitoredServiceDto[]>();

            Assert.NotNull(services);
            Assert.Equal(2, services.Length);

            Assert.Contains(services, x => x.Id == first.Id);
            Assert.Contains(services, x => x.Id == second.Id);
        }

        [Theory]
        [InlineData("%")]
        [InlineData("_")]
        [InlineData("\\")]
        public async Task Search_SpecialCharacters_TreatsCharactersLiterally(
            string searchTerm)
        {
            var expected = new MonitoredService(
                $"API {searchTerm} Service",
                "https://expected.example.com");

            var unrelated = new MonitoredService(
                "API X Service",
                "https://unrelated.example.com");

            await SeedServicesAsync(expected, unrelated);

            // URL-кодирование сохраняет специальные символы при передаче через HTTP,
            // а репозиторий должен экранировать их для ILIKE
            using var response = await Client.GetAsync(
                $"{BaseUrl}?searchTerm={Uri.EscapeDataString(searchTerm)}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var services = await response.Content
                .ReadFromJsonAsync<MonitoredServiceDto[]>();

            Assert.NotNull(services);

            var service = Assert.Single(services);

            Assert.Equal(expected.Id, service.Id);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task ChangeStatus_ExistingService_PersistsChanges(
            bool isEnabled)
        {
            var service = new MonitoredService(
                "GitHub API",
                "https://api.github.com",
                "Тестовый сервис",
                120,
                15);

            // Исходное состояние должно отличаться от целевого,
            // чтобы проверять фактическое изменение активности
            if (isEnabled)
            {
                service.Disable();
            }

            await SeedServicesAsync(service);

            var operation = isEnabled ? "enable" : "disable";

            using var response = await Client.PatchAsync(
                $"{BaseUrl}/{service.Id}/{operation}",
                null);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var updated = await response.Content
                .ReadFromJsonAsync<MonitoredServiceDto>();

            Assert.NotNull(updated);
            Assert.Equal(service.Id, updated.Id);
            Assert.Equal(isEnabled, updated.IsEnabled);
            Assert.NotNull(updated.UpdatedAt);

            // Изменение активности не должно затрагивать
            // остальные параметры мониторинга
            Assert.Equal(service.Name, updated.Name);
            Assert.Equal(service.Description, updated.Description);
            Assert.Equal(service.Url, updated.Url);
            Assert.Equal(service.CheckIntervalSeconds,
                updated.CheckIntervalSeconds);
            Assert.Equal(service.TimeoutSeconds,
                updated.TimeoutSeconds);

            Assert.InRange(
                (updated.CreatedAt - service.CreatedAt).Duration().Ticks,
                0L,
                9L);

            await using var context = Fixture.CreateDbContext();

            var stored = await context.MonitoredServices
                .AsNoTracking()
                .SingleAsync(x => x.Id == service.Id);

            Assert.Equal(isEnabled, stored.IsEnabled);
            Assert.Equal(service.Name, stored.Name);
            Assert.Equal(service.Description, stored.Description);
            Assert.Equal(service.Url, stored.Url);
            Assert.Equal(service.CheckIntervalSeconds,
                stored.CheckIntervalSeconds);
            Assert.Equal(service.TimeoutSeconds,
                stored.TimeoutSeconds);

            Assert.NotNull(stored.UpdatedAt);

            Assert.InRange(
                (stored.UpdatedAt.Value -
                 updated.UpdatedAt.Value).Duration().Ticks,
                0L,
                9L);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task ChangeStatus_AlreadyInTargetState_IsIdempotent(
            bool isEnabled)
        {
            var service = new MonitoredService(
                "GitHub API",
                "https://api.github.com");

            if (!isEnabled)
            {
                service.Disable();
            }

            await SeedServicesAsync(service);

            var operation = isEnabled ? "enable" : "disable";

            // Получаем исходное состояние непосредственно из БД,
            // чтобы учитывать точность временных меток PostgreSQL
            await using var context = Fixture.CreateDbContext();

            var before = await context.MonitoredServices
                .AsNoTracking()
                .SingleAsync(x => x.Id == service.Id);

            using var response = await Client.PatchAsync(
                $"{BaseUrl}/{service.Id}/{operation}",
                null);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var result = await response.Content
                .ReadFromJsonAsync<MonitoredServiceDto>();

            Assert.NotNull(result);
            Assert.Equal(before.Id, result.Id);
            Assert.Equal(isEnabled, result.IsEnabled);

            // Повторная операция не является изменением состояния
            // и не должна обновлять временную метку
            Assert.Equal(before.UpdatedAt, result.UpdatedAt);
            Assert.Equal(before.CreatedAt, result.CreatedAt);

            var after = await context.MonitoredServices
                .AsNoTracking()
                .SingleAsync(x => x.Id == service.Id);

            Assert.Equal(before.Id, after.Id);
            Assert.Equal(before.Name, after.Name);
            Assert.Equal(before.Description, after.Description);
            Assert.Equal(before.Url, after.Url);
            Assert.Equal(before.CheckIntervalSeconds,
                after.CheckIntervalSeconds);
            Assert.Equal(before.TimeoutSeconds,
                after.TimeoutSeconds);
            Assert.Equal(before.IsEnabled, after.IsEnabled);
            Assert.Equal(before.CreatedAt, after.CreatedAt);
            Assert.Equal(before.UpdatedAt, after.UpdatedAt);
        }

        [Theory]
        [InlineData("enable")]
        [InlineData("disable")]
        public async Task ChangeStatus_NonExistingService_ReturnsNotFound(
            string operation)
        {
            var existing = new MonitoredService(
                "Existing API",
                "https://example.com");

            await SeedServicesAsync(existing);

            var missingId = Guid.NewGuid();

            using var response = await Client.PatchAsync(
                $"{BaseUrl}/{missingId}/{operation}",
                null);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            await using var context = Fixture.CreateDbContext();

            var stored = await context.MonitoredServices
                .AsNoTracking()
                .SingleAsync();

            // Запрос к отсутствующему ресурсу не должен создавать
            // новые записи или изменять состояние существующих
            Assert.Equal(existing.Id, stored.Id);
            Assert.Equal(existing.IsEnabled, stored.IsEnabled);
            Assert.Equal(existing.UpdatedAt, stored.UpdatedAt);
        }

        // набор запросов, нарушающих доменные ограничения
        public static TheoryData<CreateMonitoredServiceDto, string>
            InvalidCreateRequests => new()
        {
            {
                new CreateMonitoredServiceDto("", "https://example.com"),
                "name"
            },
            {
                new CreateMonitoredServiceDto("   ", "https://example.com"),
                "name"
            },
            {
                new CreateMonitoredServiceDto(
                    new string('A', MonitoredServiceConstraints.MaxNameLength + 1),
                    "https://example.com"),
                "name"
            },
            {
                new CreateMonitoredServiceDto(
                    "Test API",
                    "https://example.com",
                    new string('A', MonitoredServiceConstraints.MaxDescriptionLength + 1)),
                "description"
            },
            {
                new CreateMonitoredServiceDto("Test API", "invalid-url"),
                "url"
            },
            {
                new CreateMonitoredServiceDto("Test API", "ftp://example.com"),
                "url"
            },
            {
                new CreateMonitoredServiceDto(
                    "Test API",
                    "https://example.com/" +
                    new string('a', MonitoredServiceConstraints.MaxUrlLength)),
                "url"
            },
            {
                new CreateMonitoredServiceDto(
                    "Test API",
                    "https://example.com",
                    CheckIntervalSeconds: 0),
                "checkIntervalSeconds"
            },
            {
                new CreateMonitoredServiceDto(
                    "Test API",
                    "https://example.com",
                    CheckIntervalSeconds: -1),
                "checkIntervalSeconds"
            },
            {
                new CreateMonitoredServiceDto(
                    "Test API",
                    "https://example.com",
                    TimeoutSeconds: 0),
                "timeoutSeconds"
            },
            {
                new CreateMonitoredServiceDto(
                    "Test API",
                    "https://example.com",
                    TimeoutSeconds: -1),
                "timeoutSeconds"
            }
        };

        [Theory]
        [MemberData(nameof(InvalidCreateRequests))]
        public async Task Create_InvalidRequest_ReturnsValidationProblem(
            CreateMonitoredServiceDto request,
            string expectedField)
        {
            using var response =
                await Client.PostAsJsonAsync(BaseUrl, request);

            var problem = await AssertValidationProblemAsync(
                response,
                expectedField);

            // Доменное исключение должно преобразовываться
            // в стандартизированный HTTP-ответ без потери поля ошибки
            Assert.Equal("Ошибка валидации", problem.Title);
            Assert.Equal(BaseUrl, problem.Instance);
            Assert.True(problem.Extensions.ContainsKey("traceId"));

            // Отклонённый запрос не должен оставлять
            // некорректные данные в PostgreSQL
            await using var context = Fixture.CreateDbContext();

            Assert.False(await context.MonitoredServices.AnyAsync());
        }

        private static async Task<ValidationProblemDetails> AssertValidationProblemAsync(
            HttpResponseMessage response,
            string expectedField)
        {
            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);

            Assert.Equal(
                "application/problem+json",
                response.Content.Headers.ContentType?.MediaType);

            var problem = await response.Content
                .ReadFromJsonAsync<ValidationProblemDetails>();

            Assert.NotNull(problem);
            Assert.Equal(400, problem.Status);

            // Проверяем не только наличие ошибки,
            // но и её привязку к конкретному входному параметру
            Assert.True(
                problem.Errors.TryGetValue(expectedField, out var errors),
                $"Expected field: '{expectedField}'. " +
                $"Actual fields: {string.Join(", ", problem.Errors.Keys)}");

            Assert.NotNull(errors);
            Assert.NotEmpty(errors);

            Assert.All(errors, error =>
                Assert.False(string.IsNullOrWhiteSpace(error)));

            return problem;
        }


        [Theory]
        [InlineData("{", "$")]
        [InlineData("{\"name\":", "$.name")]
        [InlineData("{\"name\":\"Test API\",}", "$")]
        public async Task Create_MalformedJson_ReturnsBadRequest(
            string json,
            string expectedField)
        {
            using var content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json");

            using var response = await Client.PostAsync(
                BaseUrl,
                content);

            await AssertValidationProblemAsync(
                response,
                expectedField);

            await using var context = Fixture.CreateDbContext();

            Assert.False(await context.MonitoredServices.AnyAsync());
        }

        [Fact]
        public async Task Create_EmptyBody_ReturnsBadRequest()
        {
            using var content = new StringContent(
                string.Empty,
                Encoding.UTF8,
                "application/json");

            using var response = await Client.PostAsync(
                BaseUrl,
                content);

            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);

            Assert.Equal(
                "application/problem+json",
                response.Content.Headers.ContentType?.MediaType);

            var problem = await response.Content
                .ReadFromJsonAsync<ValidationProblemDetails>();

            Assert.NotNull(problem);
            Assert.Equal(400, problem.Status);

            // Для отсутствующего тела запроса ключ ошибки зависит
            // от механизма привязки модели ASP.NET Core
            Assert.NotEmpty(problem.Errors);

            await using var context = Fixture.CreateDbContext();

            Assert.False(await context.MonitoredServices.AnyAsync());
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("123")]
        [InlineData("yes")]
        public async Task Filter_InvalidStatus_ReturnsBadRequest(
            string isEnabled)
        {
            using var response = await Client.GetAsync(
                $"{BaseUrl}?isEnabled={Uri.EscapeDataString(isEnabled)}");

            await AssertValidationProblemAsync(
                response,
                "isEnabled");
        }

        [Theory]
        [InlineData("invalid-id")]
        [InlineData("123")]
        [InlineData("not-a-guid")]
        public async Task GetById_InvalidGuid_ReturnsNotFound(
            string id)
        {
            using var response = await Client.GetAsync(
                $"{BaseUrl}/{id}");

            // Ограничение маршрута {id:guid} исключает вызов
            // контроллера при некорректном идентификаторе
            Assert.Equal(
                HttpStatusCode.NotFound,
                response.StatusCode);

            Assert.Equal(
                "application/problem+json",
                response.Content.Headers.ContentType?.MediaType);

            var problem = await response.Content
                .ReadFromJsonAsync<ProblemDetails>();

            Assert.NotNull(problem);
            Assert.Equal(404, problem.Status);
        }

        [Fact]
        public async Task Create_InvalidJsonPropertyType_ReturnsBadRequest()
        {
            // JSON синтаксически корректен, но тип значения
            // не соответствует контракту входного DTO
            var request = new
            {
                name = "Test API",
                url = "https://example.com",
                checkIntervalSeconds = "invalid"
            };

            using var response = await Client.PostAsJsonAsync(
                BaseUrl,
                request);

            await AssertValidationProblemAsync(
                response,
                "$.checkIntervalSeconds");

            await using var context = Fixture.CreateDbContext();

            Assert.False(await context.MonitoredServices.AnyAsync());
        }

        [Theory]
        [InlineData("name")]
        [InlineData("description")]
        [InlineData("url")]
        [InlineData("checkIntervalSeconds")]
        [InlineData("timeoutSeconds")]
        public async Task Update_InvalidField_PreservesDatabaseState(
            string invalidField)
        {
            // Отключённый сервис позволяет дополнительно проверить,
            // что неудачное обновление не изменяет его активность
            var service = new MonitoredService(
                "Original API",
                "https://original.example.com",
                "Исходное описание",
                60,
                10);

            service.Disable();

            await SeedServicesAsync(service);

            MonitoredServiceDto original;

            // Считываем исходное состояние непосредственно из PostgreSQL,
            // исключая различия точности временных меток .NET и БД
            await using (var context = Fixture.CreateDbContext())
            {
                var persisted = await context.MonitoredServices
                    .AsNoTracking()
                    .SingleAsync(x => x.Id == service.Id);

                original = new MonitoredServiceDto(
                    persisted.Id,
                    persisted.Name,
                    persisted.Description,
                    persisted.Url,
                    persisted.CheckIntervalSeconds,
                    persisted.TimeoutSeconds,
                    persisted.IsEnabled,
                    persisted.CreatedAt,
                    persisted.UpdatedAt);
            }

            // Все остальные свойства содержат новые корректные значения.
            // Это позволяет обнаружить частичное обновление сущности
            var dto = new UpdateMonitoredServiceDto(
                invalidField == "name"
                    ? " "
                    : "Updated API",

                invalidField == "url"
                    ? "ftp://invalid.example.com"
                    : "https://updated.example.com",

                invalidField == "description"
                    ? new string('a', 2001)
                    : "Обновлённое описание",

                invalidField == "checkIntervalSeconds"
                    ? 0
                    : 180,

                invalidField == "timeoutSeconds"
                    ? 0
                    : 20);

            using var response = await Client.PutAsJsonAsync(
                $"{BaseUrl}/{service.Id}",
                dto);

            await AssertValidationProblemAsync(
                response,
                invalidField);

            // Независимый DbContext исключает получение устаревших
            // значений из ChangeTracker предыдущего контекста
            await using var verificationContext =
                Fixture.CreateDbContext();

            var actual = await verificationContext.MonitoredServices
                .AsNoTracking()
                .SingleAsync(x => x.Id == service.Id);

            Assert.Equal(original.Id, actual.Id);
            Assert.Equal(original.Name, actual.Name);
            Assert.Equal(original.Description, actual.Description);
            Assert.Equal(original.Url, actual.Url);

            Assert.Equal(
                original.CheckIntervalSeconds,
                actual.CheckIntervalSeconds);

            Assert.Equal(
                original.TimeoutSeconds,
                actual.TimeoutSeconds);

            Assert.Equal(original.IsEnabled, actual.IsEnabled);
            Assert.Equal(original.CreatedAt, actual.CreatedAt);
            Assert.Equal(original.UpdatedAt, actual.UpdatedAt);

            Assert.Equal(
                1,
                await verificationContext.MonitoredServices.CountAsync());
        }
    }
}
