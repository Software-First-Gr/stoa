using NSubstitute;
using StoaApp.Application.Abstractions;
using StoaApp.Application.Features.Me.Queries.GetMe;
using StoaApp.Common.Enums;

namespace Application.UnitTests.Features;

public sealed class MeQueryTests
{
    [Fact]
    public async Task Handle_SignedIn_ReturnsTheUser()
    {
        var user = Substitute.For<ICurrentUser>();
        user.UserId.Returns("42");
        user.Role.Returns(EnRole.Staff);

        var result = await new GetMeQueryHandler(user).Handle(new GetMeQuery(), TestContext.Current.CancellationToken);

        result.Value.ShouldBe(new MeDto("42", EnRole.Staff));
    }

    [Fact]
    public async Task Handle_Anonymous_IsUnauthorized()
    {
        var result = await new GetMeQueryHandler(Substitute.For<ICurrentUser>()).Handle(new GetMeQuery(), TestContext.Current.CancellationToken);

        result.Error!.Kind.ShouldBe(StoaApp.Common.Results.EnErrorKind.Unauthorized);
    }
}
