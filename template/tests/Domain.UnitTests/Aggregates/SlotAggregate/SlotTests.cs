using StoaApp.Common.Enums;
using StoaApp.Domain.Aggregates.SlotAggregate;
using StoaApp.Domain.ValueObjects;

namespace Domain.UnitTests.Aggregates.SlotAggregate;

/// <summary>The business rules, tested where they live: no database, no HTTP, milliseconds per test.</summary>
public sealed class SlotTests
{
    private static readonly DateTimeOffset Now = new(2030, 6, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Start = Now.AddDays(3);

    private static Slot NewSlot(int capacity = 10) =>
        Slot.Create(Guid.NewGuid(), "Dinner", TimeRange.Create(Start, Start.AddHours(2)).Value, capacity, Now).Value;

    [Fact]
    public void Create_ValidInput_StartsEmpty()
    {
        var slot = NewSlot(capacity: 12);

        slot.Title.ShouldBe("Dinner");
        slot.SeatsLeft.ShouldBe(12);
        slot.Reservations.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("", 10, "slot.title_required")]
    [InlineData("Dinner", 0, "slot.capacity_out_of_range")]
    [InlineData("Dinner", Slot.MaxCapacity + 1, "slot.capacity_out_of_range")]
    public void Create_InvalidInput_Fails(string title, int capacity, string code) =>
        Slot.Create(Guid.NewGuid(), title, TimeRange.Create(Start, Start.AddHours(1)).Value, capacity, Now).Error!.Code.ShouldBe(code);

    [Fact]
    public void Create_StartInThePast_Fails() =>
        Slot.Create(Guid.NewGuid(), "Dinner", TimeRange.Create(Now.AddHours(-1), Now.AddHours(1)).Value, 10, Now)
            .Error.ShouldBe(SlotErrors.StartsInThePast);

    [Fact]
    public void Book_SeatsAvailable_TakesTheSeats()
    {
        var slot = NewSlot(capacity: 10);

        var booked = slot.Book(Guid.NewGuid(), "ana", 4, Now);

        booked.IsSuccess.ShouldBeTrue();
        booked.Value.Status.ShouldBe(EnReservationStatus.Confirmed);
        booked.Value.SlotId.ShouldBe(slot.Id);
        slot.SeatsTaken.ShouldBe(4);
        slot.SeatsLeft.ShouldBe(6);
    }

    [Fact]
    public void Book_MoreGuestsThanSeatsLeft_Fails()
    {
        var slot = NewSlot(capacity: 5);
        slot.Book(Guid.NewGuid(), "ana", 4, Now);

        var booked = slot.Book(Guid.NewGuid(), "ben", 2, Now);

        booked.Error!.Code.ShouldBe("slot.not_enough_seats");
        booked.Error.Message.ShouldBe("Only 1 seats left.");
        slot.SeatsTaken.ShouldBe(4);
    }

    [Fact]
    public void Book_SlotFull_SaysFull()
    {
        var slot = NewSlot(capacity: 2);
        slot.Book(Guid.NewGuid(), "ana", 2, Now);

        slot.Book(Guid.NewGuid(), "ben", 1, Now).Error!.Message.ShouldBe("This slot is full.");
    }

    [Fact]
    public void Book_SameCustomerTwice_Fails()
    {
        var slot = NewSlot();
        slot.Book(Guid.NewGuid(), "ana", 2, Now);

        slot.Book(Guid.NewGuid(), "ana", 1, Now).Error.ShouldBe(SlotErrors.AlreadyBooked);
    }

    [Fact]
    public void Book_AfterCancelling_IsAllowedAgain()
    {
        var slot = NewSlot();
        var first = slot.Book(Guid.NewGuid(), "ana", 2, Now).Value;
        slot.Cancel(first.Id, "ana", byStaff: false, Now);

        slot.Book(Guid.NewGuid(), "ana", 3, Now).IsSuccess.ShouldBeTrue();
        slot.SeatsTaken.ShouldBe(3);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(Slot.MaxPartySize + 1)]
    public void Book_PartySizeOutOfRange_Fails(int guests) =>
        NewSlot().Book(Guid.NewGuid(), "ana", guests, Now).Error.ShouldBe(SlotErrors.PartySizeOutOfRange);

    [Fact]
    public void Book_SlotStarted_Fails() =>
        NewSlot().Book(Guid.NewGuid(), "ana", 1, Start).Error.ShouldBe(SlotErrors.AlreadyStarted);

    [Fact]
    public void Cancel_OwnReservationInTime_FreesTheSeats()
    {
        var slot = NewSlot();
        var reservation = slot.Book(Guid.NewGuid(), "ana", 3, Now).Value;

        slot.Cancel(reservation.Id, "ana", byStaff: false, Now).IsSuccess.ShouldBeTrue();

        reservation.Status.ShouldBe(EnReservationStatus.Cancelled);
        slot.SeatsTaken.ShouldBe(0);
    }

    [Fact]
    public void Cancel_SomeoneElsesReservation_IsNotFound()
    {
        var slot = NewSlot();
        var anas = slot.Book(Guid.NewGuid(), "ana", 2, Now).Value;

        slot.Cancel(anas.Id, "ben", byStaff: false, Now).Error.ShouldBe(SlotErrors.ReservationNotFound);
        anas.Status.ShouldBe(EnReservationStatus.Confirmed);
    }

    [Fact]
    public void Cancel_UnknownReservation_IsNotFound() =>
        NewSlot().Cancel(Guid.NewGuid(), "ana", byStaff: true, Now).Error.ShouldBe(SlotErrors.ReservationNotFound);

    [Fact]
    public void Cancel_Twice_Fails()
    {
        var slot = NewSlot();
        var reservation = slot.Book(Guid.NewGuid(), "ana", 2, Now).Value;
        slot.Cancel(reservation.Id, "ana", byStaff: false, Now);

        slot.Cancel(reservation.Id, "ana", byStaff: false, Now).Error.ShouldBe(SlotErrors.AlreadyCancelled);
    }

    [Fact]
    public void Cancel_CustomerInsideTheCutoff_Fails()
    {
        var slot = NewSlot();
        var reservation = slot.Book(Guid.NewGuid(), "ana", 2, Now).Value;
        var late = Start - Slot.CustomerCancellationCutoff + TimeSpan.FromMinutes(1);

        slot.Cancel(reservation.Id, "ana", byStaff: false, late).Error.ShouldBe(SlotErrors.TooLateToCancel);
    }

    [Fact]
    public void Cancel_StaffInsideTheCutoff_IsAllowed()
    {
        var slot = NewSlot();
        var reservation = slot.Book(Guid.NewGuid(), "ana", 2, Now).Value;

        slot.Cancel(reservation.Id, "sam", byStaff: true, Start.AddMinutes(-5)).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void Cancel_AfterTheStart_FailsEvenForStaff()
    {
        var slot = NewSlot();
        var reservation = slot.Book(Guid.NewGuid(), "ana", 2, Now).Value;

        slot.Cancel(reservation.Id, "sam", byStaff: true, Start).Error.ShouldBe(SlotErrors.AlreadyStarted);
    }
}
