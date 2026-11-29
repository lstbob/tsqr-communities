using System.Net;
using System.Net.Http.Json;

namespace TSQR.Communities.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public sealed class CommunitiesApiTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Create_community_returns_an_id_and_get_by_id_maps_every_column()
    {
        var admin = fixture.AdminClient();
        var countryName = ApiData.UniqueName("Country");
        var cityName = ApiData.UniqueName("City");
        var neighbourhoodName = ApiData.UniqueName("Neighbourhood");
        var countryId = await ApiData.CreateCountryAsync(admin, countryName);
        var cityId = await ApiData.CreateCityAsync(admin, countryId, cityName);
        var neighbourhoodId = await ApiData.CreateNeighbourhoodAsync(admin, cityId, neighbourhoodName);
        var name = ApiData.UniqueName("Community");

        var id = await ApiData.CreateCommunityAsync(admin, neighbourhoodId, name, "Shared tools.");

        var detail = await ApiData.GetAsync<CommunityDetailDto>(fixture.AnonymousClient(), $"/api/communities/{id}");
        Assert.Equal(id, detail.Id);
        Assert.Equal(neighbourhoodId, detail.NeighbourhoodId);
        Assert.Equal(name, detail.Name);
        Assert.Equal(name.ToLowerInvariant().Replace(' ', '-'), detail.Slug);
        Assert.Equal("Shared tools.", detail.Description);
        Assert.Equal("contact@example.org", detail.ContactEmail);
        Assert.Equal("+359 2 000 0000", detail.ContactPhone);
        Assert.Equal(2, detail.Status);
        Assert.Equal("Active", detail.StatusName);
        Assert.True(detail.CreatedAt > DateTime.UtcNow.AddMinutes(-5));
        Assert.Equal(neighbourhoodName, detail.Neighbourhood);
        Assert.Equal(cityName, detail.City);
        Assert.Equal(countryName, detail.Country);
    }

    [Fact]
    public async Task Get_unknown_community_returns_404()
    {
        var response = await fixture.AnonymousClient().GetAsync("/api/communities/2147483000");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task List_communities_by_country_is_paginated()
    {
        var admin = fixture.AdminClient();
        var countryName = ApiData.UniqueName("Country");
        var countryId = await ApiData.CreateCountryAsync(admin, countryName);
        var cityId = await ApiData.CreateCityAsync(admin, countryId);
        var neighbourhoodId = await ApiData.CreateNeighbourhoodAsync(admin, cityId);
        var first = await ApiData.CreateCommunityAsync(admin, neighbourhoodId);
        var second = await ApiData.CreateCommunityAsync(admin, neighbourhoodId);

        var page = await ApiData.GetAsync<PageDto<CommunityListDto>>(
            fixture.AnonymousClient(),
            $"/api/communities?country={Uri.EscapeDataString(countryName)}&page=1&pageSize=1");

        var item = Assert.Single(page.Items);
        Assert.Equal(second, item.Id);
        Assert.Equal(2, page.TotalCount);
        Assert.Equal(1, page.PageSize);
        Assert.Equal(countryName, item.Country);

        var next = await ApiData.GetAsync<PageDto<CommunityListDto>>(
            fixture.AnonymousClient(),
            $"/api/communities?country={Uri.EscapeDataString(countryName)}&page=2&pageSize=1");
        Assert.Equal(first, Assert.Single(next.Items).Id);
    }

    [Fact]
    public async Task Update_community_changes_the_stored_row()
    {
        var admin = fixture.AdminClient();
        var neighbourhoodId = await ApiData.CreateNeighbourhoodChainAsync(admin);
        var id = await ApiData.CreateCommunityAsync(admin, neighbourhoodId);
        var newName = ApiData.UniqueName("Renamed");

        var response = await admin.PutAsJsonAsync(
            "/api/communities",
            new { Id = id, Name = newName, Description = "Changed.", ContactEmail = "new@example.org", ContactPhone = (string?)null });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var detail = await ApiData.GetAsync<CommunityDetailDto>(fixture.AnonymousClient(), $"/api/communities/{id}");
        Assert.Equal(newName, detail.Name);
        Assert.Equal("Changed.", detail.Description);
        Assert.Equal("new@example.org", detail.ContactEmail);
        Assert.Null(detail.ContactPhone);
    }

    [Fact]
    public async Task Confirm_community_moves_the_status_from_1_to_2()
    {
        var admin = fixture.AdminClient();
        var id = await ApiData.QuickRegisterAsync(admin);
        var before = await ApiData.GetAsync<CommunityDetailDto>(fixture.AnonymousClient(), $"/api/communities/{id}");
        Assert.Equal(1, before.Status);

        var response = await admin.PatchAsync($"/api/communities/{id}/confirm", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var detail = await ApiData.GetAsync<CommunityDetailDto>(fixture.AnonymousClient(), $"/api/communities/{id}");
        Assert.Equal(2, detail.Status);
        Assert.Equal("Active", detail.StatusName);
    }

    [Fact]
    public async Task Quick_register_creates_the_geography_and_the_community()
    {
        var moderator = fixture.ModeratorClient();
        var countryName = ApiData.QuickRegisterCountry;
        var cityName = ApiData.UniqueName("City");
        var neighbourhoodName = ApiData.UniqueName("Neighbourhood");
        var name = ApiData.UniqueName("Community");

        var response = await moderator.PostAsJsonAsync(
            "/api/communities/quick-register",
            new
            {
                Country = countryName,
                City = cityName,
                Neighbourhood = neighbourhoodName,
                Name = name,
                Description = "Quick.",
                ContactEmail = (string?)null,
                ContactPhone = (string?)null,
            });

        var id = await ApiData.ReadIdAsync(response);
        var detail = await ApiData.GetAsync<CommunityDetailDto>(fixture.AnonymousClient(), $"/api/communities/{id}");
        Assert.Equal(name, detail.Name);
        Assert.Equal(1, detail.Status);
        Assert.Equal("PendingConfirmation", detail.StatusName);
        Assert.Equal(countryName, detail.Country);
        Assert.Equal(cityName, detail.City);
        Assert.Equal(neighbourhoodName, detail.Neighbourhood);
    }

    [Fact]
    public async Task Confirm_an_active_community_returns_400_ConfirmFailed()
    {
        var admin = fixture.AdminClient();
        var neighbourhoodId = await ApiData.CreateNeighbourhoodChainAsync(admin);
        var id = await ApiData.CreateCommunityAsync(admin, neighbourhoodId);

        var response = await admin.PatchAsync($"/api/communities/{id}/confirm", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorDto>();
        Assert.Equal("ConfirmFailed", error?.Code);
    }

    [Fact]
    public async Task Create_community_with_an_existing_name_returns_400_CreateFailed()
    {
        var admin = fixture.AdminClient();
        var neighbourhoodId = await ApiData.CreateNeighbourhoodChainAsync(admin);
        var name = ApiData.UniqueName("Community");
        await ApiData.CreateCommunityAsync(admin, neighbourhoodId, name);

        var response = await admin.PostAsJsonAsync(
            "/api/communities",
            new { NeighbourhoodId = neighbourhoodId, Name = name, Description = "Again.", ContactEmail = (string?)null, ContactPhone = (string?)null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorDto>();
        Assert.Equal("CreateFailed", error?.Code);
    }
}
