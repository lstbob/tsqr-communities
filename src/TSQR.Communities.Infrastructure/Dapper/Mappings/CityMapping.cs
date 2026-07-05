namespace TSQR.Communities.Infrastructure.Dapper.Mappings;

public sealed class CityMapping : ISqlEntityMapping<City>
{
    public string TableName => "Cities";
    public string InsertSql => "INSERT INTO Cities (Name, CountryId) VALUES (@Name, @CountryId) RETURNING Id";
    public string UpdateSql => "UPDATE Cities SET Name = @Name WHERE Id = @Id";
    public string DeleteSql => "DELETE FROM Cities WHERE Id = @Id";

    public async Task<City?> GetByIdAsync(ISqlConnection db, int id)
    {
        return await db.QuerySingleOrDefaultAsync<City>("SELECT * FROM Cities WHERE Id = @Id", new { Id = id });
    }

    public object ToInsertParameters(City entity) => new { entity.Name, entity.CountryId };
    public object ToUpdateParameters(City entity) => new { Id = entity.Id.Value, entity.Name };
}
