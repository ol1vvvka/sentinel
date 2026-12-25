using Sentinel.Domain.Entities;

namespace Sentinel.Application.Interfaces.Repositories
{
    public interface IMonitoredServiceRepository
    {
        // получение сервиса по идентификатору.
        Task<MonitoredService?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default);

        // получение списка всех сервисов.
        Task<IReadOnlyList<MonitoredService>> GetAllAsync(
            CancellationToken cancellationToken = default);

        // поиск и фильтрация сервисов.
        Task<IReadOnlyList<MonitoredService>> SearchAsync(
            string? searchTerm = null,
            bool? isEnabled = null,
            CancellationToken cancellationToken = default);

        // проверка существования сервиса.
        Task<bool> ExistsAsync(
            Guid id,
            CancellationToken cancellationToken = default);

        // добавление нового сервиса.
        Task AddAsync(
            MonitoredService service,
            CancellationToken cancellationToken = default);

        // обновление существующего сервиса.
        void Update(MonitoredService service);

        // удаление сервиса.
        void Delete(MonitoredService service);

        // сохранение накопленных изменений.
        Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default);
    }
}