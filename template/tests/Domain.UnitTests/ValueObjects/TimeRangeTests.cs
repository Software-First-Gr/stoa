using StoaApp.Domain.ValueObjects;

namespace Domain.UnitTests.ValueObjects;

public sealed class TimeRangeTests
{
    private static readonly DateTimeOffset Noon = new(2030, 6, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_EndAfterStart_KeepsBothInUtc()
    {
        var athens = TimeSpan.FromHours(3);
        var range = TimeRange.Create(Noon.ToOffset(athens), Noon.AddHours(2).ToOffset(athens));

        range.IsSuccess.ShouldBeTrue();
        range.Value.Start.ShouldBe(Noon);
        range.Value.Start.Offset.ShouldBe(TimeSpan.Zero);
        range.Value.Length.ShouldBe(TimeSpan.FromHours(2));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_EndNotAfterStart_Fails(int hours)
    {
        var range = TimeRange.Create(Noon, Noon.AddHours(hours));

        range.IsSuccess.ShouldBeFalse();
        range.Error!.Code.ShouldBe("time.end_before_start");
    }

    [Fact]
    public void Create_LongerThanTheMaximum_Fails()
    {
        var range = TimeRange.Create(Noon, Noon + TimeRange.MaxLength + TimeSpan.FromMinutes(1));

        range.Error!.Code.ShouldBe("time.too_long");
    }

    [Fact]
    public void Equals_SameStartAndEnd_AreEqual() =>
        TimeRange.Create(Noon, Noon.AddHours(1)).Value.ShouldBe(TimeRange.Create(Noon, Noon.AddHours(1)).Value);
}
