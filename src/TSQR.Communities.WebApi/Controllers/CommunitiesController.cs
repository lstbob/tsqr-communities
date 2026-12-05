using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Communities.Application.CommunityCommands;
using TSQR.Communities.Application.Security;
using TSQR.Communities.WebApi.Authorization;
using TSQR.Communities.WebApi.Controllers.Dtos;

namespace TSQR.Communities.WebApi.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/communities")]
public sealed class CommunitiesReadController(ICommunityQueries queries) : ControllerBase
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
        return await queries.GetCommunitiesAsync(
            country, city, status, normalizedPage, normalizedPageSize);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CommunityDetail>> GetById(int id)
    {
        var result = await queries.GetCommunityByIdAsync(id);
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
    IInteractor<SuspendCommunityCommand, Result> suspendCommunity,
    IInteractor<ArchiveCommunityCommand, Result> archiveCommunity,
    IInteractor<QuickRegisterCommunityCommand, Result<CommunityId>> quickRegister,
    IAuthorizationService authorization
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
        var isAdmin = (await authorization.AuthorizeAsync(User, AuthorizationPolicies.PlatformAdmin)).Succeeded;
        var caller = new CommunityCaller(isAdmin, CallerClaims.CommunityId(User));
        var result = await updateCommunity.ExecuteAsync(
            new UpdateCommunityCommand(request.Id, request.Name, request.Description, request.ContactEmail, request.ContactPhone, caller));
        if (!result.IsSuccess && result.Error?.Code == CommunityCaller.ForbiddenCode)
            return StatusCode(StatusCodes.Status403Forbidden, new ErrorResponse("Forbidden", result.Error.Message));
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

    [HttpPatch("{id}/suspend")]
    [Authorize(Policy = AuthorizationPolicies.PlatformAdmin)]
    public async Task<IActionResult> Suspend(int id)
    {
        var result = await suspendCommunity.ExecuteAsync(new SuspendCommunityCommand(id));
        if (!result.IsSuccess)
            return BadRequest(new ErrorResponse("SuspendFailed", result.Error?.Message ?? "Failed to suspend community"));
        return Ok();
    }

    [HttpPatch("{id}/archive")]
    [Authorize(Policy = AuthorizationPolicies.PlatformAdmin)]
    public async Task<IActionResult> Archive(int id)
    {
        var result = await archiveCommunity.ExecuteAsync(new ArchiveCommunityCommand(id));
        if (!result.IsSuccess)
            return BadRequest(new ErrorResponse("ArchiveFailed", result.Error?.Message ?? "Failed to archive community"));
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
