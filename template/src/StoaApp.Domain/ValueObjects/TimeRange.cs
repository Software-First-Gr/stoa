using StoaApp.Common.Results;

namespace StoaApp.Domain.ValueObjects;

/// <summary>
/// A start and an end that always make sense together. Once you hold one, you never check "end after start" again.
/// </summary>
public sealed record TimeRange
{
    public static readonly TimeSpan MaxLength = TimeSpan.FromHours(12);

    private TimeRange(DateTimeOffset start, DateTimeOffset end) => (Start, End) = (start, end);

    public DateTimeOffset Start { get; private init; }

    public DateTimeOffset End { get; private init; }

    public TimeSpan Length => End - Start;

    public static Result<TimeRange> Create(DateTimeOffset start, DateTimeOffset end)
    {
        if (end <= start) return Error.Validation("time.end_before_start", "The end must be after the start.");
        if (end - start > MaxLength) return Error.Validation("time.too_long", $"A time range can be at most {MaxLength.TotalHours:0} hours.");
        return new TimeRange(start.ToUniversalTime(), end.ToUniversalTime());
    }
}
