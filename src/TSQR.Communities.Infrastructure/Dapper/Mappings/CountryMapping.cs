namespace TSQR.Communities.Infrastructure.Dapper.Mappings;

public sealed class CountryMapping : ISqlEntityMapping<Country>
{
    public string TableName => "Countries";
    public string InsertSql => "INSERT INTO Countries (Name, Code) VALUES (@Name, @Code) RETURNING Id";
    public string UpdateSql => "UPDATE Countries SET Name = @Name, Code = @Code WHERE Id = @Id";
    public string DeleteSql => "DELETE FROM Countries WHERE Id = @Id";

    public async Task<Country?> GetByIdAsync(ISqlConnection db, int id)
    {
        return await db.QuerySingleOrDefaultAsync<Country>("SELECT * FROM Countries WHERE Id = @Id", new { Id = id });
    }

    public object ToInsertParameters(Country entity) => new { entity.Name, entity.Code };
    public object ToUpdateParameters(Country entity) => new { Id = entity.Id.Value, entity.Name, entity.Code };
}
