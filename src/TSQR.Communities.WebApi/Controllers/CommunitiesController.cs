using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Communities.Application.CommunityCommands;
using TSQR.Communities.WebApi.Authorization;
using TSQR.Communities.WebApi.Controllers.Dtos;

namespace TSQR.Communities.WebApi.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/communities")]
public sealed class CommunitiesReadController(ISqlUnitOfWork uow) : ControllerBase
{
    [HttpGet]
    public async Task<PagedResult<CommunityListItem>> GetAll(
        [FromQuery] string? country,
        [FromQuery] string? city,
        [FromQuery] int? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Pagination.DefaultPageSize)
    {
        var (normalizedPage, normalizedPageSize) = Pagination.Normalize(page, pageSize);

        const string filter = @"FROM Communities c
                    JOIN Neighbourhoods n ON n.Id = c.NeighbourhoodId
                    JOIN Cities ci ON ci.Id = n.CityId
                    JOIN Countries co ON co.Id = ci.CountryId
                    WHERE c.DeletedAt IS NULL
                      AND n.DeletedAt IS NULL
                      AND ci.DeletedAt IS NULL
                      AND co.DeletedAt IS NULL
                      AND (@country IS NULL OR co.Name ILIKE '%' || @country || '%')
                      AND (@city IS NULL OR ci.Name ILIKE '%' || @city || '%')
                      AND (CAST(@status AS INTEGER) IS NULL OR c.Status = @status)";

        var args = new
        {
            country,
            city,
            status,
            offset = ((long)normalizedPage - 1) * normalizedPageSize,
            pageSize = normalizedPageSize,
        };

        var totalCount = await uow.Connection.ExecuteScalarAsync<int>($"SELECT COUNT(*) {filter}", args);

        var sql = $@"SELECT c.Id, c.Name, c.Slug, c.ContactEmail, c.ContactPhone,
                           CAST(c.Status AS INTEGER) AS Status,
                           CASE c.Status WHEN 1 THEN 'PendingConfirmation' WHEN 2 THEN 'Active' WHEN 3 THEN 'Suspended' WHEN 4 THEN 'Archived' END AS StatusName,
                           n.Name AS Neighbourhood, ci.Name AS City, co.Name AS Country
                    {filter}
                    ORDER BY c.CreatedAt DESC, c.Id DESC
                    OFFSET @offset LIMIT @pageSize";
        var rows = await uow.Connection.QueryAsync<CommunityListItem>(sql, args);
        return new PagedResult<CommunityListItem>(rows.ToList(), totalCount, normalizedPage, normalizedPageSize);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CommunityDetail>> GetById(int id)
    {
        var sql = @"SELECT c.Id, c.NeighbourhoodId, c.Name, c.Slug, c.Description,
                           c.ContactEmail, c.ContactPhone,
                           CAST(c.Status AS INTEGER) AS Status,
                           CASE c.Status WHEN 1 THEN 'PendingConfirmation' WHEN 2 THEN 'Active' WHEN 3 THEN 'Suspended' WHEN 4 THEN 'Archived' END AS StatusName,
                           c.CreatedAt,
                           n.Name AS Neighbourhood, ci.Name AS City, co.Name AS Country
                    FROM Communities c
                    JOIN Neighbourhoods n ON n.Id = c.NeighbourhoodId
                    JOIN Cities ci ON ci.Id = n.CityId
                    JOIN Countries co ON co.Id = ci.CountryId
                    WHERE c.Id = @id
                      AND c.DeletedAt IS NULL
                      AND n.DeletedAt IS NULL
                      AND ci.DeletedAt IS NULL
                      AND co.DeletedAt IS NULL";
        var result = await uow.Connection.QuerySingleOrDefaultAsync<CommunityDetail>(sql, new { id });
        if (result is null) return NotFound();
        return result;
    }
}

[ApiController]
[Route("api/communities")]
[Authorize(Policy = AuthorizationPolicies.CommunityModerator)]
public sealed class CommunitiesCommandController(
    IInteractor<CreateCommunityCommand, Result<CommunityId>> createCommunity,
    IInteractor<UpdateCommunityCommand, Result> updateCommunity,
    IInteractor<ConfirmCommunityCommand, Result> confirmCommunity,
    IInteractor<QuickRegisterCommunityCommand, Result<CommunityId>> quickRegister
) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCommunityRequest request)
    {
        var result = await createCommunity.ExecuteAsync(
            new CreateCommunityCommand(request.NeighbourhoodId, request.Name, request.Description, request.ContactEmail, request.ContactPhone));
        if (!result.IsSuccess)
            return BadRequest(new ErrorResponse("CreateFailed", result.Error?.Message ?? "Failed to create community"));
        return Ok(new { id = result.Value!.Value });
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateCommunityRequest request)
    {
        var result = await updateCommunity.ExecuteAsync(
            new UpdateCommunityCommand(request.Id, request.Name, request.Description, request.ContactEmail, request.ContactPhone));
        if (!result.IsSuccess)
            return BadRequest(new ErrorResponse("UpdateFailed", result.Error?.Message ?? "Failed to update community"));
        return Ok();
    }

    [HttpPatch("{id}/confirm")]
    [Authorize(Policy = AuthorizationPolicies.PlatformAdmin)]
    public async Task<IActionResult> Confirm(int id)
    {
        var result = await confirmCommunity.ExecuteAsync(new ConfirmCommunityCommand(id));
        if (!result.IsSuccess)
            return BadRequest(new ErrorResponse("ConfirmFailed", result.Error?.Message ?? "Failed to confirm community"));
        return Ok();
    }

    [HttpPost("quick-register")]
    public async Task<IActionResult> QuickRegister([FromBody] QuickRegisterCommunityRequest request)
    {
        var result = await quickRegister.ExecuteAsync(
            new QuickRegisterCommunityCommand(request.Country, request.City, request.Neighbourhood,
                request.Name, request.Description, request.ContactEmail, request.ContactPhone));
        if (!result.IsSuccess)
            return BadRequest(new ErrorResponse("QuickRegisterFailed", result.Error?.Message ?? "Failed to register community"));
        return Ok(new { id = result.Value!.Value });
    }
}
