namespace TSQR.Communities.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public sealed class GeographyApiTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Create_country_stores_a_row_that_a_paginated_query_returns()
    {
        var client = fixture.AdminClient();
        var name = ApiData.UniqueName("Country");

        var id = await ApiData.CreateCountryAsync(client, name);

        var page = await ApiData.GetAsync<PageDto<CountryDto>>(
            fixture.AnonymousClient(), "/api/communities/countries?page=1&pageSize=200");
        var country = Assert.Single(page.Items, c => c.Id == id);
        Assert.Equal(name, country.Name);
        Assert.Equal(2, country.Code.Length);
        Assert.Equal(1, page.Page);
        Assert.Equal(200, page.PageSize);
        Assert.True(page.TotalCount >= page.Items.Count);
    }

    [Fact]
    public async Task Create_city_stores_a_row_that_a_paginated_query_returns()
    {
        var client = fixture.AdminClient();
        var countryId = await ApiData.CreateCountryAsync(client);
        var name = ApiData.UniqueName("City");

        var id = await ApiData.CreateCityAsync(client, countryId, name);

        var page = await ApiData.GetAsync<PageDto<CityDto>>(
            fixture.AnonymousClient(), $"/api/communities/cities?countryId={countryId}&page=1&pageSize=10");
        var city = Assert.Single(page.Items);
        Assert.Equal(id, city.Id);
        Assert.Equal(name, city.Name);
        Assert.Equal(countryId, city.CountryId);
        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task Create_neighbourhood_stores_a_row_that_a_paginated_query_returns()
    {
        var client = fixture.AdminClient();
        var countryId = await ApiData.CreateCountryAsync(client);
        var cityId = await ApiData.CreateCityAsync(client, countryId);
        var name = ApiData.UniqueName("Neighbourhood");

        var id = await ApiData.CreateNeighbourhoodAsync(client, cityId, name);

        var page = await ApiData.GetAsync<PageDto<NeighbourhoodDto>>(
            fixture.AnonymousClient(), $"/api/communities/neighbourhoods?cityId={cityId}&page=1&pageSize=10");
        var neighbourhood = Assert.Single(page.Items);
        Assert.Equal(id, neighbourhood.Id);
        Assert.Equal(name, neighbourhood.Name);
        Assert.Equal(cityId, neighbourhood.CityId);
        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task Page_size_one_returns_one_item_and_a_total_of_at_least_two()
    {
        var client = fixture.AdminClient();
        var countryId = await ApiData.CreateCountryAsync(client);
        await ApiData.CreateCityAsync(client, countryId);
        await ApiData.CreateCityAsync(client, countryId);
        await ApiData.CreateCityAsync(client, countryId);

        var page = await ApiData.GetAsync<PageDto<CityDto>>(
            fixture.AnonymousClient(), $"/api/communities/cities?countryId={countryId}&page=2&pageSize=1");

        Assert.Single(page.Items);
        Assert.True(page.TotalCount >= 2);
        Assert.Equal(2, page.Page);
        Assert.Equal(1, page.PageSize);
    }
}
