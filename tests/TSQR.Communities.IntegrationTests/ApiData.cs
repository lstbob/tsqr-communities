using System.Net.Http.Json;
using System.Text.Json;

namespace TSQR.Communities.IntegrationTests;

public sealed record IdResponse(int Id);

public sealed record PageDto<T>(List<T> Items, int TotalCount, int Page, int PageSize);

public sealed record CountryDto(int Id, string Name, string Code);

public sealed record CityDto(int Id, string Name, int CountryId);

public sealed record NeighbourhoodDto(int Id, string Name, int CityId);

public sealed record CommunityListDto(
    int Id,
    string Name,
    string Slug,
    string? ContactEmail,
    string? ContactPhone,
    int Status,
    string StatusName,
    string Neighbourhood,
    string City,
    string Country);

public sealed record CommunityDetailDto(
    int Id,
    int NeighbourhoodId,
    string Name,
    string Slug,
    string Description,
    string? ContactEmail,
    string? ContactPhone,
    int Status,
    string StatusName,
    DateTime CreatedAt,
    string Neighbourhood,
    string City,
    string Country);

public sealed record ErrorDto(string Code, string Message);

public static class ApiData
{
    private static readonly string[] CodeLetters = Enumerable.Range('A', 26).Select(c => ((char)c).ToString()).ToArray();
    private static readonly HashSet<string> ReservedCodes = new(StringComparer.Ordinal) { "BG", "QZ" };
    private static int _codeCounter = Random.Shared.Next(0, 676);

    public static string UniqueName(string prefix) => $"{prefix} {Guid.NewGuid():N}";

    public static string UniqueCode()
    {
        while (true)
        {
            var n = (uint)Interlocked.Increment(ref _codeCounter) % 676;
            var code = CodeLetters[n / 26] + CodeLetters[n % 26];
            if (!ReservedCodes.Contains(code))
                return code;
        }
    }

    public static async Task<int> CreateCountryAsync(HttpClient client, string? name = null)
    {
        var response = await client.PostAsJsonAsync(
            "/api/communities/countries",
            new { Name = name ?? UniqueName("Country"), Code = UniqueCode() });
        return await ReadIdAsync(response);
    }

    public static async Task<int> CreateCityAsync(HttpClient client, int countryId, string? name = null)
    {
        var response = await client.PostAsJsonAsync(
            "/api/communities/cities",
            new { Name = name ?? UniqueName("City"), CountryId = countryId });
        return await ReadIdAsync(response);
    }

    public static async Task<int> CreateNeighbourhoodAsync(HttpClient client, int cityId, string? name = null)
    {
        var response = await client.PostAsJsonAsync(
            "/api/communities/neighbourhoods",
            new { Name = name ?? UniqueName("Neighbourhood"), CityId = cityId });
        return await ReadIdAsync(response);
    }

    public const string QuickRegisterCountry = "Qz Integration Land";

    public static async Task<int> QuickRegisterAsync(HttpClient client, string? name = null)
    {
        var response = await client.PostAsJsonAsync(
            "/api/communities/quick-register",
            new
            {
                Country = QuickRegisterCountry,
                City = UniqueName("City"),
                Neighbourhood = UniqueName("Neighbourhood"),
                Name = name ?? UniqueName("Community"),
                Description = "Quick.",
                ContactEmail = (string?)null,
                ContactPhone = (string?)null,
            });
        return await ReadIdAsync(response);
    }

    public static async Task<int> CreateNeighbourhoodChainAsync(HttpClient client)
    {
        var countryId = await CreateCountryAsync(client);
        var cityId = await CreateCityAsync(client, countryId);
        return await CreateNeighbourhoodAsync(client, cityId);
    }

    public static async Task<int> CreateCommunityAsync(
        HttpClient client,
        int neighbourhoodId,
        string? name = null,
        string description = "A test community.")
    {
        var response = await client.PostAsJsonAsync(
            "/api/communities",
            new
            {
                NeighbourhoodId = neighbourhoodId,
                Name = name ?? UniqueName("Community"),
                Description = description,
                ContactEmail = "contact@example.org",
                ContactPhone = "+359 2 000 0000",
            });
        return await ReadIdAsync(response);
    }

    public static async Task<int> ReadIdAsync(HttpResponseMessage response)
    {
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<IdResponse>();
        Assert.NotNull(body);
        Assert.True(body.Id > 0);
        return body.Id;
    }

    public static async Task<T> GetAsync<T>(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<T>(new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(body);
        return body;
    }
}
