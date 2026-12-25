using Microsoft.Extensions.DependencyInjection;
using Sentinel.Application.Interfaces.Services;
using Sentinel.Application.Services;

namespace Sentinel.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(
            this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddScoped<
                IMonitoredServiceService,
                MonitoredServiceService>();

            return services;
        }
    }
}