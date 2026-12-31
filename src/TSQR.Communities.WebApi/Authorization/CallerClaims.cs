using System.Globalization;
using System.Security.Claims;

namespace TSQR.Communities.WebApi.Authorization;

public static class CallerClaims
{
    public static int? CommunityId(ClaimsPrincipal user) =>
        int.TryParse(user.FindFirst("community_id")?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
            ? id
            : null;

    public static Guid? UserId(ClaimsPrincipal user)
    {
        var value = user.FindFirst("sub")?.Value ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(value, out var id) && id != Guid.Empty ? id : null;
    }
}
