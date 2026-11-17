using TSQR.Common.Errors;
using TSQR.Common.Results;
using TSQR.Communities.Application.CommunityCommands;
using TSQR.Communities.Application.Queries;
using TSQR.Communities.Domain;
using TSQR.Communities.Domain.Aggregates.CityAggregate;
using TSQR.Communities.Domain.Aggregates.CommunityAggregate;
using TSQR.Communities.Domain.Aggregates.CountryAggregate;
using TSQR.Communities.Domain.Aggregates.LocationAggregate;
using TSQR.Communities.Domain.Aggregates.NeighbourhoodAggregate;
using TSQR.Communities.Domain.ValueObjects;

namespace TSQR.Communities.Tests;

public class QuickRegisterCommunityCommandHandlerTests
{
    [Fact]
    public async Task ExecuteAsync_EmptyLocation_ReturnsValidationErrorWithoutTouchingRepositories()
    {
        var uow = new FakeUnitOfWork();
        var locations = new FakeLocationRepository(uow);
        var communities = new FakeRepository<Community, CommunityId>(uow);
        var slugs = new FakeCommunitySlugQueries();
        var handler = new QuickRegisterCommunityCommandHandler(locations, communities, slugs);

        var result = await handler.ExecuteAsync(
            new QuickRegisterCommunityCommand("  ", "Lisbon", "Alfama", "Name", "Description", null, null));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("InvalidLocation", error.Code);
        Assert.Equal("Country, city and neighbourhood are required.", error.Message);
        Assert.Empty(locations.Countries);
        Assert.Empty(locations.Cities);
        Assert.Empty(locations.Neighbourhoods);
        Assert.Empty(communities.Items);
        Assert.Equal(0, uow.SaveCount);
        Assert.Equal(0, locations.EnsureCalls);
    }

    [Fact]
    public async Task ExecuteAsync_ExistingGeography_CreatesCommunityOnce()
    {
        var uow = new FakeUnitOfWork();
        var locations = new FakeLocationRepository(uow)
        {
            ExistingLocation = BuildLocation(10, 20, 30),
        };
        var communities = new FakeRepository<Community, CommunityId>(uow);
        var slugs = new FakeCommunitySlugQueries();
        var handler = new QuickRegisterCommunityCommandHandler(locations, communities, slugs);

        var result = await handler.ExecuteAsync(
            new QuickRegisterCommunityCommand(
                " Portugal ", " Lisbon ", " Alfama ", "Foo Bar", "A community", null, null));

        Assert.True(result.IsSuccess);
        var community = Assert.Single(communities.Items);
        Assert.Equal(30, community.NeighbourhoodId.Value);
        Assert.Equal("Foo Bar", community.Name);
        Assert.Equal("foo-bar", community.Slug);
        Assert.Equal(CommunityStatus.PendingConfirmation, community.Status);
        Assert.Empty(locations.Countries);
        Assert.Empty(locations.Cities);
        Assert.Empty(locations.Neighbourhoods);
        Assert.Equal(1, uow.SaveCount);
        Assert.Equal(1, locations.EnsureCalls);
    }

    [Fact]
    public async Task ExecuteAsync_DuplicateSlug_ReturnsValidationErrorWithoutWriting()
    {
        var uow = new FakeUnitOfWork();
        var locations = new FakeLocationRepository(uow);
        var communities = new FakeRepository<Community, CommunityId>(uow);
        var slugs = new FakeCommunitySlugQueries();
        slugs.ExistingSlugs.Add("foo-bar");
        var handler = new QuickRegisterCommunityCommandHandler(locations, communities, slugs);

        var result = await handler.ExecuteAsync(
            new QuickRegisterCommunityCommand(
                "Portugal", "Lisbon", "Alfama", "Foo Bar", "A community", null, null));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("SlugAlreadyExists", error.Code);
        Assert.Equal(0, locations.EnsureCalls);
        Assert.Empty(communities.Items);
        Assert.Equal(0, uow.SaveCount);
        Assert.Equal(1, slugs.Calls);
    }

    [Fact]
    public async Task ExecuteAsync_NewGeography_CreatesHierarchyAndCommitsOnce()
    {
        var uow = new FakeUnitOfWork();
        var locations = new FakeLocationRepository(uow);
        var communities = new FakeRepository<Community, CommunityId>(uow);
        var slugs = new FakeCommunitySlugQueries();
        var handler = new QuickRegisterCommunityCommandHandler(locations, communities, slugs);

        var result = await handler.ExecuteAsync(
            new QuickRegisterCommunityCommand(
                "Portugal", "Lisbon", "Alfama", "Foo Bar", "A community", null, null));

        Assert.True(result.IsSuccess);
        var country = Assert.Single(locations.Countries);
        Assert.Equal("PO", country.Code.Value);
        Assert.Single(locations.Cities);
        Assert.Single(locations.Neighbourhoods);
        Assert.Single(communities.Items);
        Assert.Equal(1, uow.SaveCount);
        Assert.Equal(1, locations.EnsureCalls);
    }

    private static Location BuildLocation(int countryId, int cityId, int neighbourhoodId)
    {
        var country = new Country("Portugal", CountryCode.Create("PT").Value);
        country.SetAssignedId(new CountryId(countryId));
        var city = new City("Lisbon", country.Id);
        city.SetAssignedId(new CityId(cityId));
        var neighbourhood = new Neighbourhood("Alfama", city.Id);
        neighbourhood.SetAssignedId(new NeighbourhoodId(neighbourhoodId));
        return new Location(country, city, neighbourhood);
    }

    private sealed class FakeLocationRepository(FakeUnitOfWork uow) : ILocationRepository
    {
        private int _nextCountryId = 10;
        private int _nextCityId = 20;
        private int _nextNeighbourhoodId = 30;

        public IUnitOfWork UnitOfWork { get; } = uow;
        public List<Country> Countries { get; } = [];
        public List<City> Cities { get; } = [];
        public List<Neighbourhood> Neighbourhoods { get; } = [];
        public Location? ExistingLocation { get; init; }
        public int EnsureCalls { get; private set; }

        public Task<Location?> GetByNeighbourhoodIdAsync(
            NeighbourhoodId id,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(ExistingLocation);

        public Task<Country> AddCountryAsync(
            string name,
            CountryCode code,
            CancellationToken cancellationToken = default)
        {
            var country = new Country(name, code);
            country.SetAssignedId(new CountryId(_nextCountryId++));
            Countries.Add(country);
            return Task.FromResult(country);
        }

        public Task<City> AddCityAsync(
            string name,
            CountryId countryId,
            CancellationToken cancellationToken = default)
        {
            var city = new City(name, countryId);
            city.SetAssignedId(new CityId(_nextCityId++));
            Cities.Add(city);
            return Task.FromResult(city);
        }

        public Task<Neighbourhood> AddNeighbourhoodAsync(
            string name,
            CityId cityId,
            CancellationToken cancellationToken = default)
        {
            var neighbourhood = new Neighbourhood(name, cityId);
            neighbourhood.SetAssignedId(new NeighbourhoodId(_nextNeighbourhoodId++));
            Neighbourhoods.Add(neighbourhood);
            return Task.FromResult(neighbourhood);
        }

        public async Task<Result<Location>> EnsureAsync(
            string countryName,
            string cityName,
            string neighbourhoodName,
            CancellationToken cancellationToken = default)
        {
            EnsureCalls++;

            if (ExistingLocation is not null)
                return Result<Location>.Success(ExistingLocation);

            var codeResult = CountryCode.FromName(countryName);
            if (codeResult.IsFailure)
                return Result<Location>.Failure(codeResult.Error);

            var country = await AddCountryAsync(countryName, codeResult.Value, cancellationToken);
            var city = await AddCityAsync(cityName, country.Id, cancellationToken);
            var neighbourhood = await AddNeighbourhoodAsync(
                neighbourhoodName, city.Id, cancellationToken);
            return Result<Location>.Success(new Location(country, city, neighbourhood));
        }
    }

}
