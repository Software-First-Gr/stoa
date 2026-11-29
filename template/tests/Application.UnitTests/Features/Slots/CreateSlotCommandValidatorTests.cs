using StoaApp.Application.Features.Slots.Commands.CreateSlot;

namespace Application.UnitTests.Features.Slots;

public sealed class CreateSlotCommandValidatorTests
{
    private static readonly DateTimeOffset Start = new(2030, 6, 1, 19, 0, 0, TimeSpan.Zero);
    private readonly CreateSlotCommandValidator _validator = new();

    [Fact]
    public void Validate_GoodInput_IsValid() =>
        _validator.Validate(new CreateSlotCommand("Dinner", Start, Start.AddHours(2), 20)).IsValid.ShouldBeTrue();

    [Fact]
    public void Validate_EndBeforeStart_NamesTheField() =>
        _validator.Validate(new CreateSlotCommand("Dinner", Start, Start.AddHours(-1), 20)).Errors.ShouldContain(e => e.PropertyName == "EndsAt");

    [Theory]
    [InlineData("", 20)]
    [InlineData("Dinner", 0)]
    [InlineData("Dinner", 501)]
    public void Validate_BadTitleOrCapacity_IsInvalid(string title, int capacity) =>
        _validator.Validate(new CreateSlotCommand(title, Start, Start.AddHours(2), capacity)).IsValid.ShouldBeFalse();
}
