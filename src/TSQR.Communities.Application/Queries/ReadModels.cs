namespace TSQR.Communities.Application.Queries;

public record CountryListItem(int Id, string Name, string Code);
public record CityListItem(int Id, string Name, int CountryId);
public record NeighbourhoodListItem(int Id, string Name, int CityId);

public record CommunityListItem(
    int Id,
    string Name,
    string Slug,
    string? ContactEmail,
    string? ContactPhone,
    int Status,
    string StatusName,
    string Neighbourhood,
    string City,
    string Country);

public record CommunityDetail(
    int Id,
    int NeighbourhoodId,
    string Name,
    string Slug,
    string Description,
    string? ContactEmail,
    string? ContactPhone,
    int Status,
    string StatusName,
    DateTime CreatedAt,
    string Neighbourhood,
    string City,
    string Country);

public sealed class PagedResult<T>(List<T> items, int totalCount, int page, int pageSize)
{
    public List<T> Items { get; } = items;
    public int TotalCount { get; } = totalCount;
    public int Page { get; } = page;
    public int PageSize { get; } = pageSize;
}

public sealed record MembershipListItem(
    int CommunityId,
    string CommunityName,
    string CommunitySlug,
    DateTime JoinedAt,
    DateTime ActivatedAt,
    bool IsActive);
