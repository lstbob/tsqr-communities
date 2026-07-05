namespace TSQR.Communities.Domain;

public interface IDashboardQueries { Task<DashboardStatsData> GetStatsAsync(CancellationToken ct = default); }

public record DashboardStatsData(int TotalCommunities, int Active, int Pending, int Suspended, int Archived);
