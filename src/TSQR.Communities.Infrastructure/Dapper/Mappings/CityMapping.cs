namespace TSQR.Communities.Infrastructure.Dapper.Mappings;

internal sealed record CityRow
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public int CountryId { get; init; }
    public long RowVersion { get; init; }
}

public sealed class CityMapping : ISqlEntityMapping<City>
{
    public string TableName => "Cities";

    public string InsertSql =>
        "INSERT INTO Cities (Name, CountryId) VALUES (@Name, @CountryId) RETURNING Id";

    public string GetByIdSql =>
        @"SELECT Id, Name, CountryId, xmin::text::bigint AS RowVersion
          FROM Cities
          WHERE Id = @Id AND DeletedAt IS NULL";

    public string UpdateSql =>
        @"UPDATE Cities
          SET Name = @Name
          WHERE Id = @Id AND DeletedAt IS NULL AND xmin::text::bigint = @RowVersion
          RETURNING xmin::text::bigint";

    public string DeleteSql =>
        @"UPDATE Cities
          SET DeletedAt = NOW(), DeletedBy = @DeletedBy
          WHERE Id = @Id AND DeletedAt IS NULL AND xmin::text::bigint = @RowVersion";

    public async Task<City?> GetByIdAsync(ISqlConnection db, int id)
    {
        var row = await db.QuerySingleOrDefaultAsync<CityRow>(GetByIdSql, new { Id = id });
        if (row is null)
            return null;

        var city = new City(row.Name, new CountryId(row.CountryId));
        city.SetAssignedId(new CityId(row.Id));
        city.SetRowVersion(row.RowVersion);
        return city;
    }

    public Task<long> GetRowVersionAsync(ISqlConnection db, int id) =>
        db.ExecuteScalarAsync<long>(
            "SELECT xmin::text::bigint FROM Cities WHERE Id = @Id",
            new { Id = id });

    public object ToInsertParameters(City entity) => new
    {
        entity.Name,
        CountryId = entity.CountryId.Value,
    };

    public object ToUpdateParameters(City entity) => new
    {
        Id = entity.Id.Value,
        entity.Name,
        entity.RowVersion,
    };

    public object ToDeleteParameters(City entity, string? deletedBy) => new
    {
        Id = entity.Id.Value,
        entity.RowVersion,
        DeletedBy = deletedBy,
    };
}
