namespace TSQR.Communities.Infrastructure.Dapper.Queries;

public sealed class GeographyQueries(ISqlUnitOfWork uow) : IGeographyQueries
{
    public async Task<int?> FindCountryIdByNameAsync(
        string name,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return await uow.Connection.ExecuteScalarAsync<int?>(
            "SELECT Id FROM Countries WHERE DeletedAt IS NULL AND LOWER(Name) = LOWER(@name) LIMIT 1",
            new { name });
    }

    public async Task<int?> FindCityIdByNameAsync(
        int countryId,
        string name,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return await uow.Connection.ExecuteScalarAsync<int?>(
            @"SELECT Id FROM Cities
              WHERE DeletedAt IS NULL
                AND CountryId = @countryId
                AND LOWER(Name) = LOWER(@name)
              LIMIT 1",
            new { countryId, name });
    }

    public async Task<int?> FindNeighbourhoodIdByNameAsync(
        int cityId,
        string name,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return await uow.Connection.ExecuteScalarAsync<int?>(
            @"SELECT Id FROM Neighbourhoods
              WHERE DeletedAt IS NULL
                AND CityId = @cityId
                AND LOWER(Name) = LOWER(@name)
              LIMIT 1",
            new { cityId, name });
    }
}
