using System.Net;
using System.Net.Http.Json;

namespace TSQR.Communities.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public sealed class MembershipStaffApiTests(PostgresFixture fixture)
{
    private HttpClient Staff(params string[] permissions) =>
        PostgresFixture.ClientWith(fixture.Factory, fixture.Tokens.CreateForUser(Guid.NewGuid(), permissions));

    [Theory]
    [InlineData("communities.manage")]
    [InlineData("tools.manage")]
    [InlineData("loans.manage")]
    public async Task Join_AndSwitch_ByCommunityStaff_Return403(string permission)
    {
        var client = Staff(permission, "tools.borrow");

        var join = await client.PostAsync("/api/communities/1/membership", null);
        var switchActive = await client.PutAsync("/api/communities/1/membership/active", null);

        Assert.Equal(HttpStatusCode.Forbidden, join.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, switchActive.StatusCode);
        var leave = await client.DeleteAsync("/api/communities/1/membership");
        Assert.Equal(HttpStatusCode.Forbidden, leave.StatusCode);
        var error = await join.Content.ReadFromJsonAsync<ErrorDto>();
        Assert.Equal("StaffCannotChangeCommunity", error?.Code);
    }

    [Fact]
    public async Task Join_ByPlatformAdmin_IsNotRefusedAsStaff()
    {
        var client = fixture.AdminClient();

        var join = await client.PostAsync("/api/communities/2147483000/membership", null);

        Assert.Equal(HttpStatusCode.NotFound, join.StatusCode);
    }

    private sealed record ErrorDto(string Code, string Message);
}
