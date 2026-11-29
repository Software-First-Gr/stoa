using StoaApp.Common.Enums;

namespace StoaApp.Application.Abstractions;

/// <summary>Who is making this request. Implemented at the edge (HTTP), read by the use cases.</summary>
public interface ICurrentUser
{
    /// <summary>The signed-in user's id, or null for anonymous requests.</summary>
    string? UserId { get; }

    EnRole? Role { get; }

    bool IsStaff => Role == EnRole.Staff;
}
