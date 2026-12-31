using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace TSQR.Communities.IntegrationTests;

public sealed class TestTokenFactory(RSA signingKey, string keyId, string issuer, string audience)
{
    public string Create(params string[] permissions) =>
        Create(signingKey, keyId, permissions);

    public string CreateForCommunity(int communityId, params string[] permissions) =>
        Create(signingKey, keyId, permissions, communityId.ToString(System.Globalization.CultureInfo.InvariantCulture));

    public string CreateWithCommunityClaim(string communityClaim, params string[] permissions) =>
        Create(signingKey, keyId, permissions, communityClaim);

    public string CreateForUser(Guid sub, params string[] permissions) =>
        Create(signingKey, keyId, permissions, sub: sub.ToString());

    public string CreateWithoutSub(params string[] permissions) =>
        Create(signingKey, keyId, permissions, includeSub: false);

    public string CreateWithKey(RSA otherKey, params string[] permissions) =>
        Create(otherKey, keyId, permissions);

    private string Create(RSA key, string kid, string[] permissions, string? communityClaim = null, string? sub = null, bool includeSub = true)
    {
        var claims = new Dictionary<string, object>
        {
            ["permission"] = permissions,
        };
        if (includeSub)
            claims["sub"] = sub ?? Guid.NewGuid().ToString();
        if (communityClaim is not null)
            claims["community_id"] = communityClaim;

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Expires = DateTime.UtcNow.AddHours(1),
            SigningCredentials = new SigningCredentials(
                new RsaSecurityKey(key) { KeyId = kid },
                SecurityAlgorithms.RsaSha256),
            Claims = claims,
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
