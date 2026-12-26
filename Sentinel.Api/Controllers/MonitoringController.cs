using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sentinel.Domain.Entities;
using Sentinel.Infrastructure.Persistence;

namespace Sentinel.Api.Controllers;

[ApiController]
[Route("api/services/{id:guid}/monitoring")]
public sealed class MonitoringController(SentinelDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(Guid id, [FromQuery] int hours = 24, CancellationToken ct = default)
    {
        if (hours is < 1 or > 720) return BadRequest(new ProblemDetails { Status = 400, Title = "Период от 1 до 720 часов" });
        if (!await db.MonitoredServices.AnyAsync(x => x.Id == id, ct)) return NotFound();
        var all = db.Set<CheckResult>().AsNoTracking().Where(x => x.ServiceId == id);
        var until = DateTimeOffset.UtcNow;
        var from = until.AddHours(-hours);
        var window = all.Where(x => x.CheckedAt >= from && x.CheckedAt <= until);
        var summary = await window.GroupBy(x => 1).Select(g => new {
            Count = g.Count(), Up = g.Count(x => x.Outcome == "up"), MeanMs = g.Average(x => (double)x.DurationMs)
        }).SingleOrDefaultAsync(ct);
        var ordered = all.OrderByDescending(x => x.CheckedAt).ThenByDescending(x => x.Id);
        var latest = await ordered.FirstOrDefaultAsync(ct);
        var history = await ordered.Where(x => x.CheckedAt >= from && x.CheckedAt <= until).Take(100).ToListAsync(ct);
        return Ok(new { from, until, latest, history, count = summary?.Count ?? 0,
            availabilityPercent = summary == null ? (double?)null : 100d * summary.Up / summary.Count,
            meanDurationMs = summary?.MeanMs });
    }
}
