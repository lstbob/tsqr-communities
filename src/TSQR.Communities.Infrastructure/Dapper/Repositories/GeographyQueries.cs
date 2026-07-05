namespace TSQR.Communities.Infrastructure.Dapper.Repositories;

public sealed class GeographyQueries(string connectionString) : IGeographyQueries
{
    public async Task<int?> FindCountryIdByNameAsync(string name, CancellationToken ct = default)
    {
        using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct);
        return await conn.ExecuteScalarAsync<int?>(
            "SELECT Id FROM Countries WHERE LOWER(Name) = LOWER(@name) LIMIT 1", new { name });
    }

    public async Task<int?> FindCityIdByNameAsync(int countryId, string name, CancellationToken ct = default)
    {
        using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct);
        return await conn.ExecuteScalarAsync<int?>(
            "SELECT Id FROM Cities WHERE CountryId = @countryId AND LOWER(Name) = LOWER(@name) LIMIT 1",
            new { countryId, name });
    }

    public async Task<int?> FindNeighbourhoodIdByNameAsync(int cityId, string name, CancellationToken ct = default)
    {
        using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct);
        return await conn.ExecuteScalarAsync<int?>(
            "SELECT Id FROM Neighbourhoods WHERE CityId = @cityId AND LOWER(Name) = LOWER(@name) LIMIT 1",
            new { cityId, name });
    }
}
