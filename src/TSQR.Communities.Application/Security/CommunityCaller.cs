namespace TSQR.Communities.Application.Security;

public sealed record CommunityCaller(bool IsPlatformAdmin, int? CommunityId)
{
    public const string ForbiddenCode = "Forbidden";

    public bool CanManage(CommunityId target) => IsPlatformAdmin || CommunityId == target.Value;
}
