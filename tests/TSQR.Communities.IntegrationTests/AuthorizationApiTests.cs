using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;

namespace TSQR.Communities.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public sealed class AuthorizationApiTests(PostgresFixture fixture)
{
    [Theory]
    [InlineData("/api/communities/countries")]
    [InlineData("/api/communities/cities")]
    [InlineData("/api/communities/neighbourhoods")]
    public async Task Geography_write_with_only_communities_manage_returns_403(string url)
    {
        var response = await fixture.ModeratorClient().PostAsJsonAsync(url, new { Name = "X", Code = "XX", CountryId = 1, CityId = 1 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Community_create_with_only_geography_manage_returns_403()
    {
        var response = await fixture.GeographyOnlyClient().PostAsJsonAsync(
            "/api/communities",
            new { NeighbourhoodId = 1, Name = "X", Description = "X", ContactEmail = (string?)null, ContactPhone = (string?)null });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Community_confirm_with_only_communities_manage_returns_403()
    {
        var response = await fixture.ModeratorClient().PatchAsync("/api/communities/1/confirm", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Token_without_any_permission_returns_403_on_community_create()
    {
        var client = PostgresFixture.ClientWith(fixture.Factory, fixture.Tokens.Create());

        var response = await client.PostAsJsonAsync(
            "/api/communities",
            new { NeighbourhoodId = 1, Name = "X", Description = "X", ContactEmail = (string?)null, ContactPhone = (string?)null });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/communities")]
    [InlineData("/api/communities/quick-register")]
    [InlineData("/api/communities/countries")]
    [InlineData("/api/communities/cities")]
    [InlineData("/api/communities/neighbourhoods")]
    public async Task Write_without_a_token_returns_401(string url)
    {
        var response = await fixture.AnonymousClient().PostAsJsonAsync(url, new { Name = "X" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Update_without_a_token_returns_401()
    {
        var response = await fixture.AnonymousClient().PutAsJsonAsync("/api/communities", new { Id = 1, Name = "X" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Write_with_a_token_signed_by_another_key_returns_401()
    {
        using var otherKey = RSA.Create(2048);
        var token = fixture.Tokens.CreateWithKey(otherKey, "geography.manage", "communities.manage");
        var client = PostgresFixture.ClientWith(fixture.Factory, token);

        var response = await client.PostAsJsonAsync(
            "/api/communities/countries", new { Name = ApiData.UniqueName("Country"), Code = ApiData.UniqueCode() });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Anonymous_read_of_countries_returns_200()
    {
        var response = await fixture.AnonymousClient().GetAsync("/api/communities/countries");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
