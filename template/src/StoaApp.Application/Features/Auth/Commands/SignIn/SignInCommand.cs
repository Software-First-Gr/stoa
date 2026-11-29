using FluentValidation;
using Microsoft.EntityFrameworkCore;
using StoaApp.Application.Abstractions;
using StoaApp.Common.Enums;
using StoaApp.Common.Results;
using Switchboard;

namespace StoaApp.Application.Features.Auth.Commands.SignIn;

public sealed record SignInCommand(string UserName, string Password) : IRequest<Result<SignedInUser>>;

public sealed record SignedInUser(Guid Id, string UserName, EnRole Role);

public sealed class SignInCommandValidator : AbstractValidator<SignInCommand>
{
    public SignInCommandValidator()
    {
        RuleFor(c => c.UserName).NotEmpty().MaximumLength(100);
        RuleFor(c => c.Password).NotEmpty().MaximumLength(200);
    }
}

/// <summary>
/// Checks a user name and password. A wrong name and a wrong password give the same answer,
/// so the endpoint cannot be used to find out which user names exist.
/// </summary>
public sealed class SignInCommandHandler(IAppDbContext db, IPasswordHasher hasher)
    : IRequestHandler<SignInCommand, Result<SignedInUser>>
{
    private static readonly Error WrongCredentials = Error.Unauthorized("auth.wrong_credentials", "Wrong user name or password.");

    public async Task<Result<SignedInUser>> Handle(SignInCommand request, CancellationToken cancellationToken)
    {
        var userName = request.UserName.Trim().ToLowerInvariant();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserName == userName, cancellationToken);
        if (user is null || !hasher.Verify(request.Password, user.PasswordHash)) return WrongCredentials;

        return new SignedInUser(user.Id, user.UserName, user.Role);
    }
}
