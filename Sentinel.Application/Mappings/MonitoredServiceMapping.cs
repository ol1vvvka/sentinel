using Sentinel.Application.DTOs.MonitoredServices;
using Sentinel.Domain.Entities;

namespace Sentinel.Application.Mappings
{
    // преобразование доменной сущности контролируемого
    // сервиса и объектов передачи данных.
    public static class MonitoredServiceMapping
    {
        // Преобразует доменную сущность в DTO для клиента.
        public static MonitoredServiceDto ToDto(
            this MonitoredService service)
        {
            ArgumentNullException.ThrowIfNull(service);

            return new MonitoredServiceDto(
                service.Id,
                service.Name,
                service.Description,
                service.Url,
                service.CheckIntervalSeconds,
                service.TimeoutSeconds,
                service.IsEnabled,
                service.CreatedAt,
                service.UpdatedAt);
        }

        // Создаёт доменную сущность из входного DTO.
        // Валидация выполняется конструктором сущности.
        public static MonitoredService ToEntity(
            this CreateMonitoredServiceDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            return new MonitoredService(
                dto.Name,
                dto.Url,
                dto.Description,
                dto.CheckIntervalSeconds,
                dto.TimeoutSeconds);
        }

        // применяет изменения к существующей сущности
        // с сохранением её бизнес-правил.
        public static void ApplyTo(
            this UpdateMonitoredServiceDto dto,
            MonitoredService service)
        {
            ArgumentNullException.ThrowIfNull(dto);
            ArgumentNullException.ThrowIfNull(service);

            service.Update(
                dto.Name,
                dto.Url,
                dto.Description,
                dto.CheckIntervalSeconds,
                dto.TimeoutSeconds);
        }
    }
}