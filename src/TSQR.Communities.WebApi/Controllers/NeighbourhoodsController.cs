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
    public async Task<PagedResult<NeighbourhoodListItem>> GetAll(
        [FromQuery] int? cityId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Pagination.DefaultPageSize)
    {
        var (normalizedPage, normalizedPageSize) = Pagination.Normalize(page, pageSize);

        const string filter = @"WHERE n.DeletedAt IS NULL
                  AND (CAST(@cityId AS INTEGER) IS NULL OR n.CityId = @cityId)
                  AND EXISTS (
                      SELECT 1
                      FROM Cities ci
                      JOIN Countries co ON co.Id = ci.CountryId
                      WHERE ci.Id = n.CityId
                        AND ci.DeletedAt IS NULL
                        AND co.DeletedAt IS NULL)";
        var totalCount = await uow.Connection.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM Neighbourhoods n {filter}", new { cityId });

        var rows = await uow.Connection.QueryAsync<NeighbourhoodListItem>(
            $@"SELECT n.Id, n.Name, n.CityId
               FROM Neighbourhoods n
               {filter}
               ORDER BY n.Name, n.Id
               OFFSET @offset LIMIT @pageSize",
            new
            {
                cityId,
                offset = ((long)normalizedPage - 1) * normalizedPageSize,
                pageSize = normalizedPageSize,
            });

        return new PagedResult<NeighbourhoodListItem>(
            rows.ToList(), totalCount, normalizedPage, normalizedPageSize);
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
