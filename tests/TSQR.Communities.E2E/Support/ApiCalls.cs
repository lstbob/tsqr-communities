using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace TSQR.Communities.E2E.Support;

public static class ApiCalls
{
    public static async Task SendAsync(this ScenarioState state, HttpMethod method, string path, string? body, string? token)
    {
        using var request = new HttpRequestMessage(method, path.TrimStart('/'));
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

        state.Response?.Dispose();
        state.Response = await state.Api.SendAsync(request);
        state.Body = await state.Response.Content.ReadAsStringAsync();
        state.Json?.Dispose();
        state.Json = null;
    }

    private static readonly SemaphoreSlim AdminSignIn = new(1, 1);
    private static string? adminToken;

    public static async Task<string> SignInAsAdminAsync(this ScenarioState state)
    {
        if (state.AdminToken is not null)
        {
            return state.AdminToken;
        }

        await AdminSignIn.WaitAsync();
        try
        {
            if (adminToken is null)
            {
                var body = JsonSerializer.Serialize(new { email = E2EConfig.AdminEmail, password = E2EConfig.AdminPassword });
                await state.SendAsync(HttpMethod.Post, "/api/auth/login", body, token: null);
                Assert.True(state.Response!.IsSuccessStatusCode, $"Admin sign-in failed with status {(int)state.Response.StatusCode}.");

                using var json = JsonDocument.Parse(state.Body!);
                adminToken = json.RootElement.GetProperty("accessToken").GetString();
            }
        }
        finally
        {
            AdminSignIn.Release();
        }

        state.AdminToken = adminToken;
        return state.AdminToken!;
    }

    public static async Task SendAsAdminAsync(this ScenarioState state, HttpMethod method, string path, string? body)
    {
        var token = await state.SignInAsAdminAsync();
        await state.SendAsync(method, path, body, token);
    }

    public static async Task<string> SignInAsync(this ScenarioState state, string email, string password)
    {
        var body = JsonSerializer.Serialize(new { email, password });
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/login")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        using var response = await state.Api.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"Sign-in of {email} failed with status {(int)response.StatusCode}: {text}");

        using var json = JsonDocument.Parse(text);
        return json.RootElement.GetProperty("accessToken").GetString()!;
    }
}
