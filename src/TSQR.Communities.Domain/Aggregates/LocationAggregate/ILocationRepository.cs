using TSQR.Communities.Domain.ValueObjects;

namespace TSQR.Communities.Domain.Aggregates.LocationAggregate;

/// <summary>
/// Persistence boundary for the location hierarchy. Countries, cities and
/// neighbourhoods are child entities of <see cref="Location"/>; callers no
/// longer need a separate repository for each lookup table.
/// </summary>
public interface ILocationRepository
{
    IUnitOfWork UnitOfWork { get; }

    Task<Location?> GetByNeighbourhoodIdAsync(
        NeighbourhoodId id,
        CancellationToken cancellationToken = default);

    Task<Country> AddCountryAsync(
        string name,
        CountryCode code,
        CancellationToken cancellationToken = default);

    Task<City> AddCityAsync(
        string name,
        CountryId countryId,
        CancellationToken cancellationToken = default);

    Task<Neighbourhood> AddNeighbourhoodAsync(
        string name,
        CityId cityId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds or creates the hierarchy path and returns the complete aggregate.
    /// </summary>
    Task<Result<Location>> EnsureAsync(
        string countryName,
        string cityName,
        string neighbourhoodName,
        CancellationToken cancellationToken = default);
}
