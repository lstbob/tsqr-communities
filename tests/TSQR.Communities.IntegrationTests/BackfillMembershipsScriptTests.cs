using System.Diagnostics;
using System.Net;
using Npgsql;

namespace TSQR.Communities.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public sealed class BackfillMembershipsScriptTests(PostgresFixture fixture) : IAsyncLifetime
{
    private sealed record MembershipDto(int CommunityId, string CommunityName, bool IsActive);

    private sealed record Row(Guid UserId, int CommunityId, DateTime JoinedAt, DateTime ActivatedAt, DateTime? LeftAt, int Id);

    private readonly string _autheoDatabase = "tsqr_autheo_" + Guid.NewGuid().ToString("N");

    private NpgsqlConnectionStringBuilder Builder(string database)
    {
        var builder = new NpgsqlConnectionStringBuilder(fixture.ConnectionString) { Database = database };
        builder.Pooling = false;
        return builder;
    }

    private string Url(string database)
    {
        var b = Builder(database);
        return $"postgresql://{Uri.EscapeDataString(b.Username!)}:{Uri.EscapeDataString(b.Password!)}@{b.Host}:{b.Port}/{database}";
    }

    private async Task ExecuteAsync(string database, string sql, params (string Name, object Value)[] args)
    {
        await using var connection = new NpgsqlConnection(Builder(database).ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in args)
            command.Parameters.AddWithValue(name, value);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<List<Row>> RowsAsync(params Guid[] users)
    {
        await using var connection = new NpgsqlConnection(Builder(PostgresFixture.Database).ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            @"SELECT UserId, CommunityId, JoinedAt, ActivatedAt, LeftAt, Id FROM CommunityMemberships
              WHERE UserId = ANY(@users) ORDER BY UserId, CommunityId", connection);
        command.Parameters.AddWithValue("users", users);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<Row>();
        while (await reader.ReadAsync())
            rows.Add(new Row(reader.GetGuid(0), reader.GetInt32(1), reader.GetDateTime(2), reader.GetDateTime(3),
                reader.IsDBNull(4) ? null : reader.GetDateTime(4), reader.GetInt32(5)));
        return rows;
    }

    private async Task<long> OutboxCountAsync()
    {
        await using var connection = new NpgsqlConnection(Builder(PostgresFixture.Database).ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT COUNT(*) FROM OutboxMessages", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    public async Task InitializeAsync()
    {
        await ExecuteAsync("postgres", $"CREATE DATABASE \"{_autheoDatabase}\"");
        await ExecuteAsync(_autheoDatabase,
            @"CREATE TABLE community_memberships (
                user_id UUID NOT NULL,
                community_id INTEGER NOT NULL,
                joined_at TIMESTAMPTZ NOT NULL,
                left_at TIMESTAMPTZ NULL,
                PRIMARY KEY (user_id, community_id))");
    }

    public async Task DisposeAsync() =>
        await ExecuteAsync("postgres", $"DROP DATABASE IF EXISTS \"{_autheoDatabase}\" WITH (FORCE)");

    private async Task<int> CreateActiveCommunityAsync()
    {
        var admin = fixture.AdminClient();
        var id = await ApiData.QuickRegisterAsync(admin);
        var confirm = await admin.PatchAsync($"/api/communities/{id}/confirm", null);
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        return id;
    }

    private Task AutheoRowAsync(Guid user, int community, DateTime joinedAt, DateTime? leftAt = null) =>
        ExecuteAsync(_autheoDatabase,
            "INSERT INTO community_memberships (user_id, community_id, joined_at, left_at) VALUES (@u, @c, @j, @l)",
            ("u", user), ("c", community), ("j", joinedAt), ("l", (object?)leftAt ?? DBNull.Value));

    private static DateTime Utc(string value) =>
        DateTime.SpecifyKind(DateTime.Parse(value, null, System.Globalization.DateTimeStyles.AdjustToUniversal), DateTimeKind.Utc);

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TSQR.Communities.sln")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    private sealed record ScriptResult(int ExitCode, string Output);

    private async Task<ScriptResult> RunAsync(string? missing = null)
    {
        var info = new ProcessStartInfo("bash")
        {
            WorkingDirectory = RepositoryRoot(),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        info.ArgumentList.Add("scripts/backfill-memberships.sh");
        info.Environment["AUTHEO_DATABASE_URL"] = Url(_autheoDatabase);
        info.Environment["COMMUNITIES_DATABASE_URL"] = Url(PostgresFixture.Database);
        if (missing is not null)
            info.Environment.Remove(missing);

        using var process = Process.Start(info)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return new ScriptResult(process.ExitCode, await stdout + await stderr);
    }

    private async Task<ScriptResult> RunOkAsync()
    {
        var result = await RunAsync();
        Assert.True(result.ExitCode == 0, $"Script failed with {result.ExitCode}: {result.Output}");
        return result;
    }

    [Fact]
    public async Task ActiveAutheoMembershipsAreCopiedWithTheJoinTime()
    {
        var community = await CreateActiveCommunityAsync();
        var ana = Guid.NewGuid();
        var joined = Utc("2026-03-01T10:00:00Z");
        await AutheoRowAsync(ana, community, joined);

        await RunOkAsync();

        var row = Assert.Single(await RowsAsync(ana));
        Assert.Equal(community, row.CommunityId);
        Assert.Equal(joined, row.JoinedAt.ToUniversalTime());
        Assert.Equal(joined, row.ActivatedAt.ToUniversalTime());
        Assert.Null(row.LeftAt);
    }

    [Fact]
    public async Task AMembershipThatTheMemberLeftInAutheoIsNotCopied()
    {
        var community = await CreateActiveCommunityAsync();
        var boris = Guid.NewGuid();
        await AutheoRowAsync(boris, community, Utc("2026-02-01T10:00:00Z"), Utc("2026-04-01T10:00:00Z"));

        await RunOkAsync();

        Assert.Empty(await RowsAsync(boris));
    }

    [Fact]
    public async Task AMembershipOfACommunityThatDoesNotExistIsSkipped()
    {
        var community = await CreateActiveCommunityAsync();
        var ana = Guid.NewGuid();
        await AutheoRowAsync(ana, 987654, Utc("2026-03-01T10:00:00Z"));
        await AutheoRowAsync(ana, community, Utc("2026-03-02T10:00:00Z"));

        var result = await RunOkAsync();

        Assert.Contains("1", result.Output);
        Assert.Matches(@"(?i)skipped\D*1\b", result.Output);
        var row = Assert.Single(await RowsAsync(ana));
        Assert.Equal(community, row.CommunityId);
    }

    [Fact]
    public async Task AMembershipThatAUserChangedAfterTheMoveIsKeptAsItIs()
    {
        var community = await CreateActiveCommunityAsync();
        var ana = Guid.NewGuid();
        var left = Utc("2026-05-01T10:00:00Z");
        await ExecuteAsync(PostgresFixture.Database,
            "INSERT INTO CommunityMemberships (UserId, CommunityId, JoinedAt, ActivatedAt, LeftAt) VALUES (@u, @c, @j, @j, @l)",
            ("u", ana), ("c", community), ("j", Utc("2026-03-01T10:00:00Z")), ("l", left));
        await AutheoRowAsync(ana, community, Utc("2026-03-01T10:00:00Z"));

        await RunOkAsync();

        var row = Assert.Single(await RowsAsync(ana));
        Assert.Equal(left, row.LeftAt?.ToUniversalTime());
    }

    [Fact]
    public async Task AMembershipWithALaterActivationIsKeptAsItIs()
    {
        var community = await CreateActiveCommunityAsync();
        var ana = Guid.NewGuid();
        var activated = Utc("2026-06-01T10:00:00Z");
        await ExecuteAsync(PostgresFixture.Database,
            "INSERT INTO CommunityMemberships (UserId, CommunityId, JoinedAt, ActivatedAt, LeftAt) VALUES (@u, @c, @j, @a, NULL)",
            ("u", ana), ("c", community), ("j", Utc("2026-03-01T10:00:00Z")), ("a", activated));
        await AutheoRowAsync(ana, community, Utc("2026-03-01T10:00:00Z"));

        await RunOkAsync();

        var row = Assert.Single(await RowsAsync(ana));
        Assert.Equal(activated, row.ActivatedAt.ToUniversalTime());
    }

    [Fact]
    public async Task ASecondRunChangesNothing()
    {
        var first = await CreateActiveCommunityAsync();
        var second = await CreateActiveCommunityAsync();
        var ana = Guid.NewGuid();
        await AutheoRowAsync(ana, first, Utc("2026-03-01T10:00:00Z"));
        await AutheoRowAsync(ana, second, Utc("2026-02-01T10:00:00Z"));
        await RunOkAsync();
        var afterFirst = await RowsAsync(ana);

        await RunOkAsync();

        Assert.Equal(2, afterFirst.Count);
        Assert.Equal(afterFirst, await RowsAsync(ana));
    }

    [Fact]
    public async Task TheScriptWritesNoOutboxMessage()
    {
        var community = await CreateActiveCommunityAsync();
        var ana = Guid.NewGuid();
        await AutheoRowAsync(ana, community, Utc("2026-03-01T10:00:00Z"));
        var before = await OutboxCountAsync();

        await RunOkAsync();

        Assert.Single(await RowsAsync(ana));
        Assert.Equal(before, await OutboxCountAsync());
    }

    [Fact]
    public async Task AMemberWhoJoinedBeforeTheMoveSeesTheCommunityAsActiveAndCanLeaveIt()
    {
        var lozenets = await CreateActiveCommunityAsync();
        var vitosha = await CreateActiveCommunityAsync();
        var ana = Guid.NewGuid();
        await AutheoRowAsync(ana, lozenets, Utc("2026-03-01T10:00:00Z"));
        await AutheoRowAsync(ana, vitosha, Utc("2026-02-01T10:00:00Z"));
        await RunOkAsync();
        var client = fixture.UserClient(ana);

        var page = await ApiData.GetAsync<PageDto<MembershipDto>>(client, "/api/communities/memberships/me?page=1&pageSize=50");

        Assert.Equal(2, page.Items.Count);
        Assert.Contains(page.Items, m => m.CommunityId == vitosha && !m.IsActive);
        Assert.Contains(page.Items, m => m.CommunityId == lozenets && m.IsActive);
        Assert.Single(page.Items, m => m.IsActive);

        var leave = await client.DeleteAsync($"/api/communities/{lozenets}/membership");
        Assert.True(leave.IsSuccessStatusCode, $"Leave returned {leave.StatusCode}");
    }

    [Theory]
    [InlineData("AUTHEO_DATABASE_URL")]
    [InlineData("COMMUNITIES_DATABASE_URL")]
    public async Task TheScriptNeedsBothDatabaseUrls(string missing)
    {
        var community = await CreateActiveCommunityAsync();
        var ana = Guid.NewGuid();
        await AutheoRowAsync(ana, community, Utc("2026-03-01T10:00:00Z"));

        var result = await RunAsync(missing);

        Assert.True(File.Exists(Path.Combine(RepositoryRoot(), "scripts", "backfill-memberships.sh")),
            "scripts/backfill-memberships.sh is missing.");
        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains(missing, result.Output);
        Assert.DoesNotContain("No such file", result.Output);
        Assert.Empty(await RowsAsync(ana));
    }

    [Fact]
    public void TheReadmeDescribesTheScript()
    {
        var path = Path.Combine(RepositoryRoot(), "README.md");
        Assert.True(File.Exists(path), "README.md is missing.");
        var text = File.ReadAllText(path);

        Assert.Contains("scripts/backfill-memberships.sh", text);
        Assert.Contains("AUTHEO_DATABASE_URL", text);
        Assert.Contains("COMMUNITIES_DATABASE_URL", text);
        Assert.Matches(@"(?i)\b(when to run|run (it )?(this|the script)?\s*(one time|once)|one time|once)\b", text);
        Assert.Matches(@"(?m)^\s*(AUTHEO_DATABASE_URL=\S+.*)?\./scripts/backfill-memberships\.sh|bash scripts/backfill-memberships\.sh", text);
    }
}
