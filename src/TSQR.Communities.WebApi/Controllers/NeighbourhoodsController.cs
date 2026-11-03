using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Communities.Application.NeighbourhoodCommands;
using TSQR.Communities.WebApi.Authorization;
using TSQR.Communities.WebApi.Controllers.Dtos;

namespace TSQR.Communities.WebApi.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/communities/neighbourhoods")]
public sealed class NeighbourhoodsController(ISqlUnitOfWork uow) : ControllerBase
{
    [HttpGet]
    public async Task<List<NeighbourhoodListItem>> GetAll([FromQuery] int? cityId)
    {
        var sql = cityId.HasValue
            ? "SELECT Id, Name, CityId FROM Neighbourhoods WHERE CityId = @cityId ORDER BY Name"
            : "SELECT Id, Name, CityId FROM Neighbourhoods ORDER BY Name";
        var rows = await uow.Connection.QueryAsync<NeighbourhoodListItem>(sql, new { cityId });
        return rows.ToList();
    }
}

[ApiController]
[Route("api/communities/neighbourhoods")]
[Authorize(Policy = AuthorizationPolicies.PlatformAdmin)]
public sealed class NeighbourhoodsCommandController(
    IInteractor<CreateNeighbourhoodCommand, Result<NeighbourhoodId>> createNeighbourhood
) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateNeighbourhoodRequest request)
    {
        var result = await createNeighbourhood.ExecuteAsync(
            new CreateNeighbourhoodCommand(request.Name, request.CityId));
        if (!result.IsSuccess)
            return BadRequest(new ErrorResponse("CreateFailed", result.Error?.Message ?? "Failed to create neighbourhood"));
        return Ok(new { id = result.Value!.Value });
    }
}
