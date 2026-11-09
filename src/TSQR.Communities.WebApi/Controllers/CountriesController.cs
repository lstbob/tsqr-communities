using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Communities.Application.CountryCommands;
using TSQR.Communities.WebApi.Authorization;
using TSQR.Communities.WebApi.Controllers.Dtos;

namespace TSQR.Communities.WebApi.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/communities/countries")]
public sealed class CountriesController(ICommunityQueries queries) : ControllerBase
{
    [HttpGet]
    public async Task<PagedResult<CountryListItem>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Pagination.DefaultPageSize)
    {
        var (normalizedPage, normalizedPageSize) = Pagination.Normalize(page, pageSize);
        return await queries.GetCountriesAsync(normalizedPage, normalizedPageSize);
    }
}

[ApiController]
[Route("api/communities/countries")]
[Authorize(Policy = AuthorizationPolicies.PlatformAdmin)]
public sealed class CountriesCommandController(
    IInteractor<CreateCountryCommand, Result<CountryId>> createCountry
) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCountryRequest request)
    {
        var result = await createCountry.ExecuteAsync(
            new CreateCountryCommand(request.Name, request.Code));
        if (!result.IsSuccess)
            return BadRequest(new ErrorResponse("CreateFailed", result.Error?.Message ?? "Failed to create country"));
        return Ok(new { id = result.Value!.Value });
    }
}
