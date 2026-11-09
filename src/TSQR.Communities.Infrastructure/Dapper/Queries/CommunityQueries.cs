namespace TSQR.Communities.Infrastructure.Dapper.Queries;

public sealed class CommunityQueries(ISqlUnitOfWork uow) : ICommunityQueries
{
    public async Task<PagedResult<CountryListItem>> GetCountriesAsync(
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        const string filter = "WHERE DeletedAt IS NULL";
        var connection = uow.Connection;
        var totalCount = await connection.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM Countries {filter}");

        var rows = await connection.QueryAsync<CountryListItem>(
            $@"SELECT Id, Name, Code
               FROM Countries
               {filter}
               ORDER BY Name, Id
               OFFSET @offset LIMIT @pageSize",
            new
            {
                offset = Offset(page, pageSize),
                pageSize,
            });

        return new PagedResult<CountryListItem>(
            rows.ToList(), totalCount, page, pageSize);
    }

    public async Task<PagedResult<CityListItem>> GetCitiesAsync(
        int? countryId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        const string filter = @"WHERE c.DeletedAt IS NULL
                  AND (CAST(@countryId AS INTEGER) IS NULL OR c.CountryId = @countryId)
                  AND EXISTS (
                      SELECT 1 FROM Countries co
                      WHERE co.Id = c.CountryId AND co.DeletedAt IS NULL)";
        var connection = uow.Connection;
        var totalCount = await connection.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM Cities c {filter}", new { countryId });

        var rows = await connection.QueryAsync<CityListItem>(
            $@"SELECT c.Id, c.Name, c.CountryId
               FROM Cities c
               {filter}
               ORDER BY c.Name, c.Id
               OFFSET @offset LIMIT @pageSize",
            new
            {
                countryId,
                offset = Offset(page, pageSize),
                pageSize,
            });

        return new PagedResult<CityListItem>(
            rows.ToList(), totalCount, page, pageSize);
    }

    public async Task<PagedResult<NeighbourhoodListItem>> GetNeighbourhoodsAsync(
        int? cityId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        const string filter = @"WHERE n.DeletedAt IS NULL
                  AND (CAST(@cityId AS INTEGER) IS NULL OR n.CityId = @cityId)
                  AND EXISTS (
                      SELECT 1
                      FROM Cities ci
                      JOIN Countries co ON co.Id = ci.CountryId
                      WHERE ci.Id = n.CityId
                        AND ci.DeletedAt IS NULL
                        AND co.DeletedAt IS NULL)";
        var connection = uow.Connection;
        var totalCount = await connection.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM Neighbourhoods n {filter}", new { cityId });

        var rows = await connection.QueryAsync<NeighbourhoodListItem>(
            $@"SELECT n.Id, n.Name, n.CityId
               FROM Neighbourhoods n
               {filter}
               ORDER BY n.Name, n.Id
               OFFSET @offset LIMIT @pageSize",
            new
            {
                cityId,
                offset = Offset(page, pageSize),
                pageSize,
            });

        return new PagedResult<NeighbourhoodListItem>(
            rows.ToList(), totalCount, page, pageSize);
    }

    public async Task<PagedResult<CommunityListItem>> GetCommunitiesAsync(
        string? country,
        string? city,
        int? status,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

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
            offset = Offset(page, pageSize),
            pageSize,
        };

        var connection = uow.Connection;
        var totalCount = await connection.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) {filter}", args);

        var rows = await connection.QueryAsync<CommunityListItem>(
            $@"SELECT c.Id, c.Name, c.Slug, c.ContactEmail, c.ContactPhone,
                      CAST(c.Status AS INTEGER) AS Status,
                      CASE c.Status
                          WHEN 1 THEN 'PendingConfirmation'
                          WHEN 2 THEN 'Active'
                          WHEN 3 THEN 'Suspended'
                          WHEN 4 THEN 'Archived'
                      END AS StatusName,
                      n.Name AS Neighbourhood, ci.Name AS City, co.Name AS Country
               {filter}
               ORDER BY c.CreatedAt DESC, c.Id DESC
               OFFSET @offset LIMIT @pageSize",
            args);

        return new PagedResult<CommunityListItem>(
            rows.ToList(), totalCount, page, pageSize);
    }

    public async Task<CommunityDetail?> GetCommunityByIdAsync(
        int id,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        const string sql = @"SELECT c.Id, c.NeighbourhoodId, c.Name, c.Slug, c.Description,
                                    c.ContactEmail, c.ContactPhone,
                                    CAST(c.Status AS INTEGER) AS Status,
                                    CASE c.Status
                                        WHEN 1 THEN 'PendingConfirmation'
                                        WHEN 2 THEN 'Active'
                                        WHEN 3 THEN 'Suspended'
                                        WHEN 4 THEN 'Archived'
                                    END AS StatusName,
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

        return await uow.Connection.QuerySingleOrDefaultAsync<CommunityDetail>(
            sql, new { id });
    }

    private static long Offset(int page, int pageSize) =>
        ((long)page - 1) * pageSize;
}
