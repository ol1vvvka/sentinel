using System;
using System.Collections.Generic;
using System.Text;

namespace Sentinel.Application.DTOs.MonitoredServices
{
    // информация о контролируемом сервисе
    public sealed record MonitoredServiceDto (
        Guid Id,
        string Name,
        string? Description, 
        string Url,
        int CheckIntervalSeconds,
        int TimeoutSeconds,
        bool IsEnabled,
        DateTimeOffset CreatedAt,
        DateTimeOffset? UpdatedAt);
}
