using System.Security.Claims;
using TSQR.Common.Authorization;

namespace TSQR.Communities.WebApi.Authorization;

public static class CommunityStaffGuard
{
    public static readonly IReadOnlyCollection<string> CommunityStaffPermissions =
    [
        Permissions.CommunitiesManage, Permissions.MembersRegister, Permissions.MembersManage,
        Permissions.ToolsManage, Permissions.ToolsOperate, Permissions.LoansManage,
        Permissions.ReservationsConfirmPickup, Permissions.ReservationsComplete,
        Permissions.SupportManage, Permissions.SoupKitchenManage,
    ];

    public static bool IsCommunityStaffWithoutPlatformRole(ClaimsPrincipal user)
    {
        var permissions = user.FindAll("permission").Select(c => c.Value).ToHashSet(StringComparer.Ordinal);
        return !permissions.Contains(Permissions.GeographyManage) && permissions.Overlaps(CommunityStaffPermissions);
    }
}
