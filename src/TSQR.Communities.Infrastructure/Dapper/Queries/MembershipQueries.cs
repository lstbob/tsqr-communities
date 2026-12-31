namespace TSQR.Communities.Infrastructure.Dapper.Queries;

public sealed class MembershipQueries(ISqlUnitOfWork uow) : IMembershipQueries
{
    public async Task<PagedResult<MembershipListItem>> GetMembershipsAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var connection = uow.Connection;
        var totalCount = await connection.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*)
              FROM CommunityMemberships m
              JOIN Communities c ON c.Id = m.CommunityId
              WHERE m.UserId = @userId AND m.LeftAt IS NULL AND c.DeletedAt IS NULL",
            new { userId });

        var rows = await connection.QueryAsync<MembershipListItem>(
            @"SELECT m.CommunityId, c.Name AS CommunityName, c.Slug AS CommunitySlug,
                     m.JoinedAt, m.ActivatedAt, m.Position = 1 AS IsActive
              FROM (SELECT CommunityId, JoinedAt, ActivatedAt,
                           ROW_NUMBER() OVER (ORDER BY ActivatedAt DESC, CommunityId DESC) AS Position
                    FROM CommunityMemberships
                    WHERE UserId = @userId AND LeftAt IS NULL) m
              JOIN Communities c ON c.Id = m.CommunityId
              WHERE c.DeletedAt IS NULL
              ORDER BY m.ActivatedAt DESC, m.CommunityId DESC
              OFFSET @offset LIMIT @pageSize",
            new
            {
                userId,
                offset = (page - 1) * pageSize,
                pageSize,
            });

        return new PagedResult<MembershipListItem>(rows.ToList(), totalCount, page, pageSize);
    }
}
