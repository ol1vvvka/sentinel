using Sentinel.Domain.Constants;

namespace Sentinel.Domain.Entities
{
    public class MonitoredService
    {
        public Guid Id { get; private set; } = Guid.NewGuid();
        public string Name { get; private set; }
        public string? Description { get; private set; }
        public string Url { get; private set; }

        public int CheckIntervalSeconds { get; private set; }
        public int TimeoutSeconds { get; private set; }
        public bool IsEnabled { get; private set; } = true;

        public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? UpdatedAt { get; private set; }

        public MonitoredService(
            string name,
            string url,
            string? description = null,
            int checkIntervalSeconds = 60,
            int timeoutSeconds = 10)
        {
            // Валидация и инициализация параметров сервиса.
            Name = ValidateName(name);
            Url = ValidateUrl(url);
            Description = ValidateDescription(description);
            CheckIntervalSeconds = ValidateCheckInterval(checkIntervalSeconds);
            TimeoutSeconds = ValidateTimeout(timeoutSeconds);
        }

        public void Enable()
        {
            if (IsEnabled)
                return;

            IsEnabled = true;
            UpdatedAt = DateTimeOffset.UtcNow;
        }

        public void Disable()
        {
            if (!IsEnabled)
                return;

            IsEnabled = false;
            UpdatedAt = DateTimeOffset.UtcNow;
        }

        public void Update(
            string name,
            string url,
            string? description,
            int checkIntervalSeconds,
            int timeoutSeconds)
        {
            var validatedName = ValidateName(name);
            var validatedUrl = ValidateUrl(url);
            var validatedDescription = ValidateDescription(description);
            var validatedInterval = ValidateCheckInterval(checkIntervalSeconds);
            var validatedTimeout = ValidateTimeout(timeoutSeconds);

            if (Name == validatedName &&
                Url == validatedUrl &&
                Description == validatedDescription &&
                CheckIntervalSeconds == validatedInterval &&
                TimeoutSeconds == validatedTimeout)
            {
                return;
            }

            Name = validatedName;
            Url = validatedUrl;
            Description = validatedDescription;
            CheckIntervalSeconds = validatedInterval;
            TimeoutSeconds = validatedTimeout;

            UpdatedAt = DateTimeOffset.UtcNow;
        }

        private static string ValidateName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException(
                    "Название сервиса не может быть пустым.",
                    nameof(name));

            var normalizedName = name.Trim();

            if (normalizedName.Length > MonitoredServiceConstraints.MaxNameLength)
                throw new ArgumentException(
                    $"Название сервиса не может превышать {MonitoredServiceConstraints.MaxNameLength} символов.",
                    nameof(name));

            return normalizedName;
        }

        private static string? ValidateDescription(string? description)
        {
            var normalizedDescription = description?.Trim();

            if (normalizedDescription is not null &&
                normalizedDescription.Length > MonitoredServiceConstraints.MaxDescriptionLength)
            {
                throw new ArgumentException(
                    $"Описание сервиса не может превышать {MonitoredServiceConstraints.MaxDescriptionLength} символов.",
                    nameof(description));
            }

            return normalizedDescription;
        }

        private static string ValidateUrl(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp &&
                 uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException(
                    "Необходимо указать корректный HTTP или HTTPS URL.",
                    nameof(url));
            }

            var normalizedUrl = uri.AbsoluteUri;

            if (normalizedUrl.Length > MonitoredServiceConstraints.MaxUrlLength)
                throw new ArgumentException(
                    $"URL сервиса не может превышать {MonitoredServiceConstraints.MaxUrlLength} символов.",
                    nameof(url));

            return normalizedUrl;
        }

        private static int ValidateCheckInterval(int checkIntervalSeconds)
        {
            if (checkIntervalSeconds <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(checkIntervalSeconds),
                    checkIntervalSeconds,
                    "Интервал проверки должен быть больше нуля.");
            }

            return checkIntervalSeconds;
        }

        private static int ValidateTimeout(int timeoutSeconds)
        {
            if (timeoutSeconds <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(timeoutSeconds),
                    timeoutSeconds,
                    "Таймаут должен быть больше нуля.");
            }

            return timeoutSeconds;
        }
    }
}