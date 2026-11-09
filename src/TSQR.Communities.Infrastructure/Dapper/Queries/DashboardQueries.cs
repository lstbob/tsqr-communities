namespace TSQR.Communities.Infrastructure.Dapper.Queries;

public sealed class DashboardQueries(ISqlUnitOfWork uow) : IDashboardQueries
{
    public async Task<DashboardStatsData> GetStatsAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var db = uow.Connection;

        // CommunityStatus: PendingConfirmation=1, Active=2, Suspended=3, Archived=4
        const string activeCommunities = @"FROM Communities c
            JOIN Neighbourhoods n ON n.Id = c.NeighbourhoodId
            JOIN Cities ci ON ci.Id = n.CityId
            JOIN Countries co ON co.Id = ci.CountryId
            WHERE c.DeletedAt IS NULL
              AND n.DeletedAt IS NULL
              AND ci.DeletedAt IS NULL
              AND co.DeletedAt IS NULL";

        var totalCommunities = await db.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) {activeCommunities}");
        var active = await db.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) {activeCommunities} AND c.Status = 2");
        var pending = await db.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) {activeCommunities} AND c.Status = 1");
        var suspended = await db.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) {activeCommunities} AND c.Status = 3");
        var archived = await db.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) {activeCommunities} AND c.Status = 4");

        return new DashboardStatsData(totalCommunities, active, pending, suspended, archived);
    }
}
