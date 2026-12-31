using System.Security.Cryptography;
using System.Text;
using System.Net.Http.Headers;
using Testcontainers.PostgreSql;

namespace TSQR.Communities.IntegrationTests;

public sealed class PostgresFixture : IAsyncLifetime
{
    public const string KeyId = "tsqr-test-v1";
    public const string Issuer = "tsqr-autheo";
    public const string Audience = "tsqr-communities";
    public const string Database = "tsqr_communities";

    private static readonly string[] InitScripts =
    [
        "07-communities.sql",
        "14-communities-hardening.sql",
        "24-communities-slug-unique.sql",
        "28-communities-natural-key-unique.sql",
    ];

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase(Database)
        .Build();

    private readonly RSA _signingKey = RSA.Create(2048);

    public string ConnectionString => _container.GetConnectionString();

    public string PublicKeyBase64 =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(_signingKey.ExportSubjectPublicKeyInfoPem()));

    public CommunitiesApiFactory Factory { get; private set; } = null!;

    public TestTokenFactory Tokens { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var sqlDirectory = Path.Combine(AppContext.BaseDirectory, "Sql");
        foreach (var script in InitScripts.Order(StringComparer.Ordinal))
        {
            var result = await _container.ExecScriptAsync(
                await File.ReadAllTextAsync(Path.Combine(sqlDirectory, script)));
            if (result.ExitCode != 0)
                throw new InvalidOperationException(
                    $"Init script {script} failed: {result.Stderr}");
        }

        foreach (var migration in MigrationScripts.Find())
        {
            var result = await _container.ExecScriptAsync(await File.ReadAllTextAsync(migration));
            if (result.ExitCode != 0)
                throw new InvalidOperationException(
                    $"Migration {Path.GetFileName(migration)} failed: {result.Stderr}");
        }

        Tokens = new TestTokenFactory(_signingKey, KeyId, Issuer, Audience);
        Factory = new CommunitiesApiFactory(this);
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null)
            await Factory.DisposeAsync();
        await _container.DisposeAsync();
        _signingKey.Dispose();
    }

    public HttpClient AdminClient() =>
        ClientWith(Factory, Tokens.Create("geography.manage", "communities.manage"));

    public HttpClient ModeratorClient() =>
        ClientWith(Factory, Tokens.Create("communities.manage"));

    public HttpClient CoordinatorClient(int communityId) =>
        ClientWith(Factory, Tokens.CreateForCommunity(communityId, "communities.manage"));

    public HttpClient GeographyOnlyClient() =>
        ClientWith(Factory, Tokens.Create("geography.manage"));

    public HttpClient UserClient(Guid sub) =>
        ClientWith(Factory, Tokens.CreateForUser(sub));

    public HttpClient NoSubClient() =>
        ClientWith(Factory, Tokens.CreateWithoutSub());

    public HttpClient AnonymousClient() => Factory.CreateClient();

    public static HttpClient ClientWith(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<TSQR.Communities.WebApi.Controllers.CountriesController> factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
