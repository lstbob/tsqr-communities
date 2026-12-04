using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TSQR.Communities.Domain;
using TSQR.Communities.Domain.Aggregates.CommunityAggregate;
using TSQR.Communities.Infrastructure.Dapper;

namespace TSQR.Communities.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public sealed class ConcurrencyApiTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Update_community_after_the_row_changed_returns_409_with_a_problem_body()
    {
        var admin = fixture.AdminClient();
        var neighbourhoodId = await ApiData.CreateNeighbourhoodChainAsync(admin);
        var id = await ApiData.CreateCommunityAsync(admin, neighbourhoodId, description: "Original.");

        await using var staleFactory = fixture.Factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                var descriptor = services.Single(d => d.ServiceType == typeof(IRepository<Community, CommunityId>));
                services.Remove(descriptor);
                services.AddScoped<IRepository<Community, CommunityId>>(sp =>
                    new StaleReadRepository(
                        new SqlRepository<Community, CommunityId>(
                            sp.GetRequiredService<ISqlUnitOfWork>(),
                            sp.GetRequiredService<ISqlEntityMapping<Community>>()),
                        fixture.ConnectionString));
            }));
        var client = PostgresFixture.ClientWith(
            staleFactory, fixture.Tokens.Create("geography.manage", "communities.manage"));

        var response = await client.PutAsJsonAsync(
            "/api/communities",
            new { Id = id, Name = ApiData.UniqueName("Renamed"), Description = "Lost update.", ContactEmail = (string?)null, ContactPhone = (string?)null });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.EndsWith("json", response.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Concurrency conflict", problem.RootElement.GetProperty("title").GetString());
        Assert.Equal(409, problem.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Communities", problem.RootElement.GetProperty("entity").GetString());

        var stored = await ApiData.GetAsync<CommunityDetailDto>(fixture.AnonymousClient(), $"/api/communities/{id}");
        Assert.Equal("Original.", stored.Description);
    }

    [Fact]
    public async Task Update_community_without_a_concurrent_change_returns_200()
    {
        var admin = fixture.AdminClient();
        var neighbourhoodId = await ApiData.CreateNeighbourhoodChainAsync(admin);
        var id = await ApiData.CreateCommunityAsync(admin, neighbourhoodId);

        var response = await admin.PutAsJsonAsync(
            "/api/communities",
            new { Id = id, Name = ApiData.UniqueName("Renamed"), Description = "Fresh.", ContactEmail = (string?)null, ContactPhone = (string?)null });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
