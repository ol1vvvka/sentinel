using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sentinel.Application.Interfaces.Repositories;
using Sentinel.Infrastructure.Persistence;
using Sentinel.Infrastructure.Persistence.Repositories;

namespace Sentinel.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            string connectionString)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(
                connectionString);

            // регистрация контекста базы данных PostgreSQL.
            services.AddDbContext<SentinelDbContext>(options =>
            {
                options.UseNpgsql(connectionString);
            });

            // регистрация репозитория контролируемых сервисов.
            services.AddScoped<
                IMonitoredServiceRepository,
                MonitoredServiceRepository>();

            return services;
        }
    }
}