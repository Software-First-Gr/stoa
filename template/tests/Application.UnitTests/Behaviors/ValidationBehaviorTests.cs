using FluentValidation;
using StoaApp.Application.Behaviors;
using StoaApp.Common.Results;
using Switchboard;

namespace Application.UnitTests.Behaviors;

public sealed class ValidationBehaviorTests
{
    private sealed record Rename(string Name) : IRequest<Result<string>>;

    private sealed class RenameValidator : AbstractValidator<Rename>
    {
        public RenameValidator() => RuleFor(r => r.Name).NotEmpty().MaximumLength(5);
    }

    private sealed class AlwaysLongValidator : AbstractValidator<Rename>
    {
        public AlwaysLongValidator() => RuleFor(r => r.Name).MinimumLength(100);
    }

    [Fact]
    public async Task Handle_ValidRequest_CallsTheHandler()
    {
        var behavior = new ValidationBehavior<Rename, Result<string>>([new RenameValidator()]);

        var result = await behavior.Handle(new Rename("ok"), _ => Task.FromResult(Result<string>.Success("handled")), TestContext.Current.CancellationToken);

        result.Value.ShouldBe("handled");
    }

    [Fact]
    public async Task Handle_InvalidRequest_FailsWithoutCallingTheHandler()
    {
        var behavior = new ValidationBehavior<Rename, Result<string>>([new RenameValidator()]);
        var called = false;

        var result = await behavior.Handle(new Rename(""), _ => { called = true; return Task.FromResult(Result<string>.Success("handled")); }, TestContext.Current.CancellationToken);

        called.ShouldBeFalse();
        result.Error!.Kind.ShouldBe(EnErrorKind.Validation);
        result.Error.Details!.Keys.ShouldBe(["Name"]);
    }

    [Fact]
    public async Task Handle_SeveralValidators_ReportsEveryFailureOnce()
    {
        var behavior = new ValidationBehavior<Rename, Result<string>>([new RenameValidator(), new AlwaysLongValidator(), new AlwaysLongValidator()]);

        var result = await behavior.Handle(new Rename("too long"), _ => Task.FromResult(Result<string>.Success("handled")), TestContext.Current.CancellationToken);

        result.Error!.Details!["Name"].Length.ShouldBe(2);
    }

    [Fact]
    public async Task Handle_NoValidators_CallsTheHandler()
    {
        var behavior = new ValidationBehavior<Rename, Result<string>>([]);

        var result = await behavior.Handle(new Rename(""), _ => Task.FromResult(Result<string>.Success("handled")), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
    }
}
