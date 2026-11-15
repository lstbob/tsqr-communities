namespace TSQR.Communities.Infrastructure.Dapper.Mappings;

internal sealed record NeighbourhoodRow
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public int CityId { get; init; }
    public long RowVersion { get; init; }
}

public sealed class NeighbourhoodMapping : ISqlEntityMapping<Neighbourhood>
{
    public string TableName => "Neighbourhoods";

    public string InsertSql =>
        "INSERT INTO Neighbourhoods (Name, CityId) VALUES (@Name, @CityId) RETURNING Id";

    public string GetByIdSql =>
        @"SELECT Id, Name, CityId, xmin::text::bigint AS RowVersion
          FROM Neighbourhoods
          WHERE Id = @Id AND DeletedAt IS NULL";

    public string UpdateSql =>
        @"UPDATE Neighbourhoods
          SET Name = @Name
          WHERE Id = @Id AND DeletedAt IS NULL AND xmin::text::bigint = @RowVersion
          RETURNING xmin::text::bigint";

    public string DeleteSql =>
        @"UPDATE Neighbourhoods
          SET DeletedAt = NOW(), DeletedBy = @DeletedBy
          WHERE Id = @Id AND DeletedAt IS NULL AND xmin::text::bigint = @RowVersion";

    public async Task<Neighbourhood?> GetByIdAsync(ISqlConnection db, int id)
    {
        var row = await db.QuerySingleOrDefaultAsync<NeighbourhoodRow>(GetByIdSql, new { Id = id });
        if (row is null)
            return null;

        var neighbourhood = new Neighbourhood(row.Name, new CityId(row.CityId));
        neighbourhood.SetAssignedId(new NeighbourhoodId(row.Id));
        neighbourhood.SetRowVersion(row.RowVersion);
        return neighbourhood;
    }

    public Task<long> GetRowVersionAsync(ISqlConnection db, int id) =>
        db.ExecuteScalarAsync<long>(
            "SELECT xmin::text::bigint FROM Neighbourhoods WHERE Id = @Id",
            new { Id = id });

    public object ToInsertParameters(Neighbourhood entity) => new
    {
        entity.Name,
        CityId = entity.CityId.Value,
    };

    public object ToUpdateParameters(Neighbourhood entity) => new
    {
        Id = entity.Id.Value,
        entity.Name,
        entity.RowVersion,
    };

    public object ToDeleteParameters(Neighbourhood entity, string? deletedBy) => new
    {
        Id = entity.Id.Value,
        entity.RowVersion,
        DeletedBy = deletedBy,
    };
}
