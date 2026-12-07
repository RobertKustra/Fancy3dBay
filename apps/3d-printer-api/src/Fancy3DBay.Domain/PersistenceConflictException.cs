namespace Fancy3DBay.Domain;

/// <summary>Raised by the persistence layer when a write loses a race (unique key or concurrency token).</summary>
public sealed class PersistenceConflictException(string message, Exception? inner = null) : Exception(message, inner);
