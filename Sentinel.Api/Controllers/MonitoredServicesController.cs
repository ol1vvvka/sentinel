using Microsoft.AspNetCore.Mvc;
using Sentinel.Application.DTOs.MonitoredServices;
using Sentinel.Application.Interfaces.Services;

namespace Sentinel.Api.Controllers
{
    // REST API для управления контролируемыми сервисами
    [ApiController]
    [Route("api/services")]
    public sealed class MonitoredServicesController : ControllerBase
    {
        private readonly IMonitoredServiceService _service;

        public MonitoredServicesController(
            IMonitoredServiceService service)
        {
            ArgumentNullException.ThrowIfNull(service);

            _service = service;
        }

        [HttpGet]
        [ProducesResponseType(
            typeof(IReadOnlyList<MonitoredServiceDto>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(
            typeof(ValidationProblemDetails),
            StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<IReadOnlyList<MonitoredServiceDto>>> GetAllAsync(
            [FromQuery] string? searchTerm = null,
            [FromQuery] bool? isEnabled = null,
            CancellationToken cancellationToken = default)
        {
            // пустая строка не считается условием поиска
            if (string.IsNullOrWhiteSpace(searchTerm) &&
                !isEnabled.HasValue)
            {
                var services = await _service.GetAllAsync(
                    cancellationToken);

                return Ok(services);
            }

            var filteredServices = await _service.SearchAsync(
                searchTerm,
                isEnabled,
                cancellationToken);

            return Ok(filteredServices);
        }

        [HttpGet("{id:guid}", Name = "GetMonitoredServiceById")]
        [ProducesResponseType(
            typeof(MonitoredServiceDto),
            StatusCodes.Status200OK)]
        [ProducesResponseType(
            typeof(ProblemDetails),
            StatusCodes.Status404NotFound)]
        public async Task<ActionResult<MonitoredServiceDto>> GetByIdAsync(
            [FromRoute] Guid id,
            CancellationToken cancellationToken = default)
        {
            var service = await _service.GetByIdAsync(
                id,
                cancellationToken);

            if (service is null)
                return NotFound();

            return Ok(service);
        }

        [HttpPost]
        [ProducesResponseType(
            typeof(MonitoredServiceDto),
            StatusCodes.Status201Created)]
        [ProducesResponseType(
            typeof(ValidationProblemDetails),
            StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<MonitoredServiceDto>> CreateAsync(
            [FromBody] CreateMonitoredServiceDto dto,
            CancellationToken cancellationToken = default)
        {
            var service = await _service.CreateAsync(
                dto,
                cancellationToken);

            // формируем Location через именованный маршрут
            return CreatedAtRoute(
                "GetMonitoredServiceById",
                new { id = service.Id },
                service);
        }

        [HttpPut("{id:guid}")]
        [ProducesResponseType(
            typeof(MonitoredServiceDto),
            StatusCodes.Status200OK)]
        [ProducesResponseType(
            typeof(ValidationProblemDetails),
            StatusCodes.Status400BadRequest)]
        [ProducesResponseType(
            typeof(ProblemDetails),
            StatusCodes.Status404NotFound)]
        public async Task<ActionResult<MonitoredServiceDto>> UpdateAsync(
            [FromRoute] Guid id,
            [FromBody] UpdateMonitoredServiceDto dto,
            CancellationToken cancellationToken = default)
        {
            var service = await _service.UpdateAsync(
                id,
                dto,
                cancellationToken);

            if (service is null)
                return NotFound();

            return Ok(service);
        }

        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(
            typeof(ProblemDetails),
            StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteAsync(
            [FromRoute] Guid id,
            CancellationToken cancellationToken = default)
        {
            var deleted = await _service.DeleteAsync(
                id,
                cancellationToken);

            if (!deleted)
                return NotFound();

            return NoContent();
        }

        [HttpPatch("{id:guid}/enable")]
        [ProducesResponseType(
            typeof(MonitoredServiceDto),
            StatusCodes.Status200OK)]
        [ProducesResponseType(
            typeof(ProblemDetails),
            StatusCodes.Status404NotFound)]
        public async Task<ActionResult<MonitoredServiceDto>> EnableAsync(
            [FromRoute] Guid id,
            CancellationToken cancellationToken = default)
        {
            var service = await _service.EnableAsync(
                id,
                cancellationToken);

            if (service is null)
                return NotFound();

            return Ok(service);
        }

        [HttpPatch("{id:guid}/disable")]
        [ProducesResponseType(
            typeof(MonitoredServiceDto),
            StatusCodes.Status200OK)]
        [ProducesResponseType(
            typeof(ProblemDetails),
            StatusCodes.Status404NotFound)]
        public async Task<ActionResult<MonitoredServiceDto>> DisableAsync(
            [FromRoute] Guid id,
            CancellationToken cancellationToken = default)
        {
            var service = await _service.DisableAsync(
                id,
                cancellationToken);

            if (service is null)
                return NotFound();

            return Ok(service);
        }
    }
}