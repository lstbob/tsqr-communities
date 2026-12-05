using System.Text.Json;
using Reqnroll;
using TSQR.Communities.E2E.Support;

namespace TSQR.Communities.E2E.Steps;

[Binding]
public sealed class CommunitiesSteps(ScenarioState state, CommunitiesState data)
{
    [Given("the admin created a country with a unique name")]
    public async Task GivenTheAdminCreatedACountry()
    {
        var name = UniqueData.Name("Country");
        var body = JsonSerializer.Serialize(new { name, code = UniqueData.CountryCode() });
        await state.SendAsAdminAsync(HttpMethod.Post, "/api/communities/countries", body);
        data.CountryId = ReadCreatedId("country");
        data.CountryName = name;
    }

    [Given("the admin created a city in that country")]
    public async Task GivenTheAdminCreatedACity()
    {
        var name = UniqueData.Name("City");
        var body = JsonSerializer.Serialize(new { name, countryId = data.CountryId });
        await state.SendAsAdminAsync(HttpMethod.Post, "/api/communities/cities", body);
        data.CityId = ReadCreatedId("city");
        data.CityName = name;
    }

    [Given("the admin created a neighbourhood in that city")]
    public async Task GivenTheAdminCreatedANeighbourhood()
    {
        var name = UniqueData.Name("Neighbourhood");
        var body = JsonSerializer.Serialize(new { name, cityId = data.CityId });
        await state.SendAsAdminAsync(HttpMethod.Post, "/api/communities/neighbourhoods", body);
        data.NeighbourhoodId = ReadCreatedId("neighbourhood");
        data.NeighbourhoodName = name;
    }

    [Given("the admin quick-registered a community in that neighbourhood")]
    public async Task GivenTheAdminQuickRegisteredACommunity()
    {
        var name = UniqueData.Name("Community");
        await state.SendAsAdminAsync(
            HttpMethod.Post, "/api/communities/quick-register", QuickRegisterBody(data.CityName, data.NeighbourhoodName, name));
        data.CommunityId = ReadCreatedId("community");
        data.CommunityName = name;
    }

    [When("I list the countries")]
    public Task WhenIListTheCountries() => Get("/api/communities/countries?page=1&pageSize=200");

    [When("I list the cities of that country")]
    public Task WhenIListTheCities() => Get($"/api/communities/cities?countryId={data.CountryId}&page=1&pageSize=50");

    [When("I list the cities of that country with page {int} and page size {int}")]
    public Task WhenIListTheCitiesPaged(int page, int pageSize) =>
        Get($"/api/communities/cities?countryId={data.CountryId}&page={page}&pageSize={pageSize}");

    [When("I list the neighbourhoods of that city")]
    public Task WhenIListTheNeighbourhoods() =>
        Get($"/api/communities/neighbourhoods?cityId={data.CityId}&page=1&pageSize=50");

    [When("I list the communities of that country")]
    public Task WhenIListTheCommunities() =>
        Get($"/api/communities?country={Uri.EscapeDataString(data.CountryName)}&page=1&pageSize=50");

    [When("I read that community")]
    public Task WhenIReadTheCommunity() => Get($"/api/communities/{data.CommunityId}");

    [When("I quick-register a community with a unique name in that neighbourhood")]
    public Task WhenIQuickRegisterInTheNeighbourhood() =>
        QuickRegister(data.CityName, data.NeighbourhoodName, UniqueData.Name("Community"));

    [When("I quick-register a community in a new city of that country")]
    public Task WhenIQuickRegisterInANewCity() =>
        QuickRegister(UniqueData.Name("City"), UniqueData.Name("Neighbourhood"), UniqueData.Name("Community"));

    [When("I quick-register a community with an empty neighbourhood name")]
    public Task WhenIQuickRegisterWithoutNeighbourhood() =>
        QuickRegister(data.CityName, string.Empty, UniqueData.Name("Community"));

    [When("I quick-register a community with the same name")]
    public Task WhenIQuickRegisterWithTheSameName() =>
        QuickRegister(data.CityName, data.NeighbourhoodName, data.CommunityName);

    [When("I update that community with the description {string}")]
    public Task WhenIUpdateTheCommunity(string description) =>
        state.SendAsync(
            HttpMethod.Put,
            "/api/communities",
            JsonSerializer.Serialize(new
            {
                id = data.CommunityId,
                name = data.CommunityName,
                description,
                contactEmail = (string?)null,
                contactPhone = (string?)null
            }),
            state.AccessToken);

    [Then("the response lists that country")]
    public void ThenTheResponseListsTheCountry() => AssertListed(data.CountryId, data.CountryName);

    [Then("the response lists that city")]
    public void ThenTheResponseListsTheCity() => AssertListed(data.CityId, data.CityName);

    [Then("the response lists that neighbourhood")]
    public void ThenTheResponseListsTheNeighbourhood() => AssertListed(data.NeighbourhoodId, data.NeighbourhoodName);

    [Then("the response lists that community")]
    public void ThenTheResponseListsTheCommunity() => AssertListed(data.CommunityId, data.CommunityName);

    [Then("the response lists the registered city")]
    public void ThenTheResponseListsTheRegisteredCity()
    {
        var names = Items().Select(item => item.GetProperty("name").GetString()).ToList();
        Assert.Contains(data.CityName, names);
    }

    [Then("the response describes that community")]
    public void ThenTheResponseDescribesTheCommunity()
    {
        using var json = JsonDocument.Parse(state.Body ?? string.Empty);
        var root = json.RootElement;
        Assert.Equal(data.CommunityId, root.GetProperty("id").GetInt32());
        Assert.Equal(data.CommunityName, root.GetProperty("name").GetString());
        Assert.Equal(data.CommunityDescription, root.GetProperty("description").GetString());
        Assert.Equal(data.CommunityName.ToLowerInvariant().Replace(' ', '-'), root.GetProperty("slug").GetString());
        Assert.Equal(data.CountryName, root.GetProperty("country").GetString());
        Assert.Equal(data.CityName, root.GetProperty("city").GetString());
        Assert.Equal(data.NeighbourhoodName, root.GetProperty("neighbourhood").GetString());
    }

    private Task Get(string path) => state.SendAsync(HttpMethod.Get, path, null, state.AccessToken);

    private async Task QuickRegister(string city, string neighbourhood, string name)
    {
        await state.SendAsync(
            HttpMethod.Post, "/api/communities/quick-register", QuickRegisterBody(city, neighbourhood, name), state.AccessToken);
        if (state.Response!.IsSuccessStatusCode)
        {
            data.CityName = city;
            data.NeighbourhoodName = neighbourhood;
            data.CommunityName = name;
            data.CommunityId = ReadId();
        }
    }

    private string QuickRegisterBody(string city, string neighbourhood, string name) =>
        JsonSerializer.Serialize(new
        {
            country = data.CountryName,
            city,
            neighbourhood,
            name,
            description = data.CommunityDescription,
            contactEmail = (string?)null,
            contactPhone = (string?)null
        });

    private int ReadCreatedId(string what)
    {
        Assert.True(
            state.Response!.IsSuccessStatusCode,
            $"The admin could not create the {what}. Status {(int)state.Response.StatusCode}: {state.Body}");
        return ReadId();
    }

    private int ReadId()
    {
        using var json = JsonDocument.Parse(state.Body ?? string.Empty);
        return json.RootElement.GetProperty("id").GetInt32();
    }

    private List<JsonElement> Items()
    {
        state.Json ??= JsonDocument.Parse(state.Body ?? string.Empty);
        return state.Json.RootElement.GetProperty("items").EnumerateArray().ToList();
    }

    private void AssertListed(int id, string name) =>
        Assert.Contains(
            Items(),
            item => item.GetProperty("id").GetInt32() == id && item.GetProperty("name").GetString() == name);
}
