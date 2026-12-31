using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Communities.Application.MembershipCommands;
using TSQR.Communities.WebApi.Authorization;
using TSQR.Communities.WebApi.Controllers.Dtos;

namespace TSQR.Communities.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/communities")]
public sealed class MembershipsController(
    IInteractor<JoinCommunityCommand, Result<MembershipResult>> join,
    IInteractor<LeaveCommunityCommand, Result> leave,
    IInteractor<SwitchActiveCommunityCommand, Result<MembershipResult>> switchActive,
    IMembershipQueries queries) : ControllerBase
{
    [HttpPost("{id:int}/membership")]
    public async Task<IActionResult> Join(int id)
    {
        if (CallerClaims.UserId(User) is not { } userId)
            return Forbidden();
        if (CommunityStaffGuard.IsCommunityStaffWithoutPlatformRole(User))
            return StaffForbidden();
        return ToResponse(await join.ExecuteAsync(new JoinCommunityCommand(userId, id)));
    }

    [HttpDelete("{id:int}/membership")]
    public async Task<IActionResult> Leave(int id)
    {
        if (CallerClaims.UserId(User) is not { } userId)
            return Forbidden();
        if (CommunityStaffGuard.IsCommunityStaffWithoutPlatformRole(User))
            return StaffForbidden();
        var result = await leave.ExecuteAsync(new LeaveCommunityCommand(userId, id));
        return result.IsSuccess ? NoContent() : ToError(result.Error!);
    }

    [HttpPut("{id:int}/membership/active")]
    public async Task<IActionResult> SwitchActive(int id)
    {
        if (CallerClaims.UserId(User) is not { } userId)
            return Forbidden();
        if (CommunityStaffGuard.IsCommunityStaffWithoutPlatformRole(User))
            return StaffForbidden();
        return ToResponse(await switchActive.ExecuteAsync(new SwitchActiveCommunityCommand(userId, id)));
    }

    [HttpGet("memberships/me")]
    public async Task<IActionResult> GetMine([FromQuery] int page = 1, [FromQuery] int pageSize = Pagination.DefaultPageSize)
    {
        if (CallerClaims.UserId(User) is not { } userId)
            return Forbidden();
        var (normalizedPage, normalizedPageSize) = Pagination.Normalize(page, pageSize);
        return Ok(await queries.GetMembershipsAsync(userId, normalizedPage, normalizedPageSize));
    }

    private IActionResult ToResponse(Result<MembershipResult> result) =>
        result.IsSuccess ? Ok(result.Value) : ToError(result.Error!);

    private ObjectResult Forbidden() =>
        StatusCode(StatusCodes.Status403Forbidden, new ErrorResponse("Forbidden", "The token has no valid subject."));

    private ObjectResult StaffForbidden() =>
        StatusCode(
            StatusCodes.Status403Forbidden,
            new ErrorResponse("StaffCannotChangeCommunity", "Community staff cannot choose their community themselves."));

    private ObjectResult ToError(Error error)
    {
        var body = new ErrorResponse(error.Code, error.Message);
        var status = error switch
        {
            NotFoundError => StatusCodes.Status404NotFound,
            ConflictError => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };
        return StatusCode(status, body);
    }
}
