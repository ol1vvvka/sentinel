using System;
using System.Collections.Generic;
using System.Text;

using Sentinel.Domain.Entities;
using Xunit;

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

            var exception = Assert.Throws<ArgumentException>(() =>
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

            var exception = Assert.Throws<ArgumentException>(() =>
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

            var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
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

            var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
                new MonitoredService(
                    name,
                    url,
                    timeoutSeconds: timeoutSeconds));

            Assert.Equal("timeoutSeconds", exception.ParamName);
        }
    }
}
