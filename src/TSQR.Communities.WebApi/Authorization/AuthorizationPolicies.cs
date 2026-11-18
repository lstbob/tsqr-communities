using TSQR.Common.Authorization;

namespace TSQR.Communities.WebApi.Authorization;

/// <summary>
/// Permission-backed policies shared by the communities write APIs. The
/// underlying policies are registered by <c>AddTsqrApiDefaults</c>.
/// </summary>
public static class AuthorizationPolicies
{
    /// <summary>Platform-wide administration, including geography and community confirmation.</summary>
    public const string PlatformAdmin = Permissions.GeographyManage;

    /// <summary>Community-level moderation: create and update community records.</summary>
    public const string CommunityModerator = Permissions.CommunitiesManage;
}
