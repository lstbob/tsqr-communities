namespace TSQR.Communities.Application.Queries;

public interface IMembershipQueries
{
    Task<PagedResult<MembershipListItem>> GetMembershipsAsync(
        Guid userId, int page, int pageSize, CancellationToken ct = default);
}
