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
    public async Task<PagedResult<CityListItem>> GetAll(
        [FromQuery] int? countryId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Pagination.DefaultPageSize)
    {
        var (normalizedPage, normalizedPageSize) = Pagination.Normalize(page, pageSize);

        const string filter = @"WHERE c.DeletedAt IS NULL
                  AND (CAST(@countryId AS INTEGER) IS NULL OR c.CountryId = @countryId)
                  AND EXISTS (
                      SELECT 1 FROM Countries co
                      WHERE co.Id = c.CountryId AND co.DeletedAt IS NULL)";
        var totalCount = await uow.Connection.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM Cities c {filter}", new { countryId });

        var rows = await uow.Connection.QueryAsync<CityListItem>(
            $@"SELECT c.Id, c.Name, c.CountryId
               FROM Cities c
               {filter}
               ORDER BY c.Name, c.Id
               OFFSET @offset LIMIT @pageSize",
            new
            {
                countryId,
                offset = ((long)normalizedPage - 1) * normalizedPageSize,
                pageSize = normalizedPageSize,
            });

        return new PagedResult<CityListItem>(
            rows.ToList(), totalCount, normalizedPage, normalizedPageSize);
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
