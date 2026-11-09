namespace TSQR.Communities.Application.Queries;

/// <summary>
/// Read-side queries for the communities API. Controllers depend on this
/// interface instead of opening a database connection or writing SQL.
/// </summary>
public interface ICommunityQueries
{
    Task<PagedResult<CountryListItem>> GetCountriesAsync(
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task<PagedResult<CityListItem>> GetCitiesAsync(
        int? countryId,
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task<PagedResult<NeighbourhoodListItem>> GetNeighbourhoodsAsync(
        int? cityId,
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task<PagedResult<CommunityListItem>> GetCommunitiesAsync(
        string? country,
        string? city,
        int? status,
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task<CommunityDetail?> GetCommunityByIdAsync(
        int id,
        CancellationToken ct = default);
}
