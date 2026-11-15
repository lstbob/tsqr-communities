using TSQR.Communities.Domain.Aggregates.CommunityAggregate;
using TSQR.Communities.Infrastructure.Dapper;
using TSQR.Communities.Infrastructure.Dapper.Mappings;

namespace TSQR.Communities.Tests;

public sealed class MappingHydrationTests
{
    [Fact]
    public async Task CountryMapping_RestoresIdAndRowVersion()
    {
        var row = new CountryRow
        {
            Id = 7,
            Name = "Portugal",
            Code = "PT",
            RowVersion = 99,
        };

        var country = await new CountryMapping().GetByIdAsync(new StubSqlConnection(row), 7);

        Assert.NotNull(country);
        Assert.Equal(7, country.Id.Value);
        Assert.Equal("Portugal", country.Name);
        Assert.Equal("PT", country.Code.Value);
        Assert.Equal(99, country.RowVersion);
    }

    [Fact]
    public async Task CommunityMapping_RestoresPersistedLifecycleAndRowVersion()
    {
        var createdAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var row = new CommunityRow
        {
            Id = 11,
            NeighbourhoodId = 23,
            Name = "Persisted Name",
            Slug = "persisted-slug",
            Description = "Description",
            ContactEmail = "hello@example.com",
            ContactPhone = "123",
            Status = (int)CommunityStatus.Suspended,
            CreatedAt = createdAt,
            RowVersion = 1234,
        };

        var community = await new CommunityMapping().GetByIdAsync(new StubSqlConnection(row), 11);

        Assert.NotNull(community);
        Assert.Equal(11, community.Id.Value);
        Assert.Equal(23, community.NeighbourhoodId.Value);
        Assert.Equal("Persisted Name", community.Name);
        Assert.Equal("persisted-slug", community.Slug);
        Assert.Equal(CommunityStatus.Suspended, community.Status);
        Assert.Equal(createdAt, community.CreatedAt);
        Assert.Equal(1234, community.RowVersion);
    }

    private sealed class StubSqlConnection(object? row) : ISqlConnection
    {
        public Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null) =>
            Task.FromResult(Enumerable.Empty<T>());

        public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? parameters = null) =>
            Task.FromResult(row is T value ? value : default);

        public Task<T> ExecuteScalarAsync<T>(string sql, object? parameters = null) =>
            Task.FromResult(default(T)!);

        public Task<int> ExecuteAsync(string sql, object? parameters = null) =>
            Task.FromResult(0);

        public IEnumerable<T> Query<T>(string sql, object? parameters = null) => [];

        public T? QuerySingleOrDefault<T>(string sql, object? parameters = null) =>
            row is T value ? value : default;

        public T ExecuteScalar<T>(string sql, object? parameters = null) =>
            default!;

        public int Execute(string sql, object? parameters = null) => 0;

        public void Dispose() { }
    }
}
