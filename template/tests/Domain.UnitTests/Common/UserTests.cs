using StoaApp.Common.Enums;
using StoaApp.Domain.Aggregates.UserAggregate;

namespace Domain.UnitTests.Common;

public sealed class UserTests
{
    [Fact]
    public void Constructor_UserName_IsTrimmedAndLowerCased()
    {
        var user = new User(Guid.NewGuid(), "  Ana ", "hash", EnRole.Customer);

        user.UserName.ShouldBe("ana");
    }

    [Theory]
    [InlineData("", "hash")]
    [InlineData("ana", " ")]
    public void Constructor_MissingNameOrHash_Throws(string userName, string hash) =>
        Should.Throw<ArgumentException>(() => new User(Guid.NewGuid(), userName, hash, EnRole.Customer));

    [Fact]
    public void Equals_SameId_AreEqual()
    {
        var id = Guid.NewGuid();

        new User(id, "ana", "a", EnRole.Customer).ShouldBe(new User(id, "other", "b", EnRole.Staff));
        new User(id, "ana", "a", EnRole.Customer).GetHashCode().ShouldBe(new User(id, "ana", "a", EnRole.Customer).GetHashCode());
    }

    [Fact]
    public void MarkCreatedAndUpdated_RecordWhoAndWhen()
    {
        var user = new User(Guid.NewGuid(), "ana", "hash", EnRole.Customer);
        var at = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);

        user.MarkCreated(at, "sam");
        user.MarkUpdated(at.AddDays(1), "ana");

        (user.CreatedAt, user.CreatedBy, user.UpdatedAt, user.UpdatedBy).ShouldBe((at, "sam", at.AddDays(1), "ana"));
    }
}
