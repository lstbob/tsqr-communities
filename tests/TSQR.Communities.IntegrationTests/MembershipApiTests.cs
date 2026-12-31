using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;

namespace TSQR.Communities.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public sealed class MembershipApiTests(PostgresFixture fixture)
{
    private sealed record MembershipDto(
        int CommunityId,
        string CommunityName,
        string CommunitySlug,
        DateTime JoinedAt,
        DateTime ActivatedAt,
        bool IsActive);

    private sealed record MembershipResultDto(int CommunityId, bool IsActive);

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private async Task<int> CreateActiveCommunityAsync()
    {
        var admin = fixture.AdminClient();
        var id = await ApiData.QuickRegisterAsync(admin);
        var confirm = await admin.PatchAsync($"/api/communities/{id}/confirm", null);
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        return id;
    }

    private static Task<HttpResponseMessage> JoinAsync(HttpClient client, int communityId) =>
        client.PostAsync($"/api/communities/{communityId}/membership", null);

    private static Task<HttpResponseMessage> SwitchAsync(HttpClient client, int communityId) =>
        client.PutAsync($"/api/communities/{communityId}/membership/active", null);

    private static Task<HttpResponseMessage> LeaveAsync(HttpClient client, int communityId) =>
        client.DeleteAsync($"/api/communities/{communityId}/membership");

    private static Task<PageDto<MembershipDto>> ListAsync(HttpClient client, string query = "page=1&pageSize=50") =>
        ApiData.GetAsync<PageDto<MembershipDto>>(client, $"/api/communities/memberships/me?{query}");

    private async Task<List<T>> QueryAsync<T>(string sql, Func<NpgsqlDataReader, T> read, params (string Name, object Value)[] args)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in args)
            command.Parameters.AddWithValue(name, value);

        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<T>();
        while (await reader.ReadAsync())
            rows.Add(read(reader));
        return rows;
    }

    private sealed record Outbox(string EventType, string Payload, DateTime OccurredOn, DateTime? ProcessedOn);

    private Task<List<Outbox>> OutboxForUserAsync(Guid userId) =>
        QueryAsync(
            @"SELECT EventType, Payload, OccurredOn, ProcessedOn FROM OutboxMessages
              WHERE lower(Payload)::jsonb ->> 'userid' = @user ORDER BY OccurredOn, EventId",
            r => new Outbox(r.GetString(0), r.GetString(1), r.GetDateTime(2), r.IsDBNull(3) ? null : r.GetDateTime(3)),
            ("user", userId.ToString().ToLowerInvariant()));

    private async Task<int> MembershipRowsAsync(Guid userId) =>
        (await QueryAsync(
            "SELECT Id FROM CommunityMemberships WHERE UserId = @user",
            r => r.GetInt32(0),
            ("user", userId))).Count;

    [Fact]
    public async Task Join_PersistsRowAndPendingOutboxMessageInSameCommit()
    {
        var communityId = await CreateActiveCommunityAsync();
        var user = Guid.NewGuid();

        var response = await JoinAsync(fixture.UserClient(user), communityId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<MembershipResultDto>(Web);
        Assert.Equal(new MembershipResultDto(communityId, true), body);
        var rows = await QueryAsync(
            "SELECT CommunityId, LeftAt IS NULL, JoinedAt = ActivatedAt, ActivatedAt FROM CommunityMemberships WHERE UserId = @user",
            r => (r.GetInt32(0), r.GetBoolean(1), r.GetBoolean(2), r.GetDateTime(3)),
            ("user", user));
        var row = Assert.Single(rows);
        Assert.Equal(communityId, row.Item1);
        Assert.True(row.Item2);
        Assert.True(row.Item3);
        var message = Assert.Single(await OutboxForUserAsync(user));
        Assert.Equal("MemberJoinedCommunity", message.EventType);
        Assert.Null(message.ProcessedOn);
        Assert.Equal(row.Item4, message.OccurredOn);
    }

    [Fact]
    public async Task Join_UsesSubAndIgnoresUserIdInBody()
    {
        var communityId = await CreateActiveCommunityAsync();
        var sub = Guid.NewGuid();
        var other = Guid.NewGuid();

        var response = await fixture.UserClient(sub).PostAsJsonAsync(
            $"/api/communities/{communityId}/membership",
            new { UserId = other, Sub = other });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, await MembershipRowsAsync(sub));
        Assert.Equal(0, await MembershipRowsAsync(other));
        Assert.Empty(await OutboxForUserAsync(other));
        Assert.Single(await OutboxForUserAsync(sub));
    }

    [Fact]
    public async Task Join_WithoutSub_Returns403()
    {
        var communityId = await CreateActiveCommunityAsync();

        var response = await JoinAsync(fixture.NoSubClient(), communityId);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var rows = await QueryAsync(
            "SELECT Id FROM CommunityMemberships WHERE CommunityId = @c", r => r.GetInt32(0), ("c", communityId));
        Assert.Empty(rows);
        var outbox = await QueryAsync(
            "SELECT EventId FROM OutboxMessages WHERE lower(Payload)::jsonb ->> 'communityid' = @c",
            r => r.GetGuid(0),
            ("c", communityId.ToString()));
        Assert.Empty(outbox);
    }

    [Fact]
    public async Task Join_WithoutToken_Returns401()
    {
        var communityId = await CreateActiveCommunityAsync();

        var response = await JoinAsync(fixture.AnonymousClient(), communityId);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Join_Twice_Returns409AndOneOutboxRow()
    {
        var communityId = await CreateActiveCommunityAsync();
        var user = Guid.NewGuid();
        var client = fixture.UserClient(user);
        Assert.Equal(HttpStatusCode.OK, (await JoinAsync(client, communityId)).StatusCode);

        var second = await JoinAsync(client, communityId);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        var error = await second.Content.ReadFromJsonAsync<ErrorDto>(Web);
        Assert.Equal("AlreadyMember", error!.Code);
        Assert.Single(await OutboxForUserAsync(user));
        Assert.Equal(1, await MembershipRowsAsync(user));
    }

    [Fact]
    public async Task ConcurrentJoins_OneSucceedsOtherReturns409()
    {
        var communityId = await CreateActiveCommunityAsync();
        var user = Guid.NewGuid();
        var first = fixture.UserClient(user);
        var second = fixture.UserClient(user);

        var responses = await Task.WhenAll(JoinAsync(first, communityId), JoinAsync(second, communityId));

        var statuses = responses.Select(r => r.StatusCode).OrderBy(s => (int)s).ToArray();
        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], statuses);
        Assert.Equal(1, await MembershipRowsAsync(user));
        Assert.Single(await OutboxForUserAsync(user));
    }

    [Fact]
    public async Task Switch_Then_List_MarksOnlySwitchedCommunityActive()
    {
        var a = await CreateActiveCommunityAsync();
        var b = await CreateActiveCommunityAsync();
        var user = Guid.NewGuid();
        var client = fixture.UserClient(user);
        await JoinAsync(client, a);
        await JoinAsync(client, b);
        Assert.Equal(b, Assert.Single((await ListAsync(client)).Items, i => i.IsActive).CommunityId);

        var response = await SwitchAsync(client, a);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new MembershipResultDto(a, true), await response.Content.ReadFromJsonAsync<MembershipResultDto>(Web));
        var list = await ListAsync(client);
        Assert.Equal(2, list.TotalCount);
        Assert.Equal(a, Assert.Single(list.Items, i => i.IsActive).CommunityId);
        Assert.False(list.Items.Single(i => i.CommunityId == b).IsActive);

        var aEvents = (await OutboxForUserAsync(user))
            .Where(m => JsonDocument.Parse(m.Payload).RootElement.EnumerateObject()
                .Any(p => p.Name.Equals("communityId", StringComparison.OrdinalIgnoreCase) && p.Value.GetInt32() == a))
            .ToList();
        Assert.Equal(2, aEvents.Count);
        Assert.All(aEvents, m => Assert.Equal("MemberJoinedCommunity", m.EventType));
        Assert.True(aEvents[1].OccurredOn > aEvents[0].OccurredOn);
    }

    [Fact]
    public async Task Switch_WithoutMembership_Returns404MembershipNotFound()
    {
        var communityId = await CreateActiveCommunityAsync();

        var response = await SwitchAsync(fixture.UserClient(Guid.NewGuid()), communityId);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("MembershipNotFound", (await response.Content.ReadFromJsonAsync<ErrorDto>(Web))!.Code);
    }

    [Fact]
    public async Task Leave_ActiveMembership_NextLatestBecomesActive()
    {
        var a = await CreateActiveCommunityAsync();
        var b = await CreateActiveCommunityAsync();
        var user = Guid.NewGuid();
        var client = fixture.UserClient(user);
        await JoinAsync(client, a);
        await JoinAsync(client, b);

        var response = await LeaveAsync(client, b);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var list = await ListAsync(client);
        var only = Assert.Single(list.Items);
        Assert.Equal(a, only.CommunityId);
        Assert.True(only.IsActive);
        var events = await OutboxForUserAsync(user);
        Assert.Single(events, m => m.EventType == "MemberLeftCommunity");
        var left = await QueryAsync(
            "SELECT LeftAt IS NOT NULL FROM CommunityMemberships WHERE UserId = @user AND CommunityId = @c",
            r => r.GetBoolean(0),
            ("user", user), ("c", b));
        Assert.True(Assert.Single(left));
    }

    [Fact]
    public async Task Leave_WithoutMembership_Returns404AndRejoinReusesRow()
    {
        var communityId = await CreateActiveCommunityAsync();
        var user = Guid.NewGuid();
        var client = fixture.UserClient(user);

        var missing = await LeaveAsync(client, communityId);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("MembershipNotFound", (await missing.Content.ReadFromJsonAsync<ErrorDto>(Web))!.Code);
        Assert.Empty(await OutboxForUserAsync(user));

        Assert.Equal(HttpStatusCode.OK, (await JoinAsync(client, communityId)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await LeaveAsync(client, communityId)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await JoinAsync(client, communityId)).StatusCode);

        Assert.Equal(1, await MembershipRowsAsync(user));
        var events = await OutboxForUserAsync(user);
        Assert.Equal(
            ["MemberJoinedCommunity", "MemberLeftCommunity", "MemberJoinedCommunity"],
            events.Select(e => e.EventType).ToArray());
        Assert.True(events[1].OccurredOn > events[0].OccurredOn);
        Assert.True(events[2].OccurredOn > events[1].OccurredOn);
    }

    [Fact]
    public async Task Join_UnknownAndInactiveCommunities_AreRefusedWithoutOutbox()
    {
        var admin = fixture.AdminClient();
        var pending = await ApiData.QuickRegisterAsync(admin);
        var user = Guid.NewGuid();
        var client = fixture.UserClient(user);

        var unknown = await JoinAsync(client, 2147483000);
        var inactive = await JoinAsync(client, pending);

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal("CommunityNotFound", (await unknown.Content.ReadFromJsonAsync<ErrorDto>(Web))!.Code);
        Assert.Equal(HttpStatusCode.BadRequest, inactive.StatusCode);
        Assert.Equal("CommunityNotActive", (await inactive.Content.ReadFromJsonAsync<ErrorDto>(Web))!.Code);
        Assert.Empty(await OutboxForUserAsync(user));
        Assert.Equal(0, await MembershipRowsAsync(user));
    }

    [Fact]
    public async Task List_IsPaginatedAndOnlyShowsCallersJoinedMemberships()
    {
        var a = await CreateActiveCommunityAsync();
        var b = await CreateActiveCommunityAsync();
        var c = await CreateActiveCommunityAsync();
        var user = Guid.NewGuid();
        var client = fixture.UserClient(user);
        var stranger = fixture.UserClient(Guid.NewGuid());
        await JoinAsync(client, a);
        await JoinAsync(client, b);
        await JoinAsync(client, c);
        await LeaveAsync(client, b);
        await JoinAsync(stranger, a);

        var first = await ListAsync(client, "page=1&pageSize=1");
        var second = await ListAsync(client, "page=2&pageSize=1");

        Assert.Equal(2, first.TotalCount);
        Assert.Equal(1, first.PageSize);
        Assert.Equal(2, second.Page);
        var firstItem = Assert.Single(first.Items);
        var secondItem = Assert.Single(second.Items);
        Assert.Equal(c, firstItem.CommunityId);
        Assert.True(firstItem.IsActive);
        Assert.Equal(a, secondItem.CommunityId);
        Assert.False(secondItem.IsActive);
        Assert.DoesNotContain(first.Items.Concat(second.Items), i => i.CommunityId == b);
        Assert.Equal(1, (await ListAsync(stranger)).TotalCount);
    }

    [Fact]
    public async Task List_ExcludesDeletedCommunitiesFromItemsAndTotal()
    {
        var kept = await CreateActiveCommunityAsync();
        var deleted = await CreateActiveCommunityAsync();
        var client = fixture.UserClient(Guid.NewGuid());
        await JoinAsync(client, kept);
        await JoinAsync(client, deleted);
        await QueryAsync(
            "UPDATE Communities SET DeletedAt = NOW() WHERE Id = @id RETURNING Id",
            r => r.GetInt32(0),
            ("id", deleted));

        var page = await ListAsync(client);

        Assert.Equal(1, page.TotalCount);
        var item = Assert.Single(page.Items);
        Assert.Equal(kept, item.CommunityId);
        Assert.False(item.IsActive);
    }

    [Fact]
    public async Task OutboxPayload_HasUserIdCommunityIdAndEventTypeName()
    {
        var communityId = await CreateActiveCommunityAsync();
        var user = Guid.NewGuid();
        var client = fixture.UserClient(user);
        await JoinAsync(client, communityId);
        await LeaveAsync(client, communityId);

        var events = await OutboxForUserAsync(user);

        Assert.Equal(2, events.Count);
        Assert.Equal("MemberJoinedCommunity", events[0].EventType);
        Assert.Equal("MemberLeftCommunity", events[1].EventType);
        foreach (var message in events)
        {
            using var json = JsonDocument.Parse(message.Payload);
            var props = json.RootElement.EnumerateObject().ToDictionary(p => p.Name.ToLowerInvariant(), p => p.Value);
            Assert.Equal(user, props["userid"].GetGuid());
            Assert.Equal(communityId, props["communityid"].GetInt32());
        }
    }
}
