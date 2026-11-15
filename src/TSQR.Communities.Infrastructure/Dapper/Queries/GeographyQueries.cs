namespace TSQR.Communities.Infrastructure.Dapper.Queries;

public sealed class GeographyQueries(ISqlUnitOfWork uow) : IGeographyQueries
{
    public async Task<CountryId?> FindCountryIdByNameAsync(
        string name,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var id = await uow.Connection.ExecuteScalarAsync<int?>(
            "SELECT Id FROM Countries WHERE DeletedAt IS NULL AND LOWER(Name) = LOWER(@name) LIMIT 1",
            new { name });

        return id is null ? null : new CountryId(id.Value);
    }

    public async Task<CityId?> FindCityIdByNameAsync(
        CountryId countryId,
        string name,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var id = await uow.Connection.ExecuteScalarAsync<int?>(
            @"SELECT Id FROM Cities
              WHERE DeletedAt IS NULL
                AND CountryId = @countryId
                AND LOWER(Name) = LOWER(@name)
              LIMIT 1",
            new { countryId = countryId.Value, name });

        return id is null ? null : new CityId(id.Value);
    }

    public async Task<NeighbourhoodId?> FindNeighbourhoodIdByNameAsync(
        CityId cityId,
        string name,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var id = await uow.Connection.ExecuteScalarAsync<int?>(
            @"SELECT Id FROM Neighbourhoods
              WHERE DeletedAt IS NULL
                AND CityId = @cityId
                AND LOWER(Name) = LOWER(@name)
              LIMIT 1",
            new { cityId = cityId.Value, name });

        return id is null ? null : new NeighbourhoodId(id.Value);
    }
}
