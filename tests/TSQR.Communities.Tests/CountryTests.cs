using TSQR.Communities.Domain.Aggregates.CountryAggregate;
using TSQR.Communities.Domain.ValueObjects;

namespace TSQR.Communities.Tests;

public class CountryTests
{
    [Fact]
    public void Constructor_NormalizesCountryCode()
    {
        var code = CountryCode.Create("pt");

        Assert.True(code.IsSuccess);
        var country = new Country("Portugal", code.Value);

        Assert.Equal("Portugal", country.Name);
        Assert.Equal("PT", country.Code.Value);
    }

    [Fact]
    public void Update_ReplacesNameAndCode()
    {
        var country = new Country("Portugal", CountryCode.Create("PT").Value);

        country.Update("Brasil", CountryCode.Create("br").Value);

        Assert.Equal("Brasil", country.Name);
        Assert.Equal("BR", country.Code.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("P")]
    [InlineData("PRT")]
    [InlineData("1A")]
    [InlineData("P1")]
    public void Create_RejectsCodesThatAreNotTwoAsciiLetters(string? value)
    {
        var result = CountryCode.Create(value);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public void FromName_DerivesTwoLetterCode()
    {
        var result = CountryCode.FromName("Portugal");

        Assert.True(result.IsSuccess);
        Assert.Equal("PO", result.Value.Value);
    }

    [Fact]
    public void FromName_RejectsNamesWithoutTwoLetters()
    {
        var result = CountryCode.FromName("A");

        Assert.True(result.IsFailure);
    }
}
