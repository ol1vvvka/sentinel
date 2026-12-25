using System;
using System.Collections.Generic;
using System.Text;

namespace Sentinel.Application.DTOs.MonitoredServices
{
    // данные для обновления контролируемого сервиса
    public sealed record UpdateMonitoredServiceDto(
        string Name,
        string Url,
        string? Description,
        int CheckIntervalSeconds,
        int TimeoutSeconds);
}
