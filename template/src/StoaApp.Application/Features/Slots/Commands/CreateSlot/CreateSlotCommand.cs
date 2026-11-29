using FluentValidation;
using StoaApp.Application.Abstractions;
using StoaApp.Common.Results;
using StoaApp.Domain.Aggregates.SlotAggregate;
using StoaApp.Domain.ValueObjects;
using Switchboard;

namespace StoaApp.Application.Features.Slots.Commands.CreateSlot;

public sealed record CreateSlotCommand(string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Capacity) : IRequest<Result<Guid>>;

/// <summary>
/// Checks the shape of the input. The slot checks the rules again: the validator protects this endpoint,
/// the aggregate protects the data, whoever calls it.
/// </summary>
public sealed class CreateSlotCommandValidator : AbstractValidator<CreateSlotCommand>
{
    public CreateSlotCommandValidator()
    {
        RuleFor(c => c.Title).NotEmpty().MaximumLength(100);
        RuleFor(c => c.Capacity).InclusiveBetween(1, Slot.MaxCapacity);
        RuleFor(c => c.EndsAt).GreaterThan(c => c.StartsAt).WithMessage("The end must be after the start.");
    }
}

public sealed class CreateSlotCommandHandler(IAppDbContext db, TimeProvider clock) : IRequestHandler<CreateSlotCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateSlotCommand request, CancellationToken cancellationToken)
    {
        var when = TimeRange.Create(request.StartsAt, request.EndsAt);
        if (!when.IsSuccess) return when.Error;

        var slot = Slot.Create(Guid.CreateVersion7(), request.Title, when.Value, request.Capacity, clock.GetUtcNow());
        if (!slot.IsSuccess) return slot.Error;

        db.Slots.Add(slot.Value);
        await db.SaveChangesAsync(cancellationToken);
        return slot.Value.Id;
    }
}
