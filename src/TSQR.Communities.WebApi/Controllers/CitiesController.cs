using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Communities.Application.CityCommands;
using TSQR.Communities.WebApi.Authorization;
using TSQR.Communities.WebApi.Controllers.Dtos;

namespace TSQR.Communities.WebApi.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/communities/cities")]
public sealed class CitiesController(ISqlUnitOfWork uow) : ControllerBase
{
    [HttpGet]
    public async Task<List<CityListItem>> GetAll([FromQuery] int? countryId)
    {
        var sql = countryId.HasValue
            ? "SELECT Id, Name, CountryId FROM Cities WHERE CountryId = @countryId ORDER BY Name"
            : "SELECT Id, Name, CountryId FROM Cities ORDER BY Name";
        var rows = await uow.Connection.QueryAsync<CityListItem>(sql, new { countryId });
        return rows.ToList();
    }
}

[ApiController]
[Route("api/communities/cities")]
[Authorize(Policy = AuthorizationPolicies.PlatformAdmin)]
public sealed class CitiesCommandController(
    IInteractor<CreateCityCommand, Result<CityId>> createCity
) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCityRequest request)
    {
        var result = await createCity.ExecuteAsync(
            new CreateCityCommand(request.Name, request.CountryId));
        if (!result.IsSuccess)
            return BadRequest(new ErrorResponse("CreateFailed", result.Error?.Message ?? "Failed to create city"));
        return Ok(new { id = result.Value!.Value });
    }
}
