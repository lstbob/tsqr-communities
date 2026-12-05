using Reqnroll;

namespace TSQR.Communities.E2E.Support;

[Binding]
public sealed class Hooks(ScenarioState state)
{
    [BeforeScenario]
    public void StartScenario() =>
        state.Api = new HttpClient { BaseAddress = new Uri(E2EConfig.BaseUrl + "/") };

    [AfterScenario]
    public void EndScenario()
    {
        state.Json?.Dispose();
        state.Response?.Dispose();
        state.Api?.Dispose();

        if (state.ContainerId is not null)
        {
            Docker.Run("rm", "-f", state.ContainerId);
        }
    }
}
