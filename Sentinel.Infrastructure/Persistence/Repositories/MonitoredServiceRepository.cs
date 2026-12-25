using Microsoft.EntityFrameworkCore;
using Sentinel.Application.Interfaces.Repositories;
using Sentinel.Domain.Entities;

namespace Sentinel.Infrastructure.Persistence.Repositories
{
    public class MonitoredServiceRepository
        : IMonitoredServiceRepository
    {
        private readonly SentinelDbContext _context;

        public MonitoredServiceRepository(
            SentinelDbContext context)
        {
            _context = context;
        }

        // получение сервиса с отслеживанием изменений.
        public async Task<MonitoredService?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return await _context.MonitoredServices
                .FirstOrDefaultAsync(
                    service => service.Id == id,
                    cancellationToken);
        }

        // получение списка сервисов без отслеживания изменений.
        public async Task<IReadOnlyList<MonitoredService>> GetAllAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.MonitoredServices
                .AsNoTracking()
                .OrderBy(service => service.Name)
                .ThenBy(service => service.Id)
                .ToListAsync(cancellationToken);
        }

        // поиск по названию и URL с фильтрацией активности.
        public async Task<IReadOnlyList<MonitoredService>> SearchAsync(
            string? searchTerm = null,
            bool? isEnabled = null,
            CancellationToken cancellationToken = default)
        {
            var query = _context.MonitoredServices
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var escapedTerm = searchTerm.Trim()
                    .Replace("\\", "\\\\")
                    .Replace("%", "\\%")
                    .Replace("_", "\\_");

                var pattern = $"%{escapedTerm}%";

                query = query.Where(service =>
                    EF.Functions.ILike(
                        service.Name, pattern, "\\") ||
                    EF.Functions.ILike(
                        service.Url, pattern, "\\"));
            }

            if (isEnabled.HasValue)
            {
                query = query.Where(service =>
                    service.IsEnabled == isEnabled.Value);
            }

            return await query
                .OrderBy(service => service.Name)
                .ThenBy(service => service.Id)
                .ToListAsync(cancellationToken);
        }

        // проверка существования сервиса без его загрузки.
        public async Task<bool> ExistsAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return await _context.MonitoredServices
                .AnyAsync(
                    service => service.Id == id,
                    cancellationToken);
        }

        // добавление новой сущности в контекст.
        public async Task AddAsync(
            MonitoredService service,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(service);

            await _context.MonitoredServices
                .AddAsync(service, cancellationToken);
        }

        // регистрация изменений отсоединённой сущности.
        public void Update(MonitoredService service)
        {
            ArgumentNullException.ThrowIfNull(service);

            if (_context.Entry(service).State ==
                EntityState.Detached)
            {
                _context.MonitoredServices.Update(service);
            }
        }

        // пометка сущности для последующего удаления.
        public void Delete(MonitoredService service)
        {
            ArgumentNullException.ThrowIfNull(service);

            _context.MonitoredServices.Remove(service);
        }

        // сохранение накопленных изменений в PostgreSQL.
        public async Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.SaveChangesAsync(
                cancellationToken);
        }
    }
}