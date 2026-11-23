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

        var countryResult = await EnsureCountryAsync(countryName, cancellationToken);
        if (countryResult.IsFailure)
            return Result<Location>.Failure(countryResult.Error);

        var cityResult = await EnsureCityAsync(
            countryResult.Value, cityName, cancellationToken);
        if (cityResult.IsFailure)
            return Result<Location>.Failure(cityResult.Error);

        var neighbourhoodResult = await EnsureNeighbourhoodAsync(
            cityResult.Value, neighbourhoodName, cancellationToken);
        if (neighbourhoodResult.IsFailure)
            return Result<Location>.Failure(neighbourhoodResult.Error);

        var location = await GetByNeighbourhoodIdAsync(
            neighbourhoodResult.Value, cancellationToken);
        return location is null
            ? Result<Location>.Failure(
                new DomainError("LocationNotFound", "The location hierarchy could not be loaded."))
            : Result<Location>.Success(location);
    }

    private async Task<Result<CountryId>> EnsureCountryAsync(
        string name,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var existing = await geography.FindCountryIdByNameAsync(name, cancellationToken);
        if (existing is not null)
            return Result<CountryId>.Success(existing);

        var codeResult = CountryCode.FromName(name);
        if (codeResult.IsFailure)
            return Result<CountryId>.Failure(codeResult.Error);

        var code = codeResult.Value;
        var id = await uow.Connection.ExecuteScalarAsync<int?>(
            """
            INSERT INTO Countries (Name, Code)
            VALUES (@Name, @Code)
            ON CONFLICT DO NOTHING
            RETURNING Id
            """,
            new { Name = name, Code = code.Value });

        if (id is not null)
            return Result<CountryId>.Success(new CountryId(id.Value));

        // A concurrent registration inserted the country first. Re-read it
        // rather than aborting the transaction on a unique violation.
        var raced = await geography.FindCountryIdByNameAsync(name, cancellationToken);
        return raced is not null
            ? Result<CountryId>.Success(raced)
            : Result<CountryId>.Failure(new ValidationError(
                "CountryCodeConflict",
                $"A country with the generated code '{code.Value}' already exists."));
    }

    private async Task<Result<CityId>> EnsureCityAsync(
        CountryId countryId,
        string name,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var existing = await geography.FindCityIdByNameAsync(
            countryId, name, cancellationToken);
        if (existing is not null)
            return Result<CityId>.Success(existing);

        var id = await uow.Connection.ExecuteScalarAsync<int?>(
            """
            INSERT INTO Cities (Name, CountryId)
            VALUES (@Name, @CountryId)
            ON CONFLICT DO NOTHING
            RETURNING Id
            """,
            new { Name = name, CountryId = countryId.Value });

        if (id is not null)
            return Result<CityId>.Success(new CityId(id.Value));

        var raced = await geography.FindCityIdByNameAsync(
            countryId, name, cancellationToken);
        return raced is not null
            ? Result<CityId>.Success(raced)
            : Result<CityId>.Failure(new DomainError(
                "CityConflict",
                "The city could not be resolved after a concurrent insert."));
    }

    private async Task<Result<NeighbourhoodId>> EnsureNeighbourhoodAsync(
        CityId cityId,
        string name,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var existing = await geography.FindNeighbourhoodIdByNameAsync(
            cityId, name, cancellationToken);
        if (existing is not null)
            return Result<NeighbourhoodId>.Success(existing);

        var id = await uow.Connection.ExecuteScalarAsync<int?>(
            """
            INSERT INTO Neighbourhoods (Name, CityId)
            VALUES (@Name, @CityId)
            ON CONFLICT DO NOTHING
            RETURNING Id
            """,
            new { Name = name, CityId = cityId.Value });

        if (id is not null)
            return Result<NeighbourhoodId>.Success(new NeighbourhoodId(id.Value));

        var raced = await geography.FindNeighbourhoodIdByNameAsync(
            cityId, name, cancellationToken);
        return raced is not null
            ? Result<NeighbourhoodId>.Success(raced)
            : Result<NeighbourhoodId>.Failure(new DomainError(
                "NeighbourhoodConflict",
                "The neighbourhood could not be resolved after a concurrent insert."));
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
