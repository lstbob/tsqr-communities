namespace TSQR.Communities.E2E.Support;

public sealed class CommunitiesState
{
    public const string Description = "Shared tools for the e2e suite.";

    public int CountryId { get; set; }

    public string CountryName { get; set; } = string.Empty;

    public int CityId { get; set; }

    public string CityName { get; set; } = string.Empty;

    public int NeighbourhoodId { get; set; }

    public string NeighbourhoodName { get; set; } = string.Empty;

    public int CommunityId { get; set; }

    public string CommunityName { get; set; } = string.Empty;

    public string CommunityDescription => Description;
}
