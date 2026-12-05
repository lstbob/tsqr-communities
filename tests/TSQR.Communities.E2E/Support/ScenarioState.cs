using System.Text.Json;

namespace TSQR.Communities.E2E.Support;

public sealed class ScenarioState
{
    public HttpClient Api { get; set; } = null!;

    public HttpResponseMessage? Response { get; set; }

    public string? Body { get; set; }

    public JsonDocument? Json { get; set; }

    public string? AccessToken { get; set; }

    public string? AdminToken { get; set; }

    public string? ContainerId { get; set; }
}
