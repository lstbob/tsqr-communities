using Dapper;
using Npgsql;

namespace TSQR.Communities.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public sealed class SchemaScriptTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Seed_community_from_the_init_scripts_is_readable_through_the_api()
    {
        var page = await ApiData.GetAsync<PageDto<CommunityListDto>>(
            fixture.AnonymousClient(), "/api/communities?country=Bulgaria&city=Sofia&pageSize=200");

        var seed = Assert.Single(page.Items, c => c.Slug == "sofia-community-center");
        Assert.Equal("Sofia Community Center", seed.Name);
        Assert.Equal(2, seed.Status);
        Assert.Equal("Lozenets", seed.Neighbourhood);
    }

    [Theory]
    [InlineData("ux_communities_slug_active")]
    [InlineData("ux_countries_code_active")]
    [InlineData("ux_cities_countryid_namelower_active")]
    [InlineData("ux_neighbourhoods_cityid_namelower_active")]
    public async Task Unique_index_from_the_init_scripts_exists(string indexName)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);

        var count = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM pg_indexes WHERE LOWER(indexname) = @indexName",
            new { indexName });

        Assert.Equal(1, count);
    }
}
