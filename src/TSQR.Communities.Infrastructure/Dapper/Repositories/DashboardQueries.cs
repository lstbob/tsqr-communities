namespace TSQR.Communities.Infrastructure.Dapper.Repositories;

public sealed class DashboardQueries(string connectionString) : IDashboardQueries
{
    public async Task<DashboardStatsData> GetStatsAsync(CancellationToken ct = default)
    {
        using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct);

        // CommunityStatus: PendingConfirmation=1, Active=2, Suspended=3, Archived=4
        var totalCommunities = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Communities");
        var active = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Communities WHERE Status = 2");
        var pending = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Communities WHERE Status = 1");
        var suspended = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Communities WHERE Status = 3");
        var archived = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Communities WHERE Status = 4");

        return new DashboardStatsData(totalCommunities, active, pending, suspended, archived);
    }
}
