namespace TSQR.Communities.Infrastructure.Dapper.Mappings;

internal sealed record CountryRow
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public long RowVersion { get; init; }
}

public sealed class CountryMapping : ISqlEntityMapping<Country>
{
    public string TableName => "Countries";

    public string InsertSql =>
        "INSERT INTO Countries (Name, Code) VALUES (@Name, @Code) RETURNING Id";

    public string GetByIdSql =>
        @"SELECT Id, Name, Code, xmin::text::bigint AS RowVersion
          FROM Countries
          WHERE Id = @Id AND DeletedAt IS NULL";

    public string UpdateSql =>
        @"UPDATE Countries
          SET Name = @Name, Code = @Code
          WHERE Id = @Id AND DeletedAt IS NULL AND xmin::text::bigint = @RowVersion
          RETURNING xmin::text::bigint";

    public string DeleteSql =>
        @"UPDATE Countries
          SET DeletedAt = NOW(), DeletedBy = @DeletedBy
          WHERE Id = @Id AND DeletedAt IS NULL AND xmin::text::bigint = @RowVersion";

    public async Task<Country?> GetByIdAsync(ISqlConnection db, int id)
    {
        var row = await db.QuerySingleOrDefaultAsync<CountryRow>(GetByIdSql, new { Id = id });
        if (row is null)
            return null;

        var country = new Country(row.Name, CountryCode.FromPersisted(row.Code));
        country.SetAssignedId(new CountryId(row.Id));
        country.SetRowVersion(row.RowVersion);
        return country;
    }

    public Task<long> GetRowVersionAsync(ISqlConnection db, int id) =>
        db.ExecuteScalarAsync<long>(
            "SELECT xmin::text::bigint FROM Countries WHERE Id = @Id",
            new { Id = id });

    public object ToInsertParameters(Country entity) => new
    {
        entity.Name,
        Code = entity.Code.Value,
    };

    public object ToUpdateParameters(Country entity) => new
    {
        Id = entity.Id.Value,
        entity.Name,
        Code = entity.Code.Value,
        entity.RowVersion,
    };

    public object ToDeleteParameters(Country entity, string? deletedBy) => new
    {
        Id = entity.Id.Value,
        entity.RowVersion,
        DeletedBy = deletedBy,
    };
}
