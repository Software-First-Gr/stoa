namespace StoaApp.Domain.Common;

/// <summary>
/// An entity that records who created and last changed it. The persistence layer fills these in on save,
/// so no handler can forget to.
/// </summary>
public abstract class AuditableEntity<TId> : Entity<TId>
    where TId : notnull
{
    public DateTimeOffset CreatedAt { get; private set; }

    public string? CreatedBy { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    public string? UpdatedBy { get; private set; }

    /// <summary>Called by the persistence layer only.</summary>
    public void MarkCreated(DateTimeOffset at, string? by) => (CreatedAt, CreatedBy) = (at, by);

    /// <summary>Called by the persistence layer only.</summary>
    public void MarkUpdated(DateTimeOffset at, string? by) => (UpdatedAt, UpdatedBy) = (at, by);
}
