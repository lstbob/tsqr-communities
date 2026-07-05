using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Communities.WebApi.Controllers.Dtos;
using TSQR.Communities.WebApi.Queries;

namespace TSQR.Communities.WebApi.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/communities/dashboard")]
public sealed class DashboardController(
    IInteractor<GetDashboardStatsQuery, DashboardStats> getStats
) : ControllerBase
{
    [HttpGet("stats")]
    public async Task<DashboardStats> GetStats()
    {
        return await getStats.ExecuteAsync(new GetDashboardStatsQuery());
    }
}
