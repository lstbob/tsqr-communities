namespace TSQR.Communities.Domain;

/// <summary>
/// Marker for strongly-typed identifiers backed by a PostgreSQL integer key.
/// Relational repositories use this to convert the id without reflection.
/// </summary>
public interface IIntegerId
{
    int Value { get; }
}
