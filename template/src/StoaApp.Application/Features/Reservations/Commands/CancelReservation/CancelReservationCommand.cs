using FluentValidation;
using Microsoft.EntityFrameworkCore;
using StoaApp.Application.Abstractions;
using StoaApp.Common.Results;
using StoaApp.Domain.Aggregates.SlotAggregate;
using Switchboard;

namespace StoaApp.Application.Features.Reservations.Commands.CancelReservation;

public sealed record CancelReservationCommand(Guid ReservationId) : IRequest<Result>;

public sealed class CancelReservationCommandValidator : AbstractValidator<CancelReservationCommand>
{
    public CancelReservationCommandValidator() => RuleFor(c => c.ReservationId).NotEmpty();
}

public sealed class CancelReservationCommandHandler(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock)
    : IRequestHandler<CancelReservationCommand, Result>
{
    public async Task<Result> Handle(CancelReservationCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId) return Error.Unauthorized("auth.signed_out", "Sign in first.");

        var slot = await db.Slots.Include(s => s.Reservations)
            .FirstOrDefaultAsync(s => s.Reservations.Any(r => r.Id == request.ReservationId), cancellationToken);
        if (slot is null) return SlotErrors.ReservationNotFound;

        var cancelled = slot.Cancel(request.ReservationId, userId, currentUser.IsStaff, clock.GetUtcNow());
        if (!cancelled.IsSuccess) return cancelled;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return SlotErrors.ChangedMeanwhile;
        }

        return Result.Success();
    }
}
