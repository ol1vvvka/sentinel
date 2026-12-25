using System;
using System.Collections.Generic;
using System.Text;

namespace Sentinel.Application.DTOs.MonitoredServices
{
    // данные для регистрации контролируемого сервиса
    public sealed record CreateMonitoredServiceDto(
       string Name,
       string Url,
       string? Description = null,
       int CheckIntervalSeconds = 60,
       int TimeoutSeconds = 10);
}
