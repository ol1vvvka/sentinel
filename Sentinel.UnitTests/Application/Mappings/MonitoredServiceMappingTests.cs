using Sentinel.Application.DTOs.MonitoredServices;
using Sentinel.Application.Mappings;
using Sentinel.Domain.Entities;
using Sentinel.Domain.Exceptions;
using Xunit;

namespace Sentinel.UnitTests.Application.Mappings
{
    public class MonitoredServiceMappingTests
    {
        [Fact]
        public void ToDto_ValidService_MapsAllProperties()
        {
            // Arrange
            var service = new MonitoredService(
                "Sentinel API",
                "https://example.com/api",
                "Test description",
                120,
                15);

            service.Disable();

            // Act
            var dto = service.ToDto();

            // Assert
            Assert.Equal(service.Id, dto.Id);
            Assert.Equal(service.Name, dto.Name);
            Assert.Equal(service.Description, dto.Description);
            Assert.Equal(service.Url, dto.Url);
            Assert.Equal(
                service.CheckIntervalSeconds,
                dto.CheckIntervalSeconds);
            Assert.Equal(
                service.TimeoutSeconds,
                dto.TimeoutSeconds);
            Assert.Equal(service.IsEnabled, dto.IsEnabled);
            Assert.Equal(service.CreatedAt, dto.CreatedAt);
            Assert.Equal(service.UpdatedAt, dto.UpdatedAt);
        }

        [Fact]
        public void ToEntity_ValidDto_CreatesService()
        {
            // Arrange
            var dto = new CreateMonitoredServiceDto(
                "Sentinel API",
                "https://example.com/api",
                "Test description",
                120,
                15);

            // Act
            var service = dto.ToEntity();

            // Assert
            Assert.NotEqual(Guid.Empty, service.Id);
            Assert.Equal(dto.Name, service.Name);
            Assert.Equal(dto.Url, service.Url);
            Assert.Equal(dto.Description, service.Description);
            Assert.Equal(
                dto.CheckIntervalSeconds,
                service.CheckIntervalSeconds);
            Assert.Equal(
                dto.TimeoutSeconds,
                service.TimeoutSeconds);

            Assert.True(service.IsEnabled);
            Assert.Null(service.UpdatedAt);
        }

        [Fact]
        public void ToEntity_DefaultValues_CreatesService()
        {
            var dto = new CreateMonitoredServiceDto(
                "Sentinel API",
                "https://example.com");

            var service = dto.ToEntity();

            Assert.Equal(60, service.CheckIntervalSeconds);
            Assert.Equal(10, service.TimeoutSeconds);
            Assert.Null(service.Description);
        }

        [Fact]
        public void ToEntity_InvalidDto_ThrowsException()
        {
            var dto = new CreateMonitoredServiceDto(
                "",
                "https://example.com");

            var exception = Assert.Throws<DomainValidationException>(
                () => dto.ToEntity());

            Assert.Equal("name", exception.ParamName);
        }

        [Fact]
        public void ApplyTo_ValidDto_UpdatesService()
        {
            // Arrange
            var service = new MonitoredService(
                "Original API",
                "https://example.com/original");

            service.Disable();

            var originalId = service.Id;
            var originalCreatedAt = service.CreatedAt;

            var dto = new UpdateMonitoredServiceDto(
                "Updated API",
                "https://example.com/updated",
                "Updated description",
                120,
                20);

            // Act
            dto.ApplyTo(service);

            // Assert
            Assert.Equal(dto.Name, service.Name);
            Assert.Equal(dto.Url, service.Url);
            Assert.Equal(dto.Description, service.Description);
            Assert.Equal(
                dto.CheckIntervalSeconds,
                service.CheckIntervalSeconds);
            Assert.Equal(
                dto.TimeoutSeconds,
                service.TimeoutSeconds);

            // Сохраняем идентичность и состояние сущности.
            Assert.Equal(originalId, service.Id);
            Assert.Equal(originalCreatedAt, service.CreatedAt);
            Assert.False(service.IsEnabled);
            Assert.NotNull(service.UpdatedAt);
        }

        [Fact]
        public void ApplyTo_InvalidDto_PreservesOriginalState()
        {
            var service = new MonitoredService(
                "Original API",
                "https://example.com/original");

            var originalDto = service.ToDto();

            var dto = new UpdateMonitoredServiceDto(
                "Updated API",
                "invalid-url",
                "Updated description",
                120,
                20);

            var exception = Assert.Throws<DomainValidationException>(
                () => dto.ApplyTo(service));

            Assert.Equal("url", exception.ParamName);
            Assert.Equal(originalDto, service.ToDto());
        }

        [Fact]
        public void ToDto_NullService_ThrowsException()
        {
            MonitoredService service = null!;

            var exception = Assert.Throws<ArgumentNullException>(
                () => service.ToDto());

            Assert.Equal("service", exception.ParamName);
        }

        [Fact]
        public void ToEntity_NullDto_ThrowsException()
        {
            CreateMonitoredServiceDto dto = null!;

            var exception = Assert.Throws<ArgumentNullException>(
                () => dto.ToEntity());

            Assert.Equal("dto", exception.ParamName);
        }

        [Fact]
        public void ApplyTo_NullDto_ThrowsException()
        {
            UpdateMonitoredServiceDto dto = null!;

            var service = new MonitoredService(
                "Sentinel API",
                "https://example.com");

            var exception = Assert.Throws<ArgumentNullException>(
                () => dto.ApplyTo(service));

            Assert.Equal("dto", exception.ParamName);
        }

        [Fact]
        public void ApplyTo_NullService_ThrowsException()
        {
            var dto = new UpdateMonitoredServiceDto(
                "Sentinel API",
                "https://example.com",
                null,
                60,
                10);

            var exception = Assert.Throws<ArgumentNullException>(
                () => dto.ApplyTo(null!));

            Assert.Equal("service", exception.ParamName);
        }
    }
}