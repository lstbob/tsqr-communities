using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace TSQR.Communities.IntegrationTests;

public sealed class TestTokenFactory(RSA signingKey, string keyId, string issuer, string audience)
{
    public string Create(params string[] permissions) =>
        Create(signingKey, keyId, permissions);

    public string CreateWithKey(RSA otherKey, params string[] permissions) =>
        Create(otherKey, keyId, permissions);

    private string Create(RSA key, string kid, string[] permissions)
    {
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Expires = DateTime.UtcNow.AddHours(1),
            SigningCredentials = new SigningCredentials(
                new RsaSecurityKey(key) { KeyId = kid },
                SecurityAlgorithms.RsaSha256),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = Guid.NewGuid().ToString(),
                ["permission"] = permissions,
            },
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
