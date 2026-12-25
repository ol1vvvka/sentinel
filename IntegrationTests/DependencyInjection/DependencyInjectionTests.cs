using Microsoft.Extensions.DependencyInjection;
using Sentinel.Application;
using Sentinel.Application.Interfaces.Repositories;
using Sentinel.Application.Interfaces.Services;
using Sentinel.Application.Services;
using Sentinel.Infrastructure;
using Sentinel.Infrastructure.Persistence;
using Sentinel.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Sentinel.IntegrationTests.DependencyInjection
{
    // Проверка регистрации зависимостей и корректности их жизненного цикла.
    public class DependencyInjectionTests
    {
        private const string ConnectionString =
            "Host=localhost;Port=5432;Database=sentinel_tests;" +
            "Username=sentinel_test;Password=sentinel_test_password";

        // cоздаёт DI-контейнер с включённой проверкой зарегистрированных зависимостей.
        private static ServiceProvider CreateServiceProvider()
        {
            var services = new ServiceCollection();

            services.AddApplication();
            services.AddInfrastructure(ConnectionString);

            return services.BuildServiceProvider(
                new ServiceProviderOptions
                {
                    ValidateOnBuild = true,
                    ValidateScopes = true
                });
        }

        [Fact]
        public void DependencyInjection_ApplicationService_IsRegistered()
        {
            using var provider = CreateServiceProvider();
            using var scope = provider.CreateScope();

            var service = scope.ServiceProvider
                .GetRequiredService<IMonitoredServiceService>();

            Assert.IsType<MonitoredServiceService>(service);
        }

        [Fact]
        public void DependencyInjection_Repository_IsRegistered()
        {
            using var provider = CreateServiceProvider();
            using var scope = provider.CreateScope();

            var repository = scope.ServiceProvider
                .GetRequiredService<IMonitoredServiceRepository>();

            Assert.IsType<MonitoredServiceRepository>(repository);
        }

        [Fact]
        public void DependencyInjection_DbContext_IsRegistered()
        {
            using var provider = CreateServiceProvider();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<SentinelDbContext>();

            Assert.NotNull(context);
        }

        [Fact]
        public void DependencyInjection_SameScope_ReturnsSameInstances()
        {
            using var provider = CreateServiceProvider();
            using var scope = provider.CreateScope();

            var services = scope.ServiceProvider;

            // Application Service.
            Assert.Same(
                services.GetRequiredService<IMonitoredServiceService>(),
                services.GetRequiredService<IMonitoredServiceService>());

            // Repository.
            Assert.Same(
                services.GetRequiredService<IMonitoredServiceRepository>(),
                services.GetRequiredService<IMonitoredServiceRepository>());

            // DbContext.
            Assert.Same(
                services.GetRequiredService<SentinelDbContext>(),
                services.GetRequiredService<SentinelDbContext>());
        }

        [Fact]
        public void DependencyInjection_DifferentScopes_ReturnDifferentInstances()
        {
            using var provider = CreateServiceProvider();

            using var firstScope = provider.CreateScope();
            using var secondScope = provider.CreateScope();

            var first = firstScope.ServiceProvider;
            var second = secondScope.ServiceProvider;

            Assert.NotSame(
                first.GetRequiredService<IMonitoredServiceService>(),
                second.GetRequiredService<IMonitoredServiceService>());

            Assert.NotSame(
                first.GetRequiredService<IMonitoredServiceRepository>(),
                second.GetRequiredService<IMonitoredServiceRepository>());

            Assert.NotSame(
                first.GetRequiredService<SentinelDbContext>(),
                second.GetRequiredService<SentinelDbContext>());
        }

        [Fact]
        public void DependencyInjection_ScopedServiceFromRoot_ThrowsException()
        {
            using var provider = CreateServiceProvider();

            Assert.Throws<InvalidOperationException>(() =>
                provider.GetRequiredService<IMonitoredServiceService>());
        }
    }
}