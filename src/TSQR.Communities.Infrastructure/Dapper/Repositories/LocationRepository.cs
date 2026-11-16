namespace TSQR.Communities.Infrastructure.Dapper.Repositories;

public sealed class LocationRepository(
    ISqlUnitOfWork uow,
    ISqlEntityMapping<Country> countryMapping,
    ISqlEntityMapping<City> cityMapping,
    ISqlEntityMapping<Neighbourhood> neighbourhoodMapping,
    IGeographyQueries geography)
    : ILocationRepository
{
    public IUnitOfWork UnitOfWork => uow;

    public async Task<Location?> GetByNeighbourhoodIdAsync(
        NeighbourhoodId id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var neighbourhood = await neighbourhoodMapping.GetByIdAsync(
            uow.Connection, id.Value);
        if (neighbourhood is null)
            return null;

        var city = await cityMapping.GetByIdAsync(
            uow.Connection, neighbourhood.CityId.Value);
        if (city is null)
            return null;

        var country = await countryMapping.GetByIdAsync(
            uow.Connection, city.CountryId.Value);
        if (country is null)
            return null;

        return new Location(country, city, neighbourhood);
    }

    public async Task<Country> AddCountryAsync(
        string name,
        CountryCode code,
        CancellationToken cancellationToken = default)
    {
        var country = new Country(name, code);
        await AddEntityAsync<Country, CountryId>(country, countryMapping, cancellationToken);
        return country;
    }

    public async Task<City> AddCityAsync(
        string name,
        CountryId countryId,
        CancellationToken cancellationToken = default)
    {
        var city = new City(name, countryId);
        await AddEntityAsync<City, CityId>(city, cityMapping, cancellationToken);
        return city;
    }

    public async Task<Neighbourhood> AddNeighbourhoodAsync(
        string name,
        CityId cityId,
        CancellationToken cancellationToken = default)
    {
        var neighbourhood = new Neighbourhood(name, cityId);
        await AddEntityAsync<Neighbourhood, NeighbourhoodId>(
            neighbourhood, neighbourhoodMapping, cancellationToken);
        return neighbourhood;
    }

    public async Task<Result<Location>> EnsureAsync(
        string countryName,
        string cityName,
        string neighbourhoodName,
        CancellationToken cancellationToken = default)
    {
        countryName = countryName.Trim();
        cityName = cityName.Trim();
        neighbourhoodName = neighbourhoodName.Trim();

        if (countryName.Length == 0 || cityName.Length == 0 || neighbourhoodName.Length == 0)
            return Result<Location>.Failure(
                new ValidationError("InvalidLocation", "Country, city and neighbourhood are required."));

        var countryId = await geography.FindCountryIdByNameAsync(countryName, cancellationToken);
        if (countryId is null)
        {
            var codeResult = CountryCode.FromName(countryName);
            if (codeResult.IsFailure)
                return Result<Location>.Failure(codeResult.Error);

            var country = await AddCountryAsync(
                countryName, codeResult.Value, cancellationToken);
            countryId = country.Id;
        }

        var cityId = await geography.FindCityIdByNameAsync(
            countryId, cityName, cancellationToken);
        if (cityId is null)
        {
            var city = await AddCityAsync(cityName, countryId, cancellationToken);
            cityId = city.Id;
        }

        var neighbourhoodId = await geography.FindNeighbourhoodIdByNameAsync(
            cityId, neighbourhoodName, cancellationToken);
        if (neighbourhoodId is null)
        {
            var neighbourhood = await AddNeighbourhoodAsync(
                neighbourhoodName, cityId, cancellationToken);
            neighbourhoodId = neighbourhood.Id;
        }

        var location = await GetByNeighbourhoodIdAsync(neighbourhoodId, cancellationToken);
        return location is null
            ? Result<Location>.Failure(
                new DomainError("LocationNotFound", "The location hierarchy could not be loaded."))
            : Result<Location>.Success(location);
    }

    private async Task AddEntityAsync<TEntity, TId>(
        TEntity entity,
        ISqlEntityMapping<TEntity> mapping,
        CancellationToken cancellationToken)
        where TEntity : Entity<TId>
        where TId : ValueObject
    {
        cancellationToken.ThrowIfCancellationRequested();

        var db = uow.Connection;
        var id = await db.ExecuteScalarAsync<int>(
            mapping.InsertSql,
            mapping.ToInsertParameters(entity));

        entity.SetAssignedId((TId)Activator.CreateInstance(typeof(TId), [id])!);
        entity.SetRowVersion(await mapping.GetRowVersionAsync(db, id));
    }
}
