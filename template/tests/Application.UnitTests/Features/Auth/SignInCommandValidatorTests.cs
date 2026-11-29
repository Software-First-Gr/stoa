using StoaApp.Application.Features.Auth.Commands.SignIn;

namespace Application.UnitTests.Features.Auth;

public sealed class SignInCommandValidatorTests
{
    private readonly SignInCommandValidator _validator = new();

    [Fact]
    public void Validate_NameAndPassword_IsValid() =>
        _validator.Validate(new SignInCommand("ana", "secret")).IsValid.ShouldBeTrue();

    [Theory]
    [InlineData("", "secret")]
    [InlineData("ana", "")]
    public void Validate_MissingField_IsInvalid(string userName, string password) =>
        _validator.Validate(new SignInCommand(userName, password)).IsValid.ShouldBeFalse();
}
