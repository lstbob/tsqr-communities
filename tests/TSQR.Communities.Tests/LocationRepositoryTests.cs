using TSQR.Common.Errors;
using TSQR.Communities.Application.Queries;
using TSQR.Communities.Domain;
using TSQR.Communities.Domain.Aggregates.CityAggregate;
using TSQR.Communities.Domain.Aggregates.CountryAggregate;
using TSQR.Communities.Domain.Aggregates.LocationAggregate;
using TSQR.Communities.Domain.Aggregates.NeighbourhoodAggregate;
using TSQR.Communities.Domain.ValueObjects;
using TSQR.Communities.Infrastructure.Dapper;
using TSQR.Communities.Infrastructure.Dapper.Repositories;

namespace TSQR.Communities.Tests;

public sealed class LocationRepositoryTests
{
    [Fact]
    public async Task EnsureAsync_WhenInsertWins_UsesInsertedIds()
    {
        var connection = new FakeSqlConnection
        {
            InsertIds = new Queue<int?>(new int?[] { 42, 43, 44 }),
        };
        var geography = new FakeGeographyQueries
        {
            CountryResults = new Queue<CountryId?>(new CountryId?[] { null }),
            CityResults = new Queue<CityId?>(new CityId?[] { null }),
            NeighbourhoodResults = new Queue<NeighbourhoodId?>(new NeighbourhoodId?[] { null }),
        };
        var repository = CreateRepository(connection, geography);

        var result = await repository.EnsureAsync("Portugal", "Lisbon", "Alfama");

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value.Country.Id.Value);
        Assert.Equal(43, result.Value.City.Id.Value);
        Assert.Equal(44, result.Value.Neighbourhood.Id.Value);
        Assert.Equal(1, geography.CountryCalls);
        Assert.Equal(1, geography.CityCalls);
        Assert.Equal(1, geography.NeighbourhoodCalls);
        Assert.Equal(3, connection.InsertSqls.Count);
        Assert.Contains(connection.InsertSqls, sql => sql.Contains("INSERT INTO Countries"));
        Assert.Contains(connection.InsertSqls, sql => sql.Contains("INSERT INTO Cities"));
        Assert.Contains(connection.InsertSqls, sql => sql.Contains("INSERT INTO Neighbourhoods"));
        Assert.All(connection.InsertSqls, sql =>
        {
            Assert.Contains("ON CONFLICT DO NOTHING", sql);
            Assert.Contains("RETURNING Id", sql);
        });
    }

    [Fact]
    public async Task EnsureAsync_WhenHierarchyExists_DoesNotInsert()
    {
        var connection = new FakeSqlConnection();
        var geography = new FakeGeographyQueries
        {
            CountryResults = new Queue<CountryId?>(new CountryId?[] { new(42) }),
            CityResults = new Queue<CityId?>(new CityId?[] { new(43) }),
            NeighbourhoodResults = new Queue<NeighbourhoodId?>(new NeighbourhoodId?[] { new(44) }),
        };
        var repository = CreateRepository(connection, geography);

        var result = await repository.EnsureAsync("Portugal", "Lisbon", "Alfama");

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value.Country.Id.Value);
        Assert.Equal(43, result.Value.City.Id.Value);
        Assert.Equal(44, result.Value.Neighbourhood.Id.Value);
        Assert.Equal(1, geography.CountryCalls);
        Assert.Equal(1, geography.CityCalls);
        Assert.Equal(1, geography.NeighbourhoodCalls);
        Assert.Empty(connection.InsertSqls);
    }

    [Fact]
    public async Task EnsureAsync_WhenConcurrentInsertWins_ReusesExistingIds()
    {
        var connection = new FakeSqlConnection
        {
            InsertIds = new Queue<int?>(new int?[] { null, null, null }),
        };
        var geography = new FakeGeographyQueries
        {
            CountryResults = new Queue<CountryId?>(
                new CountryId?[] { null, new CountryId(42) }),
            CityResults = new Queue<CityId?>(
                new CityId?[] { null, new CityId(43) }),
            NeighbourhoodResults = new Queue<NeighbourhoodId?>(
                new NeighbourhoodId?[] { null, new NeighbourhoodId(44) }),
        };
        var repository = CreateRepository(connection, geography);

        var result = await repository.EnsureAsync("Portugal", "Lisbon", "Alfama");

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value.Country.Id.Value);
        Assert.Equal(43, result.Value.City.Id.Value);
        Assert.Equal(44, result.Value.Neighbourhood.Id.Value);
        Assert.Equal(2, geography.CountryCalls);
        Assert.Equal(2, geography.CityCalls);
        Assert.Equal(2, geography.NeighbourhoodCalls);
        Assert.Equal(3, connection.InsertSqls.Count);
    }

    [Fact]
    public async Task EnsureAsync_WhenCountryCodeConflicts_ReturnsValidationError()
    {
        var connection = new FakeSqlConnection
        {
            InsertIds = new Queue<int?>(new int?[] { null }),
        };
        var geography = new FakeGeographyQueries
        {
            CountryResults = new Queue<CountryId?>(new CountryId?[] { null, null }),
        };
        var repository = CreateRepository(connection, geography);

        var result = await repository.EnsureAsync("Portugal", "Lisbon", "Alfama");

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("CountryCodeConflict", error.Code);
        Assert.Equal(2, geography.CountryCalls);
        Assert.Equal(0, geography.CityCalls);
        Assert.Equal(0, geography.NeighbourhoodCalls);
        Assert.Single(connection.InsertSqls);
    }

    private static LocationRepository CreateRepository(
        FakeSqlConnection connection,
        FakeGeographyQueries geography)
    {
        var country = new Country("Portugal", CountryCode.Create("PT").Value);
        country.SetAssignedId(new CountryId(42));
        var city = new City("Lisbon", country.Id);
        city.SetAssignedId(new CityId(43));
        var neighbourhood = new Neighbourhood("Alfama", city.Id);
        neighbourhood.SetAssignedId(new NeighbourhoodId(44));

        return new LocationRepository(
            new FakeSqlUnitOfWork(connection),
            new FakeMapping<Country>(country),
            new FakeMapping<City>(city),
            new FakeMapping<Neighbourhood>(neighbourhood),
            geography);
    }

    private sealed class FakeGeographyQueries : IGeographyQueries
    {
        public Queue<CountryId?> CountryResults { get; init; } = new();
        public Queue<CityId?> CityResults { get; init; } = new();
        public Queue<NeighbourhoodId?> NeighbourhoodResults { get; init; } = new();

        public int CountryCalls { get; private set; }
        public int CityCalls { get; private set; }
        public int NeighbourhoodCalls { get; private set; }

        public Task<CountryId?> FindCountryIdByNameAsync(
            string name, CancellationToken ct = default)
        {
            CountryCalls++;
            return Task.FromResult(
                CountryResults.Count > 0 ? CountryResults.Dequeue() : null);
        }

        public Task<CityId?> FindCityIdByNameAsync(
            CountryId countryId, string name, CancellationToken ct = default)
        {
            CityCalls++;
            return Task.FromResult(
                CityResults.Count > 0 ? CityResults.Dequeue() : null);
        }

        public Task<NeighbourhoodId?> FindNeighbourhoodIdByNameAsync(
            CityId cityId, string name, CancellationToken ct = default)
        {
            NeighbourhoodCalls++;
            return Task.FromResult(
                NeighbourhoodResults.Count > 0 ? NeighbourhoodResults.Dequeue() : null);
        }
    }

    private sealed class FakeSqlUnitOfWork(ISqlConnection connection) : ISqlUnitOfWork
    {
        public ISqlConnection Connection { get; } = connection;

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(0);
    }

    private sealed class FakeSqlConnection : ISqlConnection
    {
        public Queue<int?> InsertIds { get; init; } = new();
        public List<string> InsertSqls { get; } = [];

        public Task<T> ExecuteScalarAsync<T>(string sql, object? parameters = null)
        {
            if (!sql.Contains("INSERT INTO", StringComparison.Ordinal))
                throw new InvalidOperationException($"Unexpected scalar SQL: {sql}");

            InsertSqls.Add(sql);
            var id = InsertIds.Count > 0 ? InsertIds.Dequeue() : null;
            return Task.FromResult((T)(object?)id!);
        }

        public Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null) =>
            Task.FromResult(Enumerable.Empty<T>());

        public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? parameters = null) =>
            Task.FromResult(default(T));

        public Task<int> ExecuteAsync(string sql, object? parameters = null) =>
            Task.FromResult(1);

        public IEnumerable<T> Query<T>(string sql, object? parameters = null) => [];

        public T? QuerySingleOrDefault<T>(string sql, object? parameters = null) => default;

        public T ExecuteScalar<T>(string sql, object? parameters = null) =>
            throw new NotSupportedException();

        public int Execute(string sql, object? parameters = null) => 1;

        public void Dispose() { }
    }

    private sealed class FakeMapping<T>(T entity) : ISqlEntityMapping<T>
        where T : class
    {
        public string TableName => typeof(T).Name;
        public string InsertSql => string.Empty;
        public string GetByIdSql => string.Empty;
        public string UpdateSql => string.Empty;
        public string DeleteSql => string.Empty;

        public Task<T?> GetByIdAsync(ISqlConnection db, int id) =>
            Task.FromResult<T?>(entity);

        public Task<long> GetRowVersionAsync(ISqlConnection db, int id) =>
            Task.FromResult(1L);

        public object ToInsertParameters(T entity) => new();
        public object ToUpdateParameters(T entity) => new();
        public object ToDeleteParameters(T entity, string? deletedBy) => new();
    }
}
