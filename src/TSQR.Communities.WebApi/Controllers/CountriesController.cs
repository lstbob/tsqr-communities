using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Communities.Application.CountryCommands;
using TSQR.Communities.WebApi.Authorization;
using TSQR.Communities.WebApi.Controllers.Dtos;

namespace TSQR.Communities.WebApi.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/communities/countries")]
public sealed class CountriesController(ISqlUnitOfWork uow) : ControllerBase
{
    [HttpGet]
    public async Task<PagedResult<CountryListItem>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Pagination.DefaultPageSize)
    {
        var (normalizedPage, normalizedPageSize) = Pagination.Normalize(page, pageSize);

        const string filter = "WHERE DeletedAt IS NULL";
        var totalCount = await uow.Connection.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM Countries {filter}");
        var rows = await uow.Connection.QueryAsync<CountryListItem>(
            $@"SELECT Id, Name, Code
               FROM Countries
               {filter}
               ORDER BY Name, Id
               OFFSET @offset LIMIT @pageSize",
            new
            {
                offset = ((long)normalizedPage - 1) * normalizedPageSize,
                pageSize = normalizedPageSize,
            });

        return new PagedResult<CountryListItem>(
            rows.ToList(), totalCount, normalizedPage, normalizedPageSize);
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
