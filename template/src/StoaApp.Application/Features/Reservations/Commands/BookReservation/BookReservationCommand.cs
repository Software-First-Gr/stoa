using FluentValidation;
using Microsoft.EntityFrameworkCore;
using StoaApp.Application.Abstractions;
using StoaApp.Common.Results;
using StoaApp.Domain.Aggregates.SlotAggregate;
using Switchboard;

namespace StoaApp.Application.Features.Reservations.Commands.BookReservation;

public sealed record BookReservationCommand(Guid SlotId, int Guests) : IRequest<Result<Guid>>;

public sealed class BookReservationCommandValidator : AbstractValidator<BookReservationCommand>
{
    public BookReservationCommandValidator()
    {
        RuleFor(c => c.SlotId).NotEmpty();
        RuleFor(c => c.Guests).InclusiveBetween(1, Slot.MaxPartySize);
    }
}

/// <summary>
/// Load the root, ask it, save it. The handler holds no rules of its own: if booking logic shows up here,
/// it belongs in <see cref="Slot"/>.
/// </summary>
public sealed class BookReservationCommandHandler(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock)
    : IRequestHandler<BookReservationCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(BookReservationCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } customerId) return Error.Unauthorized("auth.signed_out", "Sign in first.");

        var slot = await db.Slots.Include(s => s.Reservations).FirstOrDefaultAsync(s => s.Id == request.SlotId, cancellationToken);
        if (slot is null) return SlotErrors.SlotNotFound;

        var booked = slot.Book(Guid.CreateVersion7(), customerId, request.Guests, clock.GetUtcNow());
        if (!booked.IsSuccess) return booked.Error;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return SlotErrors.ChangedMeanwhile;
        }

        return booked.Value.Id;
    }
}
