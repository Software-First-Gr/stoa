using StoaApp.Application.Features.Reservations.Commands.BookReservation;
using StoaApp.Application.Features.Reservations.Commands.CancelReservation;

namespace Application.UnitTests.Features.Reservations;

public sealed class ReservationValidatorTests
{
    [Theory]
    [InlineData(1, true)]
    [InlineData(8, true)]
    [InlineData(0, false)]
    [InlineData(9, false)]
    public void BookValidator_PartySize_IsChecked(int guests, bool valid) =>
        new BookReservationCommandValidator().Validate(new BookReservationCommand(Guid.NewGuid(), guests)).IsValid.ShouldBe(valid);

    [Fact]
    public void BookValidator_EmptySlotId_IsInvalid() =>
        new BookReservationCommandValidator().Validate(new BookReservationCommand(Guid.Empty, 2)).IsValid.ShouldBeFalse();

    [Fact]
    public void CancelValidator_EmptyId_IsInvalid() =>
        new CancelReservationCommandValidator().Validate(new CancelReservationCommand(Guid.Empty)).IsValid.ShouldBeFalse();
}
