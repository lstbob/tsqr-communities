namespace TSQR.Communities.IntegrationTests;

public static class MigrationScripts
{
    public const string EnvironmentVariable = "TSQR_DEPLOY_INFRA_DIR";

    public static IReadOnlyList<string> Find()
    {
        var configured = Environment.GetEnvironmentVariable(EnvironmentVariable);
        var infraDirectory = string.IsNullOrWhiteSpace(configured) ? SiblingInfraDirectory() : configured;
        var directory = Path.GetFullPath(Path.Combine(infraDirectory, "..", "migrations", "tsqr_communities"));
        var scripts = Directory.Exists(directory)
            ? Directory.GetFiles(directory, "*.sql").OrderBy(Path.GetFileName, StringComparer.Ordinal).ToList()
            : [];
        return scripts.Count > 0
            ? scripts
            : throw new InvalidOperationException(
                $"The communities migrations were not found in {directory}. " +
                $"Set {EnvironmentVariable} to the infra folder of a tsqr-deploy checkout.");
    }

    private static string SiblingInfraDirectory()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "tests")))
            root = root.Parent;
        return Path.Combine(root?.Parent?.FullName ?? AppContext.BaseDirectory, "tsqr-deploy", "infra");
    }
}
