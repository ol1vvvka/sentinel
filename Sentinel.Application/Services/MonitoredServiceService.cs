using Sentinel.Application.DTOs.MonitoredServices;
using Sentinel.Application.Interfaces.Repositories;
using Sentinel.Application.Interfaces.Services;
using Sentinel.Application.Mappings;

namespace Sentinel.Application.Services
{
    // прикладной сервис управления контролируемыми сервисами. координирует бизнес-операции и сохранение данных.
    public sealed class MonitoredServiceService
        : IMonitoredServiceService
    {
        private readonly IMonitoredServiceRepository _repository;

        public MonitoredServiceService(
            IMonitoredServiceRepository repository)
        {
            ArgumentNullException.ThrowIfNull(repository);

            _repository = repository;
        }


        // получение сервиса по идентификатору.
        public async Task<MonitoredServiceDto?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var service = await _repository.GetByIdAsync(
                id,
                cancellationToken);

            return service?.ToDto();
        }


        // получение списка всех контролируемых сервисов.
        public async Task<IReadOnlyList<MonitoredServiceDto>> GetAllAsync(
            CancellationToken cancellationToken = default)
        {
            var services = await _repository.GetAllAsync(
                cancellationToken);

            return services
                .Select(service => service.ToDto())
                .ToArray();
        }


        // поиск и фильтрация контролируемых сервисов.
        public async Task<IReadOnlyList<MonitoredServiceDto>> SearchAsync(
            string? searchTerm = null,
            bool? isEnabled = null,
            CancellationToken cancellationToken = default)
        {
            var services = await _repository.SearchAsync(
                searchTerm,
                isEnabled,
                cancellationToken);

            return services
                .Select(service => service.ToDto())
                .ToArray();
        }


        // регистрация нового контролируемого сервиса.
        public async Task<MonitoredServiceDto> CreateAsync(
            CreateMonitoredServiceDto dto,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(dto);

            var service = dto.ToEntity();

            await _repository.AddAsync(
                service,
                cancellationToken);

            await _repository.SaveChangesAsync(
                cancellationToken);

            return service.ToDto();
        }

        // обновление существующего сервиса.
        public async Task<MonitoredServiceDto?> UpdateAsync(
            Guid id,
            UpdateMonitoredServiceDto dto,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(dto);

            var service = await _repository.GetByIdAsync(
                id,
                cancellationToken);

            if (service is null)
                return null;

            dto.ApplyTo(service);

            _repository.Update(service);

            await _repository.SaveChangesAsync(
                cancellationToken);

            return service.ToDto();
        }

        // удаление контролируемого сервиса.
        public async Task<bool> DeleteAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var service = await _repository.GetByIdAsync(
                id,
                cancellationToken);

            if (service is null)
                return false;

            _repository.Delete(service);

            await _repository.SaveChangesAsync(
                cancellationToken);

            return true;
        }

        // включение мониторинга сервиса.
        public async Task<MonitoredServiceDto?> EnableAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var service = await _repository.GetByIdAsync(
                id,
                cancellationToken);

            if (service is null)
                return null;

            service.Enable();

            _repository.Update(service);

            await _repository.SaveChangesAsync(
                cancellationToken);

            return service.ToDto();
        }

        // отключение мониторинга сервиса.
        public async Task<MonitoredServiceDto?> DisableAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var service = await _repository.GetByIdAsync(
                id,
                cancellationToken);

            if (service is null)
                return null;

            service.Disable();

            _repository.Update(service);

            await _repository.SaveChangesAsync(
                cancellationToken);

            return service.ToDto();
        }
    }
}