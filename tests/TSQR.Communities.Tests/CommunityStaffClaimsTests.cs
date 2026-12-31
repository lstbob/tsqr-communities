using System.Security.Claims;
using TSQR.Communities.WebApi.Authorization;

namespace TSQR.Communities.Tests;

public class CommunityStaffClaimsTests
{
    private static ClaimsPrincipal Principal(params string[] permissions) =>
        new(new ClaimsIdentity(permissions.Select(p => new Claim("permission", p)), "test"));

    [Theory]
    [InlineData("communities.manage")]
    [InlineData("tools.operate")]
    [InlineData("members.register")]
    public void StaffPermission_IsStaff(string permission) =>
        Assert.True(CommunityStaffGuard.IsCommunityStaffWithoutPlatformRole(Principal(permission, "tools.borrow")));

    [Fact]
    public void PlainMember_IsNotStaff() =>
        Assert.False(CommunityStaffGuard.IsCommunityStaffWithoutPlatformRole(Principal("tools.borrow", "reservations.self-service")));

    [Fact]
    public void PlatformAdmin_IsNotRefused() =>
        Assert.False(CommunityStaffGuard.IsCommunityStaffWithoutPlatformRole(Principal("communities.manage", "geography.manage")));

    [Fact]
    public void EveryCataloguePermissionIsStaffOrExplicitlyNonStaff()
    {
        var nonStaff = new[]
        {
            TSQR.Common.Authorization.Permissions.GeographyManage,
            TSQR.Common.Authorization.Permissions.UsersManage,
            TSQR.Common.Authorization.Permissions.RolesManage,
            TSQR.Common.Authorization.Permissions.ToolsBorrow,
            TSQR.Common.Authorization.Permissions.ReservationsSelfService,
        };
        var catalogue = typeof(TSQR.Common.Authorization.Permissions)
            .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!);

        var unclassified = catalogue.Except(CommunityStaffGuard.CommunityStaffPermissions).Except(nonStaff).ToList();

        Assert.Empty(unclassified);
    }
}
