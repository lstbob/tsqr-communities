using TSQR.Communities.Domain;
using TSQR.Communities.Domain.Aggregates.CityAggregate;
using TSQR.Communities.Domain.Aggregates.CommunityAggregate;
using TSQR.Communities.Domain.Aggregates.CountryAggregate;
using TSQR.Communities.Domain.Aggregates.LocationAggregate;
using TSQR.Communities.Domain.Aggregates.NeighbourhoodAggregate;
using TSQR.Communities.Domain.ValueObjects;

namespace TSQR.Communities.Tests;

public class LocationTests
{
    [Fact]
    public void Constructor_UsesNeighbourhoodAsAggregateId()
    {
        var country = CreateCountry(1);
        var city = CreateCity(2, country.Id);
        var neighbourhood = CreateNeighbourhood(3, city.Id);

        var location = new Location(country, city, neighbourhood);

        Assert.Equal(neighbourhood.Id, location.Id);
        Assert.Same(country, location.Country);
        Assert.Same(city, location.City);
        Assert.Same(neighbourhood, location.Neighbourhood);
    }

    [Fact]
    public void Constructor_RejectsCityFromAnotherCountry()
    {
        var country = CreateCountry(1);
        var otherCountry = CreateCountry(2);
        var city = CreateCity(3, otherCountry.Id);
        var neighbourhood = CreateNeighbourhood(4, city.Id);

        Assert.Throws<ArgumentException>(() => new Location(country, city, neighbourhood));
    }

    [Fact]
    public void Constructor_RejectsNeighbourhoodFromAnotherCity()
    {
        var country = CreateCountry(1);
        var city = CreateCity(2, country.Id);
        var otherCity = CreateCity(3, country.Id);
        var neighbourhood = CreateNeighbourhood(4, otherCity.Id);

        Assert.Throws<ArgumentException>(() => new Location(country, city, neighbourhood));
    }

    [Fact]
    public void GeographyLookupsAreOwnedByTheLocationAggregate()
    {
        Assert.False(typeof(IAggregateRoot).IsAssignableFrom(typeof(Country)));
        Assert.False(typeof(IAggregateRoot).IsAssignableFrom(typeof(City)));
        Assert.False(typeof(IAggregateRoot).IsAssignableFrom(typeof(Neighbourhood)));
        Assert.True(typeof(IAggregateRoot).IsAssignableFrom(typeof(Location)));
        Assert.True(typeof(IAggregateRoot).IsAssignableFrom(typeof(Community)));
    }

    private static Country CreateCountry(int id)
    {
        var country = new Country("Portugal", CountryCode.Create("PT").Value);
        country.SetAssignedId(new CountryId(id));
        return country;
    }

    private static City CreateCity(int id, CountryId countryId)
    {
        var city = new City("Lisbon", countryId);
        city.SetAssignedId(new CityId(id));
        return city;
    }

    private static Neighbourhood CreateNeighbourhood(int id, CityId cityId)
    {
        var neighbourhood = new Neighbourhood("Alfama", cityId);
        neighbourhood.SetAssignedId(new NeighbourhoodId(id));
        return neighbourhood;
    }
}
