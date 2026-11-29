using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TSQR.Communities.WebApi.Controllers;

namespace TSQR.Communities.IntegrationTests;

public sealed class CommunitiesApiFactory(PostgresFixture database) : WebApplicationFactory<CountriesController>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("ConnectionStrings:DefaultConnection", database.ConnectionString);
        builder.UseSetting("Jwt:PublicKeyBase64", database.PublicKeyBase64);
        builder.UseSetting("Jwt:KeyId", PostgresFixture.KeyId);
        builder.UseSetting("Jwt:Issuer", PostgresFixture.Issuer);
        builder.UseSetting("Jwt:Audience", PostgresFixture.Audience);
    }
}
