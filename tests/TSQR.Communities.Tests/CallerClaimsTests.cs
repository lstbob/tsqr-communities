using System.Security.Claims;
using TSQR.Communities.WebApi.Authorization;

namespace TSQR.Communities.Tests;

public class CallerClaimsTests
{
    private static readonly Guid Sub = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static ClaimsPrincipal Principal(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, "test"));

    [Fact]
    public void UserId_ReadsSubClaim()
    {
        var user = Principal(new Claim("sub", Sub.ToString()));

        Assert.Equal(Sub, CallerClaims.UserId(user));
    }

    [Fact]
    public void UserId_FallsBackToNameIdentifier()
    {
        var user = Principal(new Claim(ClaimTypes.NameIdentifier, Sub.ToString()));

        Assert.Equal(Sub, CallerClaims.UserId(user));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void UserId_MissingOrInvalidOrEmptyGuid_ReturnsNull(string? value)
    {
        var user = value is null ? Principal() : Principal(new Claim("sub", value));

        Assert.Null(CallerClaims.UserId(user));
    }
}
