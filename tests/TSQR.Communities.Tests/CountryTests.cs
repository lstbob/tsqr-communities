using TSQR.Communities.Domain.Aggregates.CountryAggregate;

namespace TSQR.Communities.Tests;

public class CountryTests
{
    [Fact]
    public void Constructor_UpperCasesCountryCode()
    {
        var country = new Country("Portugal", "pt");

        Assert.Equal("Portugal", country.Name);
        Assert.Equal("PT", country.Code);
    }

    [Fact]
    public void Update_ReplacesNameAndUpperCasesCode()
    {
        var country = new Country("Portugal", "PT");

        country.Update("Brasil", "br");

        Assert.Equal("Brasil", country.Name);
        Assert.Equal("BR", country.Code);
    }
}
