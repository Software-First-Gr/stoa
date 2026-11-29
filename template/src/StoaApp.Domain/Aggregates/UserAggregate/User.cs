using StoaApp.Common.Enums;
using StoaApp.Domain.Common;

namespace StoaApp.Domain.Aggregates.UserAggregate;

/// <summary>
/// Someone who can sign in. The password hash is produced by the infrastructure; the domain only stores it.
/// </summary>
public sealed class User : AuditableEntity<Guid>, IAggregateRoot
{
    private User() { } // EF

    public User(Guid id, string userName, string passwordHash, EnRole role)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        Id = id;
        UserName = userName.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        Role = role;
    }

    public string UserName { get; private set; } = "";

    public string PasswordHash { get; private set; } = "";

    public EnRole Role { get; private set; }
}
