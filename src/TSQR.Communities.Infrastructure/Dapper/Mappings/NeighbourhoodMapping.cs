namespace TSQR.Communities.Infrastructure.Dapper.Mappings;

public sealed class NeighbourhoodMapping : ISqlEntityMapping<Neighbourhood>
{
    public string TableName => "Neighbourhoods";
    public string InsertSql => "INSERT INTO Neighbourhoods (Name, CityId) VALUES (@Name, @CityId) RETURNING Id";
    public string UpdateSql => "UPDATE Neighbourhoods SET Name = @Name WHERE Id = @Id";
    public string DeleteSql => "DELETE FROM Neighbourhoods WHERE Id = @Id";

    public async Task<Neighbourhood?> GetByIdAsync(ISqlConnection db, int id)
    {
        return await db.QuerySingleOrDefaultAsync<Neighbourhood>("SELECT * FROM Neighbourhoods WHERE Id = @Id", new { Id = id });
    }

    public object ToInsertParameters(Neighbourhood entity) => new { entity.Name, entity.CityId };
    public object ToUpdateParameters(Neighbourhood entity) => new { Id = entity.Id.Value, entity.Name };
}
