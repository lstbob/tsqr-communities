using Reqnroll;
using TSQR.Communities.E2E.Support;

namespace TSQR.Communities.E2E.Steps;

[Binding]
public sealed class ImageSteps(ScenarioState state)
{
    private const string ConnectionStringSetting = "ConnectionStrings__DefaultConnection";
    private const string PlaceholderConnectionString = "Host=127.0.0.1;Port=1;Database=communities;Username=none;Password=none";

    [Given("the Communities image started with plain docker run and no user option")]
    public async Task GivenTheCommunitiesImageStartedWithPlainDockerRun()
    {
        var id = Docker.Run(
            "run", "-d", "-p", "127.0.0.1::8080",
            "-e", $"{ConnectionStringSetting}={PlaceholderConnectionString}",
            E2EConfig.CommunitiesImage);
        state.ContainerId = id;

        var mapping = Docker.Run("port", id, "8080/tcp").Split('\n')[0].Trim();
        var port = mapping[(mapping.LastIndexOf(':') + 1)..];

        state.Api.Dispose();
        state.Api = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}/") };
        await WaitForAnswerAsync();
    }

    [Given("the stack runs the Communities image")]
    public void GivenTheStackRunsTheCommunitiesImage() => _ = E2EConfig.BaseUrl;

    private async Task WaitForAnswerAsync()
    {
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (true)
        {
            try
            {
                using var response = await state.Api.GetAsync("api/health");
                return;
            }
            catch (HttpRequestException) when (DateTime.UtcNow < deadline)
            {
                await Task.Delay(TimeSpan.FromSeconds(1));
            }
        }
    }
}
