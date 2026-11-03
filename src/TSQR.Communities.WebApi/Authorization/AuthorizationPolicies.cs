namespace TSQR.Communities.WebApi.Authorization;

/// <summary>
/// Named authorization policies shared by the communities write APIs.
/// </summary>
public static class AuthorizationPolicies
{
    /// <summary>Platform-wide administration, including geography and community confirmation.</summary>
    public const string PlatformAdmin = "PlatformAdmin";

    /// <summary>Community-level moderation: create and update community records.</summary>
    public const string CommunityModerator = "CommunityModerator";
}

/// <summary>
/// JWT role claim values issued by tsqr-autheo.
/// </summary>
public static class AuthorizationRoles
{
    public const string Admin = "Admin";
    public const string LocationCoordinator = "LocationCoordinator";
}
