using TSQR.Communities.Domain.Aggregates.CityAggregate;
using TSQR.Communities.Domain.Aggregates.CountryAggregate;
using TSQR.Communities.Domain.Aggregates.NeighbourhoodAggregate;

namespace TSQR.Communities.Tests;

public class GeographyTests
{
    [Fact]
    public void City_PreservesCountryReference()
    {
        var city = new City("Lisbon", new CountryId(1));

        Assert.Equal("Lisbon", city.Name);
        Assert.Equal(1, city.CountryId.Value);
    }

    [Fact]
    public void City_RejectsDefaultCountryId()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new City("Lisbon", new CountryId(0)));
    }

    [Fact]
    public void Neighbourhood_PreservesCityReference()
    {
        var neighbourhood = new Neighbourhood("Alfama", new CityId(1));

        Assert.Equal("Alfama", neighbourhood.Name);
        Assert.Equal(1, neighbourhood.CityId.Value);
    }

    [Fact]
    public void Neighbourhood_RejectsDefaultCityId()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Neighbourhood("Alfama", new CityId(0)));
    }
}
