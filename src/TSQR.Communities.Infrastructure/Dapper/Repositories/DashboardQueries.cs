namespace TSQR.Communities.Infrastructure.Dapper.Repositories;

public sealed class DashboardQueries(ISqlUnitOfWork uow) : IDashboardQueries
{
    public async Task<DashboardStatsData> GetStatsAsync(CancellationToken ct = default)
    {
        var db = uow.Connection;

        // CommunityStatus: PendingConfirmation=1, Active=2, Suspended=3, Archived=4
        var totalCommunities = await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Communities");
        var active = await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Communities WHERE Status = 2");
        var pending = await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Communities WHERE Status = 1");
        var suspended = await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Communities WHERE Status = 3");
        var archived = await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Communities WHERE Status = 4");

        return new DashboardStatsData(totalCommunities, active, pending, suspended, archived);
    }
}
