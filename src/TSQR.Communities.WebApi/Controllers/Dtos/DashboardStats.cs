namespace TSQR.Communities.WebApi.Controllers.Dtos;

public record DashboardStats(
    int TotalCommunities,
    int Active,
    int Pending,
    int Suspended,
    int Archived);
