using NSubstitute;
using Sentinel.Application.Interfaces.Repositories;
using Sentinel.Application.Mappings;
using Sentinel.Application.Services;
using Sentinel.Domain.Entities;
using Sentinel.Application.DTOs.MonitoredServices;
using Xunit;

namespace Sentinel.UnitTests.Application.Services
{
    public class MonitoredServiceServiceTests
    {
        private readonly IMonitoredServiceRepository _repository;
        private readonly MonitoredServiceService _service;

        public MonitoredServiceServiceTests()
        {
            // создаём тестовую замену репозитория
            _repository =
                Substitute.For<IMonitoredServiceRepository>();

            // передаём зависимость тестируемому сервису
            _service = new MonitoredServiceService(_repository);
        }

        [Fact]
        public void Constructor_NullRepository_ThrowsException()
        {
            var exception = Assert.Throws<ArgumentNullException>(
                () => new MonitoredServiceService(null!));

            Assert.Equal("repository", exception.ParamName);
        }

        [Fact]
        public async Task GetByIdAsync_ExistingService_ReturnsDto()
        {
            var entity = new MonitoredService(
                "Sentinel API",
                "https://example.com/api");

            using var cts = new CancellationTokenSource();

            _repository
                .GetByIdAsync(entity.Id, cts.Token)
                .Returns(entity);

            var result = await _service.GetByIdAsync(
                entity.Id,
                cts.Token);

            Assert.NotNull(result);
            Assert.Equal(entity.ToDto(), result);

            await _repository.Received(1)
                .GetByIdAsync(entity.Id, cts.Token);

            await _repository.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetByIdAsync_NonExistingService_ReturnsNull()
        {
            var id = Guid.NewGuid();

            _repository
                .GetByIdAsync(id, CancellationToken.None)
                .Returns((MonitoredService?)null);

            var result = await _service.GetByIdAsync(id);

            Assert.Null(result);

            await _repository.Received(1)
                .GetByIdAsync(id, CancellationToken.None);
        }

        [Fact]
        public async Task GetAllAsync_ExistingServices_ReturnsDtos()
        {
            var entities = new[]
            {
                new MonitoredService(
                    "API", "https://example.com/api"),

                new MonitoredService(
                    "Website", "https://example.com")
            };

            using var cts = new CancellationTokenSource();

            _repository
                .GetAllAsync(cts.Token)
                .Returns(
                    (IReadOnlyList<MonitoredService>)entities);

            var result = await _service.GetAllAsync(cts.Token);

            Assert.Equal(
                entities.Select(entity => entity.ToDto()).ToArray(),
                result.ToArray());

            await _repository.Received(1)
                .GetAllAsync(cts.Token);

            await _repository.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetAllAsync_EmptyRepository_ReturnsEmptyList()
        {
            _repository
                .GetAllAsync(CancellationToken.None)
                .Returns(
                    (IReadOnlyList<MonitoredService>)
                    Array.Empty<MonitoredService>());

            var result = await _service.GetAllAsync();

            Assert.NotNull(result);
            Assert.Empty(result);

            await _repository.Received(1)
                .GetAllAsync(CancellationToken.None);
        }

        [Theory]
        [InlineData("API", true)]
        [InlineData("API", false)]
        [InlineData("API", null)]
        [InlineData(null, true)]
        [InlineData(null, null)]
        public async Task SearchAsync_ValidFilters_PassesParameters(
            string? searchTerm,
            bool? isEnabled)
        {
            var entity = new MonitoredService(
                "Sentinel API",
                "https://example.com/api");

            if (isEnabled == false)
                entity.Disable();

            IReadOnlyList<MonitoredService> entities =
                new[] { entity };

            using var cts = new CancellationTokenSource();

            _repository
                .SearchAsync(searchTerm, isEnabled, cts.Token)
                .Returns(entities);

            var result = await _service.SearchAsync(
                searchTerm,
                isEnabled,
                cts.Token);

            Assert.Single(result);
            Assert.Equal(entity.ToDto(), result[0]);

            await _repository.Received(1)
                .SearchAsync(searchTerm, isEnabled, cts.Token);

            await _repository.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task SearchAsync_NoMatches_ReturnsEmptyList()
        {
            const string searchTerm = "non-existing-service";

            _repository
                .SearchAsync(
                    searchTerm,
                    null,
                    CancellationToken.None)
                .Returns(
                    (IReadOnlyList<MonitoredService>)
                    Array.Empty<MonitoredService>());

            var result = await _service.SearchAsync(searchTerm);

            Assert.NotNull(result);
            Assert.Empty(result);

            await _repository.Received(1)
                .SearchAsync(
                    searchTerm,
                    null,
                    CancellationToken.None);
        }

        [Fact]
        public async Task CreateAsync_ValidDto_CreatesAndSavesService()
        {
            var dto = new CreateMonitoredServiceDto(
                "Sentinel API",
                "https://example.com/api",
                "API monitoring",
                120,
                15);

            using var cts = new CancellationTokenSource();

            MonitoredService? capturedEntity = null;

            _repository
                .AddAsync(
                    Arg.Do<MonitoredService>(
                        entity => capturedEntity = entity),
                    cts.Token)
                .Returns(Task.CompletedTask);

            _repository
                .SaveChangesAsync(cts.Token)
                .Returns(1);

            var result = await _service.CreateAsync(dto, cts.Token);

            Assert.NotNull(capturedEntity);
            Assert.Equal(capturedEntity.ToDto(), result);

            Assert.NotEqual(Guid.Empty, result.Id);
            Assert.Equal(dto.Name, result.Name);
            Assert.Equal(dto.Url, result.Url);
            Assert.Equal(dto.Description, result.Description);
            Assert.Equal(dto.CheckIntervalSeconds, result.CheckIntervalSeconds);
            Assert.Equal(dto.TimeoutSeconds, result.TimeoutSeconds);
            Assert.True(result.IsEnabled);
            Assert.Null(result.UpdatedAt);

            await _repository.Received(1)
                .AddAsync(capturedEntity, cts.Token);

            await _repository.Received(1)
                .SaveChangesAsync(cts.Token);

            Received.InOrder(() =>
            {
                _ = _repository.AddAsync(capturedEntity, cts.Token);
                _ = _repository.SaveChangesAsync(cts.Token);
            });
        }

        [Fact]
        public async Task CreateAsync_NullDto_ThrowsException()
        {
            var exception =
                await Assert.ThrowsAsync<ArgumentNullException>(
                    () => _service.CreateAsync(null!));

            Assert.Equal("dto", exception.ParamName);

            Assert.Empty(_repository.ReceivedCalls());
        }

        [Theory]
        [InlineData("", "https://example.com", 60, 10)]
        [InlineData("API", "invalid-url", 60, 10)]
        [InlineData("API", "https://example.com", 0, 10)]
        [InlineData("API", "https://example.com", 60, 0)]
        public async Task CreateAsync_InvalidDto_DoesNotSaveService(
            string name,
            string url,
            int interval,
            int timeout)
        {
            var dto = new CreateMonitoredServiceDto(
                name,
                url,
                null,
                interval,
                timeout);

            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => _service.CreateAsync(dto));

            Assert.Empty(_repository.ReceivedCalls());
        }

        [Fact]
        public async Task UpdateAsync_ExistingService_UpdatesAndSavesService()
        {
            var entity = new MonitoredService(
                "Old API",
                "https://example.com/old");

            entity.Disable();

            var originalId = entity.Id;
            var originalCreatedAt = entity.CreatedAt;

            var dto = new UpdateMonitoredServiceDto(
                "New API",
                "https://example.com/new",
                "Updated description",
                120,
                20);

            using var cts = new CancellationTokenSource();

            _repository
                .GetByIdAsync(entity.Id, cts.Token)
                .Returns(entity);

            _repository
                .SaveChangesAsync(cts.Token)
                .Returns(1);

            var result = await _service.UpdateAsync(
                entity.Id,
                dto,
                cts.Token);

            Assert.NotNull(result);

            Assert.Equal(dto.Name, result.Name);
            Assert.Equal(dto.Url, result.Url);
            Assert.Equal(dto.Description, result.Description);
            Assert.Equal(dto.CheckIntervalSeconds, result.CheckIntervalSeconds);
            Assert.Equal(dto.TimeoutSeconds, result.TimeoutSeconds);

            Assert.Equal(originalId, result.Id);
            Assert.Equal(originalCreatedAt, result.CreatedAt);
            Assert.False(result.IsEnabled);
            Assert.NotNull(result.UpdatedAt);

            Assert.Equal(entity.ToDto(), result);

            await _repository.Received(1)
                .GetByIdAsync(entity.Id, cts.Token);

            _repository.Received(1).Update(entity);

            await _repository.Received(1)
                .SaveChangesAsync(cts.Token);

            Received.InOrder(() =>
            {
                _ = _repository.GetByIdAsync(entity.Id, cts.Token);
                _repository.Update(entity);
                _ = _repository.SaveChangesAsync(cts.Token);
            });
        }

        [Fact]
        public async Task UpdateAsync_NonExistingService_ReturnsNull()
        {
            var id = Guid.NewGuid();

            var dto = new UpdateMonitoredServiceDto(
                "API",
                "https://example.com",
                null,
                60,
                10);

            _repository
                .GetByIdAsync(id, CancellationToken.None)
                .Returns((MonitoredService?)null);

            var result = await _service.UpdateAsync(id, dto);

            Assert.Null(result);

            await _repository.Received(1)
                .GetByIdAsync(id, CancellationToken.None);

            _repository.DidNotReceive()
                .Update(Arg.Any<MonitoredService>());

            await _repository.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task UpdateAsync_NullDto_ThrowsException()
        {
            var exception =
                await Assert.ThrowsAsync<ArgumentNullException>(
                    () => _service.UpdateAsync(Guid.NewGuid(), null!));

            Assert.Equal("dto", exception.ParamName);

            Assert.Empty(_repository.ReceivedCalls());
        }

        [Theory]
        [InlineData("", "https://example.com", 60, 10)]
        [InlineData("New API", "invalid-url", 60, 10)]
        [InlineData("New API", "https://example.com", 0, 10)]
        [InlineData("New API", "https://example.com", 60, 0)]
        public async Task UpdateAsync_InvalidDto_PreservesOriginalState(
            string name,
            string url,
            int interval,
            int timeout)
        {
            var entity = new MonitoredService(
                "Original API",
                "https://example.com/original");

            var originalState = entity.ToDto();

            var dto = new UpdateMonitoredServiceDto(
                name,
                url,
                "New description",
                interval,
                timeout);

            _repository
                .GetByIdAsync(entity.Id, CancellationToken.None)
                .Returns(entity);

            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => _service.UpdateAsync(entity.Id, dto));

            // проверяем атомарность изменения сущности.
            Assert.Equal(originalState, entity.ToDto());

            await _repository.Received(1)
                .GetByIdAsync(entity.Id, CancellationToken.None);

            _repository.DidNotReceive()
                .Update(Arg.Any<MonitoredService>());

            await _repository.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task UpdateAsync_UnchangedDto_PreservesOriginalState()
        {
            var entity = new MonitoredService(
                "API",
                "https://example.com");

            var originalState = entity.ToDto();

            var dto = new UpdateMonitoredServiceDto(
                entity.Name,
                entity.Url,
                entity.Description,
                entity.CheckIntervalSeconds,
                entity.TimeoutSeconds);

            _repository
                .GetByIdAsync(entity.Id, CancellationToken.None)
                .Returns(entity);

            _repository
                .SaveChangesAsync(CancellationToken.None)
                .Returns(0);

            var result = await _service.UpdateAsync(entity.Id, dto);

            Assert.Equal(originalState, result);
            Assert.Equal(originalState, entity.ToDto());

            _repository.Received(1).Update(entity);

            await _repository.Received(1)
                .SaveChangesAsync(CancellationToken.None);
        }

        [Fact]
        public async Task DeleteAsync_ExistingService_DeletesAndSaves()
        {
            var entity = new MonitoredService(
                "API",
                "https://example.com/api");

            using var cts = new CancellationTokenSource();

            _repository
                .GetByIdAsync(entity.Id, cts.Token)
                .Returns(entity);

            _repository
                .SaveChangesAsync(cts.Token)
                .Returns(1);

            var result = await _service.DeleteAsync(
                entity.Id,
                cts.Token);

            Assert.True(result);

            await _repository.Received(1)
                .GetByIdAsync(entity.Id, cts.Token);

            _repository.Received(1).Delete(entity);

            await _repository.Received(1)
                .SaveChangesAsync(cts.Token);

            Received.InOrder(() =>
            {
                _ = _repository.GetByIdAsync(entity.Id, cts.Token);
                _repository.Delete(entity);
                _ = _repository.SaveChangesAsync(cts.Token);
            });
        }

        [Fact]
        public async Task DeleteAsync_NonExistingService_ReturnsFalse()
        {
            var id = Guid.NewGuid();

            _repository
                .GetByIdAsync(id, CancellationToken.None)
                .Returns((MonitoredService?)null);

            var result = await _service.DeleteAsync(id);

            Assert.False(result);

            await _repository.Received(1)
                .GetByIdAsync(id, CancellationToken.None);

            _repository.DidNotReceive()
                .Delete(Arg.Any<MonitoredService>());

            await _repository.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task EnableAsync_DisabledService_EnablesAndSaves()
        {
            var entity = new MonitoredService(
                "API",
                "https://example.com/api");

            entity.Disable();

            using var cts = new CancellationTokenSource();

            _repository
                .GetByIdAsync(entity.Id, cts.Token)
                .Returns(entity);

            _repository
                .SaveChangesAsync(cts.Token)
                .Returns(1);

            var result = await _service.EnableAsync(
                entity.Id,
                cts.Token);

            Assert.NotNull(result);
            Assert.True(result.IsEnabled);
            Assert.True(entity.IsEnabled);
            Assert.NotNull(result.UpdatedAt);
            Assert.Equal(entity.ToDto(), result);

            await _repository.Received(1)
                .GetByIdAsync(entity.Id, cts.Token);

            _repository.Received(1).Update(entity);

            await _repository.Received(1)
                .SaveChangesAsync(cts.Token);

            Received.InOrder(() =>
            {
                _ = _repository.GetByIdAsync(entity.Id, cts.Token);
                _repository.Update(entity);
                _ = _repository.SaveChangesAsync(cts.Token);
            });
        }

        [Fact]
        public async Task EnableAsync_AlreadyEnabled_PreservesState()
        {
            var entity = new MonitoredService(
                "API",
                "https://example.com/api");

            var originalState = entity.ToDto();

            _repository
                .GetByIdAsync(entity.Id, CancellationToken.None)
                .Returns(entity);

            _repository
                .SaveChangesAsync(CancellationToken.None)
                .Returns(0);

            var result = await _service.EnableAsync(entity.Id);

            Assert.Equal(originalState, result);
            Assert.Equal(originalState, entity.ToDto());

            _repository.Received(1).Update(entity);

            await _repository.Received(1)
                .SaveChangesAsync(CancellationToken.None);
        }

        [Fact]
        public async Task EnableAsync_NonExistingService_ReturnsNull()
        {
            var id = Guid.NewGuid();

            _repository
                .GetByIdAsync(id, CancellationToken.None)
                .Returns((MonitoredService?)null);

            var result = await _service.EnableAsync(id);

            Assert.Null(result);

            await _repository.Received(1)
                .GetByIdAsync(id, CancellationToken.None);

            _repository.DidNotReceive()
                .Update(Arg.Any<MonitoredService>());

            await _repository.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task DisableAsync_EnabledService_DisablesAndSaves()
        {
            var entity = new MonitoredService(
                "API",
                "https://example.com/api");

            using var cts = new CancellationTokenSource();

            _repository
                .GetByIdAsync(entity.Id, cts.Token)
                .Returns(entity);

            _repository
                .SaveChangesAsync(cts.Token)
                .Returns(1);

            var result = await _service.DisableAsync(
                entity.Id,
                cts.Token);

            Assert.NotNull(result);
            Assert.False(result.IsEnabled);
            Assert.False(entity.IsEnabled);
            Assert.NotNull(result.UpdatedAt);
            Assert.Equal(entity.ToDto(), result);

            await _repository.Received(1)
                .GetByIdAsync(entity.Id, cts.Token);

            _repository.Received(1).Update(entity);

            await _repository.Received(1)
                .SaveChangesAsync(cts.Token);

            Received.InOrder(() =>
            {
                _ = _repository.GetByIdAsync(entity.Id, cts.Token);
                _repository.Update(entity);
                _ = _repository.SaveChangesAsync(cts.Token);
            });
        }

        [Fact]
        public async Task DisableAsync_AlreadyDisabled_PreservesState()
        {
            var entity = new MonitoredService(
                "API",
                "https://example.com/api");

            entity.Disable();

            var originalState = entity.ToDto();

            _repository
                .GetByIdAsync(entity.Id, CancellationToken.None)
                .Returns(entity);

            _repository
                .SaveChangesAsync(CancellationToken.None)
                .Returns(0);

            var result = await _service.DisableAsync(entity.Id);

            Assert.Equal(originalState, result);
            Assert.Equal(originalState, entity.ToDto());

            _repository.Received(1).Update(entity);

            await _repository.Received(1)
                .SaveChangesAsync(CancellationToken.None);
        }

        [Fact]
        public async Task DisableAsync_NonExistingService_ReturnsNull()
        {
            var id = Guid.NewGuid();

            _repository
                .GetByIdAsync(id, CancellationToken.None)
                .Returns((MonitoredService?)null);

            var result = await _service.DisableAsync(id);

            Assert.Null(result);

            await _repository.Received(1)
                .GetByIdAsync(id, CancellationToken.None);

            _repository.DidNotReceive()
                .Update(Arg.Any<MonitoredService>());

            await _repository.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetByIdAsync_RepositoryFailure_PropagatesException()
        {
            var id = Guid.NewGuid();

            var expectedException = new InvalidOperationException(
                "Repository unavailable");

            _repository
                .GetByIdAsync(id, CancellationToken.None)
                .Returns(Task.FromException<MonitoredService?>(
                    expectedException));

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _service.GetByIdAsync(id));

            Assert.Same(expectedException, exception);

            await _repository.Received(1)
                .GetByIdAsync(id, CancellationToken.None);

            await _repository.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task CreateAsync_AddFailure_DoesNotSaveChanges()
        {
            var dto = new CreateMonitoredServiceDto(
                "API",
                "https://example.com/api");

            var expectedException = new InvalidOperationException(
                "Unable to add entity");

            _repository
                .AddAsync(
                    Arg.Any<MonitoredService>(),
                    CancellationToken.None)
                .Returns(Task.FromException(expectedException));

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _service.CreateAsync(dto));

            Assert.Same(expectedException, exception);

            await _repository.Received(1)
                .AddAsync(
                    Arg.Any<MonitoredService>(),
                    CancellationToken.None);

            await _repository.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task CreateAsync_SaveFailure_PropagatesException()
        {
            var dto = new CreateMonitoredServiceDto(
                "API",
                "https://example.com/api");

            var expectedException = new InvalidOperationException(
                "Unable to save changes");

            _repository
                .AddAsync(
                    Arg.Any<MonitoredService>(),
                    CancellationToken.None)
                .Returns(Task.CompletedTask);

            _repository
                .SaveChangesAsync(CancellationToken.None)
                .Returns(Task.FromException<int>(expectedException));

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _service.CreateAsync(dto));

            Assert.Same(expectedException, exception);

            await _repository.Received(1)
                .AddAsync(
                    Arg.Any<MonitoredService>(),
                    CancellationToken.None);

            await _repository.Received(1)
                .SaveChangesAsync(CancellationToken.None);
        }

        [Fact]
        public async Task GetByIdAsync_CancelledOperation_PropagatesCancellation()
        {
            var id = Guid.NewGuid();

            using var cts = new CancellationTokenSource();

            cts.Cancel();

            _repository
                .GetByIdAsync(id, cts.Token)
                .Returns(Task.FromCanceled<MonitoredService?>(
                    cts.Token));

            var exception =
                await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    () => _service.GetByIdAsync(id, cts.Token));

            Assert.Equal(cts.Token, exception.CancellationToken);

            await _repository.Received(1)
                .GetByIdAsync(id, cts.Token);
        }

        [Fact]
        public async Task CreateAsync_CancelledAdd_DoesNotSaveChanges()
        {
            var dto = new CreateMonitoredServiceDto(
                "API",
                "https://example.com/api");

            using var cts = new CancellationTokenSource();

            cts.Cancel();

            _repository
                .AddAsync(
                    Arg.Any<MonitoredService>(),
                    cts.Token)
                .Returns(Task.FromCanceled(cts.Token));

            var exception =
                await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    () => _service.CreateAsync(dto, cts.Token));

            Assert.Equal(cts.Token, exception.CancellationToken);

            await _repository.Received(1)
                .AddAsync(
                    Arg.Any<MonitoredService>(),
                    cts.Token);

            await _repository.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }
    }
}