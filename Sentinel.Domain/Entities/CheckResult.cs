namespace Sentinel.Domain.Entities;

public sealed class CheckResult
{
    public long Id { get; set; }
    public Guid ServiceId { get; set; }
    public DateTimeOffset CheckedAt { get; set; }
    public long DurationMs { get; set; }
    public int? HttpStatus { get; set; }
    public string Outcome { get; set; } = "";
}
