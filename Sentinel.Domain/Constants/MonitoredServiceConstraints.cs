using System;
using System.Collections.Generic;
using System.Text;

namespace Sentinel.Domain.Constants
{
    //ограничение параметров контролируемого сервиса
    public static class MonitoredServiceConstraints
    {
        public const int MaxNameLength = 200;
        public const int MaxDescriptionLength = 2000;
        public const int MaxUrlLength = 2048;
    }
}
