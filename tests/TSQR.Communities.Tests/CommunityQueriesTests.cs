using TSQR.Communities.Application.Queries;
using TSQR.Communities.Infrastructure.Dapper;
using TSQR.Communities.Infrastructure.Dapper.Queries;

namespace TSQR.Communities.Tests;

public sealed class CommunityQueriesTests
{
    [Fact]
    public async Task GetCountriesAsync_ReturnsPagedRowsAndFiltersDeletedRows()
    {
        var row = new CountryListItem(1, "Bulgaria", "BG");
        var connection = new FakeSqlConnection
        {
            ScalarResult = 1,
            Rows = new[] { row },
        };

        var result = await Create(connection).GetCountriesAsync(2, 10);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal(2, result.Page);
        Assert.Equal(10, result.PageSize);
        Assert.Same(row, Assert.Single(result.Items));
        Assert.Contains("DeletedAt IS NULL", connection.LastSql);
        Assert.Contains("OFFSET @offset LIMIT @pageSize", connection.LastSql);
        Assert.Equal(10L, ReadParameter<long>(connection.LastParameters!, "offset"));
        Assert.Equal(10, ReadParameter<int>(connection.LastParameters!, "pageSize"));
    }

    [Fact]
    public async Task GetCitiesAsync_FiltersByCountryAndSoftDeletes()
    {
        var row = new CityListItem(2, "Sofia", 1);
        var connection = new FakeSqlConnection
        {
            ScalarResult = 1,
            Rows = new[] { row },
        };

        var result = await Create(connection).GetCitiesAsync(1, 1, 50);

        Assert.Same(row, Assert.Single(result.Items));
        Assert.Contains("c.DeletedAt IS NULL", connection.LastSql);
        Assert.Contains("co.DeletedAt IS NULL", connection.LastSql);
        Assert.Equal(1, ReadParameter<int?>(connection.LastParameters!, "countryId"));
    }

    [Fact]
    public async Task GetNeighbourhoodsAsync_FiltersByCityAndSoftDeletes()
    {
        var row = new NeighbourhoodListItem(3, "Lozenets", 2);
        var connection = new FakeSqlConnection
        {
            ScalarResult = 1,
            Rows = new[] { row },
        };

        var result = await Create(connection).GetNeighbourhoodsAsync(2, 1, 50);

        Assert.Same(row, Assert.Single(result.Items));
        Assert.Contains("n.DeletedAt IS NULL", connection.LastSql);
        Assert.Contains("ci.DeletedAt IS NULL", connection.LastSql);
        Assert.Contains("co.DeletedAt IS NULL", connection.LastSql);
        Assert.Equal(2, ReadParameter<int?>(connection.LastParameters!, "cityId"));
    }

    [Fact]
    public async Task GetCommunitiesAsync_AppliesFiltersAndPaging()
    {
        var row = new CommunityListItem(
            4, "Sofia Community", "sofia-community", null, null,
            2, "Active", "Lozenets", "Sofia", "Bulgaria");
        var connection = new FakeSqlConnection
        {
            ScalarResult = 1,
            Rows = new[] { row },
        };

        var result = await Create(connection).GetCommunitiesAsync(
            "Bulgaria", "Sofia", 2, 1, 25);

        Assert.Same(row, Assert.Single(result.Items));
        Assert.Contains("c.DeletedAt IS NULL", connection.LastSql);
        Assert.Contains("n.DeletedAt IS NULL", connection.LastSql);
        Assert.Contains("ci.DeletedAt IS NULL", connection.LastSql);
        Assert.Contains("co.DeletedAt IS NULL", connection.LastSql);
        Assert.Contains("co.Name ILIKE", connection.LastSql);
        Assert.Contains("ci.Name ILIKE", connection.LastSql);
        Assert.Contains("c.Status = @status", connection.LastSql);
        Assert.Equal("Bulgaria", ReadParameter<string>(connection.LastParameters!, "country"));
        Assert.Equal("Sofia", ReadParameter<string>(connection.LastParameters!, "city"));
        Assert.Equal(2, ReadParameter<int?>(connection.LastParameters!, "status"));
        Assert.Equal(25, ReadParameter<int>(connection.LastParameters!, "pageSize"));
    }

    [Fact]
    public async Task GetCommunityByIdAsync_ReturnsDetailOrNull()
    {
        var detail = new CommunityDetail(
            5, 6, "Sofia Community", "sofia-community", "Description",
            "hello@example.com", "123", 2, "Active",
            DateTime.UtcNow, "Lozenets", "Sofia", "Bulgaria");
        var found = new FakeSqlConnection { SingleResult = detail };
        var missing = new FakeSqlConnection();

        Assert.Same(detail, await Create(found).GetCommunityByIdAsync(5));
        Assert.Null(await Create(missing).GetCommunityByIdAsync(5));
        Assert.Contains("c.DeletedAt IS NULL", found.LastSql);
        Assert.Contains("n.DeletedAt IS NULL", found.LastSql);
        Assert.Contains("ci.DeletedAt IS NULL", found.LastSql);
        Assert.Contains("co.DeletedAt IS NULL", found.LastSql);
    }

    private static CommunityQueries Create(FakeSqlConnection connection) =>
        new(new FakeSqlUnitOfWork(connection));

    private static T ReadParameter<T>(object parameters, string name) =>
        (T)parameters.GetType().GetProperty(name)!.GetValue(parameters)!;

    private sealed class FakeSqlUnitOfWork(ISqlConnection connection) : ISqlUnitOfWork
    {
        public ISqlConnection Connection { get; } = connection;

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(0);
    }

    private sealed class FakeSqlConnection : ISqlConnection
    {
        public int ScalarResult { get; init; }
        public object? Rows { get; init; }
        public object? SingleResult { get; init; }
        public string? LastSql { get; private set; }
        public object? LastParameters { get; private set; }

        public Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null)
        {
            Record(sql, parameters);
            return Task.FromResult(
                Rows is IEnumerable<T> rows ? rows : Enumerable.Empty<T>());
        }

        public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? parameters = null)
        {
            Record(sql, parameters);
            return Task.FromResult(SingleResult is T value ? value : default);
        }

        public Task<T> ExecuteScalarAsync<T>(string sql, object? parameters = null)
        {
            Record(sql, parameters);
            return Task.FromResult((T)(object)ScalarResult);
        }

        public Task<int> ExecuteAsync(string sql, object? parameters = null) =>
            Task.FromResult(0);

        public IEnumerable<T> Query<T>(string sql, object? parameters = null) => [];

        public T? QuerySingleOrDefault<T>(string sql, object? parameters = null) => default;

        public T ExecuteScalar<T>(string sql, object? parameters = null) => default!;

        public int Execute(string sql, object? parameters = null) => 0;

        private void Record(string sql, object? parameters)
        {
            LastSql = sql;
            LastParameters = parameters;
        }

        public void Dispose() { }
    }
}
