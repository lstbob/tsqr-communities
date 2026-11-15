namespace TSQR.Communities.Application.Queries;

// Read-side lookups used to resolve an existing Country/City/Neighbourhood by name
// during quick registration, so the hierarchy is de-duplicated rather than
// re-created on every submission.
public interface IGeographyQueries
{
    Task<CountryId?> FindCountryIdByNameAsync(string name, CancellationToken ct = default);
    Task<CityId?> FindCityIdByNameAsync(CountryId countryId, string name, CancellationToken ct = default);
    Task<NeighbourhoodId?> FindNeighbourhoodIdByNameAsync(CityId cityId, string name, CancellationToken ct = default);
}
