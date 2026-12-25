using Sentinel.Application.DTOs.MonitoredServices;

namespace Sentinel.Application.Interfaces.Services
{
    // контракт прикладного сервиса управления контролируемыми сервисами
    public interface IMonitoredServiceService
    {

        // получение сервиса по идентификатору

        Task<MonitoredServiceDto?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default);


        // получение списка всех сервисов

        Task<IReadOnlyList<MonitoredServiceDto>> GetAllAsync(
            CancellationToken cancellationToken = default);


        // поиск и фильтрация 

        Task<IReadOnlyList<MonitoredServiceDto>> SearchAsync(
            string? searchTerm = null,
            bool? isEnabled = null,
            CancellationToken cancellationToken = default);


        // регистрация 

        Task<MonitoredServiceDto> CreateAsync(
            CreateMonitoredServiceDto dto,
            CancellationToken cancellationToken = default);


        // обновление

        Task<MonitoredServiceDto?> UpdateAsync(
            Guid id,
            UpdateMonitoredServiceDto dto,
            CancellationToken cancellationToken = default);


        // удаление 

        Task<bool> DeleteAsync(
            Guid id,
            CancellationToken cancellationToken = default);


        // включение 

        Task<MonitoredServiceDto?> EnableAsync(
            Guid id,
            CancellationToken cancellationToken = default);


        // отключение 

        Task<MonitoredServiceDto?> DisableAsync(
            Guid id,
            CancellationToken cancellationToken = default);
    }
}