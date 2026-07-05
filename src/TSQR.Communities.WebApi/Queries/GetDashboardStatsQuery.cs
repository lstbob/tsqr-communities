using TSQR.Communities.WebApi.Controllers.Dtos;

namespace TSQR.Communities.WebApi.Queries;

public record GetDashboardStatsQuery;

public sealed class GetDashboardStatsHandler(IDashboardQueries dashboardQueries)
    : IInteractor<GetDashboardStatsQuery, DashboardStats>
{
    public async Task<DashboardStats> ExecuteAsync(GetDashboardStatsQuery query, CancellationToken ct = default)
    {
        var data = await dashboardQueries.GetStatsAsync(ct);
        return new DashboardStats(data.TotalCommunities, data.Active, data.Pending, data.Suspended, data.Archived);
    }
}
