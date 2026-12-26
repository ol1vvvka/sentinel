using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sentinel.Application.DTOs.MonitoredServices;
using Sentinel.Application.Interfaces.Services;
using Sentinel.IntegrationTests.Fixtures;
using Xunit;
using Sentinel.Domain.Exceptions;

namespace Sentinel.IntegrationTests.Api
{
    public sealed class GlobalExceptionHandlerTests
        : IClassFixture<PostgreSqlFixture>
    {
        private readonly PostgreSqlFixture _fixture;

        private const string ExceptionMessage =
            "Simulated internal service failure.";

        public GlobalExceptionHandlerTests(
            PostgreSqlFixture fixture)
        {
            ArgumentNullException.ThrowIfNull(fixture);
            _fixture = fixture;
        }

        [Fact]
        public async Task GetAll_InternalException_ReturnsSafeProblemDetails()
        {
            await using var factory =
                new SentinelWebApplicationFactory(_fixture);

            // Подменяем зависимость только в тестовом хосте.
            // Основной API продолжает использовать штатную
            // реализацию прикладного сервиса.
            await using var faultFactory =
                factory.WithWebHostBuilder(builder =>
                {
                    builder.ConfigureTestServices(services =>
                    {
                        services.RemoveAll<IMonitoredServiceService>();

                        services.AddScoped<IMonitoredServiceService>(
                            _ => new FaultingMonitoredService());
                    });
                });

            using var client = faultFactory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    BaseAddress = new Uri("https://localhost"),
                    AllowAutoRedirect = false
                });

            using var response = await client.GetAsync(
                "/api/services");

            Assert.Equal(
                HttpStatusCode.InternalServerError,
                response.StatusCode);

            Assert.Equal(
                "application/problem+json",
                response.Content.Headers.ContentType?.MediaType);

            var body = await response.Content.ReadAsStringAsync();

            var problem = await response.Content
                .ReadFromJsonAsync<ProblemDetails>();

            Assert.NotNull(problem);
            Assert.Equal(500, problem.Status);
            Assert.Equal("Внутренняя ошибка сервера", problem.Title);
            Assert.Equal(
                "При обработке запроса произошла ошибка.",
                problem.Detail);

            Assert.Equal("/api/services", problem.Instance);

            Assert.True(
                problem.Extensions.ContainsKey("traceId"));

            // Внутренние диагностические сведения должны
            // оставаться на сервере, а не передаваться клиенту.
            Assert.DoesNotContain(ExceptionMessage, body);
            Assert.DoesNotContain("InvalidOperationException", body);
            Assert.DoesNotContain("stackTrace", body);
            Assert.DoesNotContain(
                nameof(FaultingMonitoredService),
                body);
        }

        private sealed class FaultingMonitoredService
            : IMonitoredServiceService
        {
            private readonly Exception _exception;

            public FaultingMonitoredService(Exception? exception = null)
            {
                // По умолчанию сохраняем сценарий внутренней ошибки,
                // чтобы не нарушить существующий тест HTTP 500
                _exception = exception
                    ?? new InvalidOperationException(ExceptionMessage);
            }

            public Task<IReadOnlyList<MonitoredServiceDto>> GetAllAsync(
                CancellationToken cancellationToken = default)
                => throw _exception;

            public Task<IReadOnlyList<MonitoredServiceDto>> SearchAsync(
                string? searchTerm = null,
                bool? isEnabled = null,
                CancellationToken cancellationToken = default)
                => throw _exception;

            public Task<MonitoredServiceDto?> GetByIdAsync(
                Guid id,
                CancellationToken cancellationToken = default)
                => throw new NotSupportedException();

            public Task<MonitoredServiceDto> CreateAsync(
                CreateMonitoredServiceDto dto,
                CancellationToken cancellationToken = default)
                => throw new NotSupportedException();

            public Task<MonitoredServiceDto?> UpdateAsync(
                Guid id,
                UpdateMonitoredServiceDto dto,
                CancellationToken cancellationToken = default)
                => throw new NotSupportedException();

            public Task<bool> DeleteAsync(
                Guid id,
                CancellationToken cancellationToken = default)
                => throw new NotSupportedException();

            public Task<MonitoredServiceDto?> EnableAsync(
                Guid id,
                CancellationToken cancellationToken = default)
                => throw new NotSupportedException();

            public Task<MonitoredServiceDto?> DisableAsync(
                Guid id,
                CancellationToken cancellationToken = default)
                => throw new NotSupportedException();
        }

        // проверка резервного ключа ошибки при отсутствии имени параметра
        [Fact]
        public async Task GetAll_ValidationExceptionWithoutParamName_ReturnsRequestError()
        {
            const string validationMessage =
                "Тестовая ошибка доменной валидации.";

            await using var factory =
                new SentinelWebApplicationFactory(_fixture);

            await using var faultFactory =
                factory.WithWebHostBuilder(builder =>
                {
                    builder.ConfigureTestServices(services =>
                    {
                        services.RemoveAll<IMonitoredServiceService>();

                        services.AddScoped<IMonitoredServiceService>(
                            _ => new FaultingMonitoredService(
                                new DomainValidationException(
                                    validationMessage)));
                    });
                });

            using var client = faultFactory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    BaseAddress = new Uri("https://localhost"),
                    AllowAutoRedirect = false
                });

            using var response = await client.GetAsync(
                "/api/services");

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
            Assert.Equal("Ошибка валидации", problem.Title);
            Assert.Equal("/api/services", problem.Instance);

            Assert.True(
                problem.Errors.TryGetValue("request", out var errors));

            Assert.NotNull(errors);
            Assert.Equal(validationMessage, Assert.Single(errors));
            Assert.Single(problem.Errors);

            Assert.True(
                problem.Extensions.ContainsKey("traceId"));
        }
    }
}
