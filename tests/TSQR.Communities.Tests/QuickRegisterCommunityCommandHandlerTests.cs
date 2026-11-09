using TSQR.Common.Errors;
using TSQR.Common.Results;
using TSQR.Communities.Application.CommunityCommands;
using TSQR.Communities.Application.Queries;
using TSQR.Communities.Domain;
using TSQR.Communities.Domain.Aggregates.CityAggregate;
using TSQR.Communities.Domain.Aggregates.CommunityAggregate;
using TSQR.Communities.Domain.Aggregates.CountryAggregate;
using TSQR.Communities.Domain.Aggregates.NeighbourhoodAggregate;

namespace TSQR.Communities.Tests;

public class QuickRegisterCommunityCommandHandlerTests
{
    [Fact]
    public async Task ExecuteAsync_EmptyLocation_ReturnsValidationErrorWithoutTouchingRepositories()
    {
        var uow = new FakeUnitOfWork();
        var countries = new FakeRepository<Country, CountryId>(uow);
        var cities = new FakeRepository<City, CityId>(uow);
        var neighbourhoods = new FakeRepository<Neighbourhood, NeighbourhoodId>(uow);
        var communities = new FakeRepository<Community, CommunityId>(uow);
        var geography = new FakeGeographyQueries();
        var handler = new QuickRegisterCommunityCommandHandler(
            countries, cities, neighbourhoods, communities, geography);

        var result = await handler.ExecuteAsync(
            new QuickRegisterCommunityCommand("  ", "Lisbon", "Alfama", "Name", "Description", null, null));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("InvalidLocation", error.Code);
        Assert.Equal("Country, city and neighbourhood are required.", error.Message);
        Assert.Empty(countries.Items);
        Assert.Empty(cities.Items);
        Assert.Empty(neighbourhoods.Items);
        Assert.Empty(communities.Items);
        Assert.Equal(0, uow.SaveCount);
        Assert.Equal(0, geography.CountryCalls);
    }

    [Fact]
    public async Task ExecuteAsync_ExistingGeography_CreatesCommunityOnce()
    {
        var uow = new FakeUnitOfWork();
        var countries = new FakeRepository<Country, CountryId>(uow);
        var cities = new FakeRepository<City, CityId>(uow);
        var neighbourhoods = new FakeRepository<Neighbourhood, NeighbourhoodId>(uow);
        var communities = new FakeRepository<Community, CommunityId>(uow);
        var geography = new FakeGeographyQueries
        {
            CountryId = 10,
            CityId = 20,
            NeighbourhoodId = 30,
        };
        var handler = new QuickRegisterCommunityCommandHandler(
            countries, cities, neighbourhoods, communities, geography);

        var result = await handler.ExecuteAsync(
            new QuickRegisterCommunityCommand(
                " Portugal ", " Lisbon ", " Alfama ", "Foo Bar", "A community", null, null));

        Assert.True(result.IsSuccess);
        var community = Assert.Single(communities.Items);
        Assert.Equal(30, community.NeighbourhoodId);
        Assert.Equal("Foo Bar", community.Name);
        Assert.Equal("foo-bar", community.Slug);
        Assert.Equal(CommunityStatus.PendingConfirmation, community.Status);
        Assert.Empty(countries.Items);
        Assert.Empty(cities.Items);
        Assert.Empty(neighbourhoods.Items);
        Assert.Equal(1, uow.SaveCount);
        Assert.Equal(1, geography.CountryCalls);
        Assert.Equal(1, geography.CityCalls);
        Assert.Equal(1, geography.NeighbourhoodCalls);
    }

    [Fact]
    public async Task ExecuteAsync_NewGeography_CreatesHierarchyAndCommitsOnce()
    {
        var uow = new FakeUnitOfWork();
        var countries = new FakeRepository<Country, CountryId>(uow);
        var cities = new FakeRepository<City, CityId>(uow);
        var neighbourhoods = new FakeRepository<Neighbourhood, NeighbourhoodId>(uow);
        var communities = new FakeRepository<Community, CommunityId>(uow);
        var geography = new FakeGeographyQueries();
        var handler = new QuickRegisterCommunityCommandHandler(
            countries, cities, neighbourhoods, communities, geography);

        var result = await handler.ExecuteAsync(
            new QuickRegisterCommunityCommand(
                "Portugal", "Lisbon", "Alfama", "Foo Bar", "A community", null, null));

        Assert.True(result.IsSuccess);
        Assert.Single(countries.Items);
        Assert.Single(cities.Items);
        Assert.Single(neighbourhoods.Items);
        Assert.Single(communities.Items);
        Assert.Equal(1, uow.SaveCount);
    }

    private sealed class FakeRepository<TAggregateRoot, TId>(FakeUnitOfWork uow)
        : IRepository<TAggregateRoot, TId>
        where TAggregateRoot : class, IAggregateRoot
    {
        public List<TAggregateRoot> Items { get; } = [];

        public IUnitOfWork UnitOfWork { get; } = uow;

        public Task<TAggregateRoot?> GetByIdAsync(
            TId id, CancellationToken cancellationToken = default) =>
            Task.FromResult<TAggregateRoot?>(null);

        public Task AddAsync(
            TAggregateRoot entity, CancellationToken cancellationToken = default)
        {
            Items.Add(entity);
            return Task.CompletedTask;
        }

        public void Update(TAggregateRoot entity) { }

        public void Delete(TAggregateRoot entity, string? deletedBy = null) => Items.Remove(entity);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCount { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCount++;
            return Task.FromResult(1);
        }
    }

    private sealed class FakeGeographyQueries : IGeographyQueries
    {
        public int? CountryId { get; init; }
        public int? CityId { get; init; }
        public int? NeighbourhoodId { get; init; }
        public int CountryCalls { get; private set; }
        public int CityCalls { get; private set; }
        public int NeighbourhoodCalls { get; private set; }

        public Task<int?> FindCountryIdByNameAsync(
            string name, CancellationToken cancellationToken = default)
        {
            CountryCalls++;
            return Task.FromResult(CountryId);
        }

        public Task<int?> FindCityIdByNameAsync(
            int countryId, string name, CancellationToken cancellationToken = default)
        {
            CityCalls++;
            return Task.FromResult(CityId);
        }

        public Task<int?> FindNeighbourhoodIdByNameAsync(
            int cityId, string name, CancellationToken cancellationToken = default)
        {
            NeighbourhoodCalls++;
            return Task.FromResult(NeighbourhoodId);
        }
    }
}
