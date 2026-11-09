namespace TSQR.Communities.Application.Queries;

public interface IDashboardQueries
{
    Task<DashboardStatsData> GetStatsAsync(CancellationToken ct = default);
}

public record DashboardStatsData(
    int TotalCommunities,
    int Active,
    int Pending,
    int Suspended,
    int Archived);
