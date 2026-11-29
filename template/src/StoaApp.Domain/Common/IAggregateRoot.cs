namespace StoaApp.Domain.Common;

/// <summary>
/// Marks the entry point to a cluster of entities that change together. Load, change and save the root;
/// never reach into its children from outside.
/// </summary>
public interface IAggregateRoot;
