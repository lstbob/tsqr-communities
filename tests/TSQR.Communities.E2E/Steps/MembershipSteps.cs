using System.Text;
using System.Text.Json;
using Reqnroll;
using TSQR.Communities.E2E.Support;

namespace TSQR.Communities.E2E.Steps;

[Binding]
public sealed class MembershipSteps(ScenarioState state, CommunitiesState data, MembershipState memberships)
{
    private static readonly TimeSpan TokenTimeout = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan TokenPoll = TimeSpan.FromSeconds(3);

    [Given("the admin confirmed that community")]
    public Task GivenTheAdminConfirmedThatCommunity() => Confirm(data.CommunityId);

    [Given("the admin quick-registered community {string} in that neighbourhood and confirmed it")]
    public async Task GivenTheAdminQuickRegisteredAndConfirmed(string alias)
    {
        var name = UniqueData.Name("Community");
        var body = JsonSerializer.Serialize(new
        {
            country = data.CountryName,
            city = data.CityName,
            neighbourhood = data.NeighbourhoodName,
            name,
            description = data.CommunityDescription,
            contactEmail = (string?)null,
            contactPhone = (string?)null,
        });
        await state.SendAsAdminAsync(HttpMethod.Post, "/api/communities/quick-register", body);
        Assert.True(
            state.Response!.IsSuccessStatusCode,
            $"The admin could not register community {alias}. Status {(int)state.Response.StatusCode}: {state.Body}");
        using var json = JsonDocument.Parse(state.Body!);
        var id = json.RootElement.GetProperty("id").GetInt32();
        memberships.Communities[alias] = id;
        await Confirm(id);
    }

    [Given("I am signed in as a user without a community")]
    public async Task GivenIAmSignedInAsAUserWithoutACommunity() =>
        state.AccessToken = await state.SignInAsync(E2EConfig.NoCommunityEmail, E2EConfig.AdminPassword);

    [Given("I joined that community")]
    public Task GivenIJoinedThatCommunity() => JoinAndExpectOk(data.CommunityId);

    [Given("I joined community {string}")]
    public Task GivenIJoinedCommunity(string alias) => JoinAndExpectOk(Resolve(alias));

    [Given("I left that community")]
    public async Task GivenILeftThatCommunity()
    {
        await Leave(data.CommunityId);
        Assert.Equal(204, (int)state.Response!.StatusCode);
    }

    [When("I join that community")]
    public Task WhenIJoinThatCommunity() => Join(data.CommunityId);

    [When("I join the community with id {int}")]
    public Task WhenIJoinTheCommunityWithId(int id) => Join(id);

    [When("I join that community with a body that names another user")]
    public Task WhenIJoinWithABodyThatNamesAnotherUser() =>
        state.SendAsync(
            HttpMethod.Post,
            $"/api/communities/{data.CommunityId}/membership",
            JsonSerializer.Serialize(new { userId = Guid.NewGuid(), sub = Guid.NewGuid() }),
            state.AccessToken);

    [When("I leave that community")]
    public Task WhenILeaveThatCommunity() => Leave(data.CommunityId);

    [When("I leave community {string}")]
    public Task WhenILeaveCommunity(string alias) => Leave(Resolve(alias));

    [When("I switch my active community to {string}")]
    public Task WhenISwitchTo(string alias) => Switch(Resolve(alias));

    [When("I switch my active community to that community")]
    public Task WhenISwitchToThatCommunity() => Switch(data.CommunityId);

    [When("I list my memberships")]
    public Task WhenIListMyMemberships() =>
        state.SendAsync(HttpMethod.Get, "/api/communities/memberships/me?page=1&pageSize=200", null, state.AccessToken);

    [Then("my memberships list that community as the only active one")]
    public void ThenListsThatCommunityAsOnlyActive() => AssertOnlyActive(data.CommunityId);

    [Then("my memberships list community {string} as the only active one")]
    public void ThenListsCommunityAsOnlyActive(string alias) => AssertOnlyActive(Resolve(alias));

    [Then("my memberships list community {string} as not active")]
    public void ThenListsCommunityAsNotActive(string alias)
    {
        var id = Resolve(alias);
        var item = Assert.Single(Items(), i => i.GetProperty("communityId").GetInt32() == id);
        Assert.False(item.GetProperty("isActive").GetBoolean());
    }

    [Then("my memberships do not list community {string}")]
    public void ThenDoNotListCommunity(string alias)
    {
        var id = Resolve(alias);
        Assert.DoesNotContain(Items(), i => i.GetProperty("communityId").GetInt32() == id);
    }

    [Then("my next sign-in token carries that community as community_id")]
    public Task ThenTokenCarriesThatCommunity() => WaitForCommunityClaim(data.CommunityId);

    [Given("my next sign-in token carries community {string} as community_id")]
    public Task GivenTokenCarriesCommunity(string alias) => WaitForCommunityClaim(Resolve(alias));

    [Then("my next sign-in token carries community {string} as community_id")]
    public Task ThenTokenCarriesCommunity(string alias) => WaitForCommunityClaim(Resolve(alias));

    private int Resolve(string alias) =>
        memberships.Communities.TryGetValue(alias, out var id)
            ? id
            : throw new InvalidOperationException($"Community \"{alias}\" was not registered in this scenario.");

    private async Task Confirm(int id)
    {
        await state.SendAsAdminAsync(HttpMethod.Patch, $"/api/communities/{id}/confirm", null);
        Assert.True(
            state.Response!.IsSuccessStatusCode,
            $"The admin could not confirm community {id}. Status {(int)state.Response.StatusCode}: {state.Body}");
    }

    private Task Join(int id) =>
        state.SendAsync(HttpMethod.Post, $"/api/communities/{id}/membership", null, state.AccessToken);

    private Task Leave(int id) =>
        state.SendAsync(HttpMethod.Delete, $"/api/communities/{id}/membership", null, state.AccessToken);

    private Task Switch(int id) =>
        state.SendAsync(HttpMethod.Put, $"/api/communities/{id}/membership/active", null, state.AccessToken);

    private async Task JoinAndExpectOk(int id)
    {
        await Join(id);
        Assert.True(
            (int)state.Response!.StatusCode == 200,
            $"Joining community {id} returned {(int)state.Response.StatusCode}: {state.Body}");
    }

    private List<JsonElement> Items()
    {
        state.Json ??= JsonDocument.Parse(state.Body ?? string.Empty);
        return state.Json.RootElement.GetProperty("items").EnumerateArray().ToList();
    }

    private void AssertOnlyActive(int id)
    {
        var active = Items().Where(i => i.GetProperty("isActive").GetBoolean()).ToList();
        var only = Assert.Single(active);
        Assert.Equal(id, only.GetProperty("communityId").GetInt32());
    }

    private async Task WaitForCommunityClaim(int expected)
    {
        var deadline = DateTime.UtcNow + TokenTimeout;
        int? last;
        while (true)
        {
            var token = await state.SignInAsync(E2EConfig.NoCommunityEmail, E2EConfig.AdminPassword);
            last = ReadCommunityClaim(token);
            if (last == expected)
                return;

            if (DateTime.UtcNow >= deadline)
                break;

            await Task.Delay(TokenPoll);
        }

        Assert.Fail($"The sign-in token carried community_id {last?.ToString() ?? "none"} instead of {expected} after {TokenTimeout.TotalSeconds} s.");
    }

    private static int? ReadCommunityClaim(string token)
    {
        var parts = token.Split('.');
        Assert.True(parts.Length >= 2, "The access token is not a JWT.");
        var payload = parts[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
        using var json = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)));
        if (!json.RootElement.TryGetProperty("community_id", out var claim))
            return null;

        return claim.ValueKind switch
        {
            JsonValueKind.Number => claim.GetInt32(),
            JsonValueKind.String when int.TryParse(claim.GetString(), out var value) => value,
            _ => null,
        };
    }
}
