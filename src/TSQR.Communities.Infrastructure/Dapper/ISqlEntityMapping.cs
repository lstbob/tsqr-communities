namespace TSQR.Communities.Infrastructure.Dapper;

/// <summary>
/// Non-generic mapping metadata shared by every relational aggregate mapping.
/// </summary>
public interface ISqlEntityMapping
{
    string TableName { get; }
    string InsertSql { get; }
    string GetByIdSql { get; }

    /// <summary>
    /// Update statement with an optimistic-concurrency predicate. It must end
    /// with <c>RETURNING</c> the new row version so the repository can refresh
    /// the entity after a successful write.
    /// </summary>
    string UpdateSql { get; }

    /// <summary>Soft-delete statement with the optimistic-concurrency predicate.</summary>
    string DeleteSql { get; }
}

/// <summary>
/// Relational mapping for an aggregate. The mapping owns the SQL and the
/// identifier conversion, so the generic repository never has to know how an
/// aggregate's strongly-typed id is stored.
/// </summary>
public interface ISqlEntityMapping<TEntity> : ISqlEntityMapping
{
    Task<TEntity?> GetByIdAsync(ISqlConnection db, int id);

    /// <summary>Returns the current optimistic-concurrency token for a persisted row.</summary>
    Task<long> GetRowVersionAsync(ISqlConnection db, int id);

    object ToInsertParameters(TEntity entity);
    object ToUpdateParameters(TEntity entity);
    object ToDeleteParameters(TEntity entity, string? deletedBy);
}
