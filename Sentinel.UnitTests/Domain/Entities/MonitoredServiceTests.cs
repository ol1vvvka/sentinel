using System;
using System.Collections.Generic;
using System.Text;
using Sentinel.Domain.Exceptions;

using Sentinel.Domain.Entities;
using Xunit;
using Sentinel.Domain.Constants;

namespace Sentinel.UnitTests.Domain.Entities
{
    public class MonitoredServiceTests
    {
        [Fact]
        public void Constructor_ValidParameters_CreatesService() 
        {
            var name = "Test API";
            var url = "https://example.com/";

            var service = new MonitoredService(name, url);

            Assert.Equal(name, service.Name); 
            Assert.Equal(url, service.Url);
            Assert.NotEqual(Guid.Empty, service.Id); 
            Assert.True(service.IsEnabled); 
            Assert.Equal(60, service.CheckIntervalSeconds); 
            Assert.Equal(10, service.TimeoutSeconds); 
            Assert.Null(service.Description);
            Assert.Null(service.UpdatedAt);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Constructor_InvalidName_ThrowsArgumentException(string? name)
        {
            var url = "https://example.com/";

            var exception = Assert.Throws<DomainValidationException>(() =>
                new MonitoredService(name!, url));

            Assert.Equal("name", exception.ParamName);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("example.com")]
        [InlineData("ftp://example.com")]
        [InlineData("/api/services")]
        public void Constructor_InvalidUrl_ThrowsArgumentException(string? url)
        {
            var name = "Test API";

            var exception = Assert.Throws<DomainValidationException>(() =>
                new MonitoredService(name, url!));

            Assert.Equal("url", exception.ParamName);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(int.MinValue)]
        public void Constructor_InvalidCheckInterval_ThrowsArgumentOutOfRangeException(
            int checkIntervalSeconds)
        {
            var name = "Test API";
            var url = "https://example.com/";

            var exception = Assert.Throws<DomainValidationException>(() =>
                new MonitoredService(
                    name,
                    url,
                    checkIntervalSeconds: checkIntervalSeconds));

            Assert.Equal("checkIntervalSeconds", exception.ParamName);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(int.MinValue)]
        public void Constructor_InvalidTimeout_ThrowsArgumentOutOfRangeException(
            int timeoutSeconds)
        {
            var name = "Test API";
            var url = "https://example.com/";

            var exception = Assert.Throws<DomainValidationException>(() =>
                new MonitoredService(
                    name,
                    url,
                    timeoutSeconds: timeoutSeconds));

            Assert.Equal("timeoutSeconds", exception.ParamName);
        }

        [Fact]
        public void Disable_EnabledService_DisablesMonitoring()
        {
            var service = new MonitoredService(
                "Test API",
                "https://example.com/");

            service.Disable();

            Assert.False(service.IsEnabled);
            Assert.NotNull(service.UpdatedAt);
        }

        [Fact]
        public void Enable_DisabledService_EnablesMonitoring()
        {
            var service = new MonitoredService(
                "Test API",
                "https://example.com/");

            service.Disable();

            service.Enable();

            Assert.True(service.IsEnabled);
            Assert.NotNull(service.UpdatedAt);
        }

        [Fact]
        public void Disable_AlreadyDisabledService_DoesNotChangeState()
        {
            var service = new MonitoredService(
                "Test API",
                "https://example.com/");

            service.Disable();

            var updatedAt = service.UpdatedAt;

            service.Disable();

            Assert.False(service.IsEnabled);
            Assert.Equal(updatedAt, service.UpdatedAt);
        }

        [Fact]
        public void Enable_AlreadyEnabledService_DoesNotChangeState()
        {
            var service = new MonitoredService(
                "Test API",
                "https://example.com/");

            service.Enable();

            Assert.True(service.IsEnabled);
            Assert.Null(service.UpdatedAt);
        }

        [Fact]
        public void Update_ValidParameters_UpdatesService()
        {
            var service = new MonitoredService(
                "Test API",
                "https://example.com/");

            service.Update(
                "Updated API",
                "https://updated.example.com/",
                "Updated description",
                120,
                20);

            Assert.Equal("Updated API", service.Name);
            Assert.Equal("https://updated.example.com/", service.Url);
            Assert.Equal("Updated description", service.Description);
            Assert.Equal(120, service.CheckIntervalSeconds);
            Assert.Equal(20, service.TimeoutSeconds);
            Assert.NotNull(service.UpdatedAt);
        }

        [Fact]
        public void Update_ValidParameters_PreservesIdentityAndState()
        {
            var service = new MonitoredService(
                "Test API",
                "https://example.com/");

            service.Disable();

            var id = service.Id;
            var createdAt = service.CreatedAt;
            var isEnabled = service.IsEnabled;

            service.Update(
                "Updated API",
                "https://updated.example.com/",
                "Updated description",
                120,
                20);

            Assert.Equal(id, service.Id);
            Assert.Equal(createdAt, service.CreatedAt);
            Assert.Equal(isEnabled, service.IsEnabled);
        }

        [Fact]
        public void Update_SameParameters_DoesNotChangeState()
        {
            var service = new MonitoredService(
                "Test API",
                "https://example.com/");

            var updatedAt = service.UpdatedAt;

            service.Update(
                service.Name,
                service.Url,
                service.Description,
                service.CheckIntervalSeconds,
                service.TimeoutSeconds);

            Assert.Equal(updatedAt, service.UpdatedAt);
        }

        [Fact]
        public void Update_InvalidParameters_PreservesOriginalState()
        {
            var service = new MonitoredService(
                "Test API",
                "https://example.com/",
                "Original description",
                60,
                10);

            var originalName = service.Name;
            var originalUrl = service.Url;
            var originalDescription = service.Description;
            var originalInterval = service.CheckIntervalSeconds;
            var originalTimeout = service.TimeoutSeconds;
            var originalUpdatedAt = service.UpdatedAt;
            var originalId = service.Id;
            var originalCreatedAt = service.CreatedAt;
            var originalIsEnabled = service.IsEnabled;

            var exception = Assert.Throws<DomainValidationException>(() =>
                service.Update(
                    "Updated API",
                    "https://updated.example.com/",
                    "Updated description",
                    120,
                    -1));

            Assert.Equal("timeoutSeconds", exception.ParamName);

            Assert.Equal(originalName, service.Name);
            Assert.Equal(originalUrl, service.Url);
            Assert.Equal(originalDescription, service.Description);
            Assert.Equal(originalInterval, service.CheckIntervalSeconds);
            Assert.Equal(originalTimeout, service.TimeoutSeconds);
            Assert.Equal(originalUpdatedAt, service.UpdatedAt);
            Assert.Equal(originalId, service.Id);
            Assert.Equal(originalCreatedAt, service.CreatedAt);
            Assert.Equal(originalIsEnabled, service.IsEnabled);
        }

        [Fact]
        public void Constructor_MultipleServices_GeneratesUniqueIds()
        {
            var firstService = new MonitoredService(
                "Test API",
                "https://example.com/");

            var secondService = new MonitoredService(
                "Test API",
                "https://example.com/");

            Assert.NotEqual(Guid.Empty, firstService.Id);
            Assert.NotEqual(Guid.Empty, secondService.Id);
            Assert.NotEqual(firstService.Id, secondService.Id);
        }

        [Fact]
        public void Constructor_CreatesServiceWithUtcTimestamp()
        {
            var before = DateTimeOffset.UtcNow;

            var service = new MonitoredService(
                "Test API",
                "https://example.com/");

            var after = DateTimeOffset.UtcNow;

            Assert.InRange(service.CreatedAt, before, after);
            Assert.Equal(TimeSpan.Zero, service.CreatedAt.Offset);
        }

        [Fact]
        public void Constructor_ValidParameters_NormalizesInput()
        {
            var service = new MonitoredService(
                "  Test API  ",
                "https://EXAMPLE.COM",
                "  Test description  ");

            Assert.Equal("Test API", service.Name);
            Assert.Equal("https://example.com/", service.Url);
            Assert.Equal("Test description", service.Description);
        }

        [Fact]
        public void Update_ValidParameters_NormalizesInput()
        {
            var service = new MonitoredService(
                "Test API",
                "https://example.com/");

            service.Update(
                "  Updated API  ",
                "https://UPDATED.EXAMPLE.COM",
                "  Updated description  ",
                120,
                20);

            Assert.Equal("Updated API", service.Name);
            Assert.Equal("https://updated.example.com/", service.Url);
            Assert.Equal("Updated description", service.Description);
        }

        [Fact]
        public void Constructor_MinimumValidParameters_CreatesService()
        {
            var service = new MonitoredService(
                "A",
                "http://example.com/",
                checkIntervalSeconds: 1,
                timeoutSeconds: 1);

            Assert.Equal("A", service.Name);
            Assert.Equal("http://example.com/", service.Url);
            Assert.Equal(1, service.CheckIntervalSeconds);
            Assert.Equal(1, service.TimeoutSeconds);
        }

        [Theory]
        [InlineData(MonitoredServiceConstraints.MaxNameLength - 1)]
        [InlineData(MonitoredServiceConstraints.MaxNameLength)]
        public void Constructor_ValidNameLength_CreatesService(int length)
        {
            var name = new string('A', length);

            var service = new MonitoredService(
                name,
                "https://example.com");

            Assert.Equal(name, service.Name);
        }

        [Fact]
        public void Constructor_NameExceedsMaxLength_ThrowsException()
        {
            var name = new string(
                'A',
                MonitoredServiceConstraints.MaxNameLength + 1);

            var exception = Assert.Throws<DomainValidationException>(() =>
                new MonitoredService(name, "https://example.com"));

            Assert.Equal("name", exception.ParamName);
        }

        [Theory]
        [InlineData(MonitoredServiceConstraints.MaxDescriptionLength - 1)]
        [InlineData(MonitoredServiceConstraints.MaxDescriptionLength)]
        public void Constructor_ValidDescriptionLength_CreatesService(int length)
        {
            var description = new string('A', length);

            var service = new MonitoredService(
                "Sentinel API",
                "https://example.com",
                description);

            Assert.Equal(description, service.Description);
        }

        [Fact]
        public void Constructor_DescriptionExceedsMaxLength_ThrowsException()
        {
            var description = new string(
                'A',
                MonitoredServiceConstraints.MaxDescriptionLength + 1);

            var exception = Assert.Throws<DomainValidationException>(() =>
                new MonitoredService(
                    "Sentinel API",
                    "https://example.com",
                    description));

            Assert.Equal("description", exception.ParamName);
        }

        [Theory]
        [InlineData(MonitoredServiceConstraints.MaxUrlLength - 1)]
        [InlineData(MonitoredServiceConstraints.MaxUrlLength)]
        public void Constructor_ValidUrlLength_CreatesService(int length)
        {
            const string prefix = "https://example.com/";

            var url = prefix + new string(
                'a',
                length - prefix.Length);

            var service = new MonitoredService("Sentinel API", url);

            Assert.Equal(url, service.Url);
        }

        [Fact]
        public void Constructor_UrlExceedsMaxLength_ThrowsException()
        {
            const string prefix = "https://example.com/";

            var url = prefix + new string(
                'a',
                MonitoredServiceConstraints.MaxUrlLength + 1 - prefix.Length);

            var exception = Assert.Throws<DomainValidationException>(() =>
                new MonitoredService("Sentinel API", url));

            Assert.Equal("url", exception.ParamName);
        }

        [Theory]
        [InlineData("name")]
        [InlineData("description")]
        [InlineData("url")]
        public void Update_ValueExceedsMaxLength_PreservesOriginalState(
    string invalidProperty)
        {
            var service = new MonitoredService(
                "Original API",
                "https://example.com/original",
                "Original description",
                60,
                10);

            var originalId = service.Id;
            var originalCreatedAt = service.CreatedAt;

            var name = "Updated API";
            var description = "Updated description";
            var url = "https://example.com/updated";

            // подготавливаем невалидное значение выбранного параметра.
            switch (invalidProperty)
            {
                case "name":
                    name = new string(
                        'A',
                        MonitoredServiceConstraints.MaxNameLength + 1);
                    break;

                case "description":
                    description = new string(
                        'A',
                        MonitoredServiceConstraints.MaxDescriptionLength + 1);
                    break;

                case "url":
                    const string prefix = "https://example.com/";

                    url = prefix + new string(
                        'a',
                        MonitoredServiceConstraints.MaxUrlLength
                        + 1 - prefix.Length);
                    break;
            }

            var exception = Assert.Throws<DomainValidationException>(() =>
                service.Update(name, url, description, 120, 20));

            Assert.Equal(invalidProperty, exception.ParamName);

            Assert.Equal(originalId, service.Id);
            Assert.Equal("Original API", service.Name);
            Assert.Equal("https://example.com/original", service.Url);
            Assert.Equal("Original description", service.Description);
            Assert.Equal(60, service.CheckIntervalSeconds);
            Assert.Equal(10, service.TimeoutSeconds);
            Assert.Equal(originalCreatedAt, service.CreatedAt);
            Assert.True(service.IsEnabled);
            Assert.Null(service.UpdatedAt);
        }

        [Fact]
        public void Constructor_MaxLengthWithWhitespace_NormalizesInput()
        {
            var name = new string(
                'A',
                MonitoredServiceConstraints.MaxNameLength);

            var description = new string(
                'B',
                MonitoredServiceConstraints.MaxDescriptionLength);

            var service = new MonitoredService(
                $"  {name}  ",
                "https://example.com",
                $"  {description}  ");

            Assert.Equal(name, service.Name);
            Assert.Equal(description, service.Description);

            Assert.Equal(
                MonitoredServiceConstraints.MaxNameLength,
                service.Name.Length);

            Assert.Equal(
                MonitoredServiceConstraints.MaxDescriptionLength,
                service.Description!.Length);
        }

        [Fact]
        public void Constructor_UrlExceedsMaxLengthAfterNormalization_ThrowsException()
        {
            const string prefix = "https://example.com/";

            var url = prefix + new string(
                'a',
                MonitoredServiceConstraints.MaxUrlLength
                - prefix.Length - 2) + " b";

            Assert.Equal(
                MonitoredServiceConstraints.MaxUrlLength,
                url.Length);

            var exception = Assert.Throws<DomainValidationException>(() =>
                new MonitoredService("Sentinel API", url));

            Assert.Equal("url", exception.ParamName);
        }


    }
}
