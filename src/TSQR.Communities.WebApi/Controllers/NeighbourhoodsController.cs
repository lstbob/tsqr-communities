using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Communities.Application.NeighbourhoodCommands;
using TSQR.Communities.WebApi.Authorization;
using TSQR.Communities.WebApi.Controllers.Dtos;

namespace TSQR.Communities.WebApi.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/communities/neighbourhoods")]
public sealed class NeighbourhoodsController(ICommunityQueries queries) : ControllerBase
{
    [HttpGet]
    public async Task<PagedResult<NeighbourhoodListItem>> GetAll(
        [FromQuery] int? cityId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Pagination.DefaultPageSize)
    {
        var (normalizedPage, normalizedPageSize) = Pagination.Normalize(page, pageSize);
        return await queries.GetNeighbourhoodsAsync(
            cityId, normalizedPage, normalizedPageSize);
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
