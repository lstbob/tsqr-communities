namespace TSQR.Communities.Application.Queries;

// Read-side lookups used to resolve an existing Country/City/Neighbourhood by name
// during quick registration, so the hierarchy is de-duplicated rather than
// re-created on every submission.
public interface IGeographyQueries
{
    Task<int?> FindCountryIdByNameAsync(string name, CancellationToken ct = default);
    Task<int?> FindCityIdByNameAsync(int countryId, string name, CancellationToken ct = default);
    Task<int?> FindNeighbourhoodIdByNameAsync(int cityId, string name, CancellationToken ct = default);
}
