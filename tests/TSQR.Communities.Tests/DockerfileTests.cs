namespace TSQR.Communities.Tests;

public class DockerfileTests
{
    [Fact]
    public void The_runtime_stage_sets_a_non_root_user_before_the_entrypoint()
    {
        var stage = RuntimeStage();
        var users = UserLines(stage);
        var entrypoint = EntrypointIndex(stage);

        Assert.NotEmpty(users);
        Assert.True(IsNonRoot(users[^1].Value), $"The last USER in the runtime stage is \"{users[^1].Value}\".");
        Assert.True(users[^1].Index < entrypoint, "The last USER in the runtime stage comes after ENTRYPOINT.");
    }

    [Fact]
    public void Runtime_stage_sets_non_root_user()
    {
        var users = UserLines(RuntimeStage());

        Assert.NotEmpty(users);
        Assert.True(IsNonRoot(users[^1].Value), $"The last USER in the runtime stage is \"{users[^1].Value}\".");
    }

    [Fact]
    public void User_line_comes_before_entrypoint()
    {
        var stage = RuntimeStage();
        var users = UserLines(stage);
        var entrypoint = EntrypointIndex(stage);

        Assert.NotEmpty(users);
        Assert.True(users[^1].Index < entrypoint, "The last USER line is not before the ENTRYPOINT line.");
    }

    [Fact]
    public void Runtime_stage_does_not_switch_back_to_root()
    {
        var users = UserLines(RuntimeStage());
        var effectiveUser = users.Count == 0 ? "root" : users[^1].Value;

        Assert.False(IsRoot(effectiveUser), $"The runtime stage runs as \"{effectiveUser}\".");
        Assert.DoesNotContain(users, user => IsRoot(user.Value));
    }

    private static bool IsNonRoot(string value)
    {
        var uid = value.Split(':')[0];
        return uid == "$APP_UID" || (int.TryParse(uid, out var number) && number != 0);
    }

    private static bool IsRoot(string value)
    {
        var uid = value.Split(':')[0];
        return uid is "root" or "0";
    }

    private static IReadOnlyList<string> RuntimeStage()
    {
        var lines = File.ReadAllLines(DockerfilePath())
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#'))
            .ToList();

        var start = lines.FindLastIndex(line => line.StartsWith("FROM ", StringComparison.OrdinalIgnoreCase));
        Assert.True(start >= 0, "The Dockerfile has no FROM line.");

        return lines.Skip(start).ToList();
    }

    private static List<(int Index, string Value)> UserLines(IReadOnlyList<string> stage)
    {
        var users = new List<(int Index, string Value)>();
        for (var index = 0; index < stage.Count; index++)
        {
            if (stage[index].StartsWith("USER ", StringComparison.OrdinalIgnoreCase))
            {
                users.Add((index, stage[index][5..].Trim()));
            }
        }

        return users;
    }

    private static int EntrypointIndex(IReadOnlyList<string> stage)
    {
        var index = stage.ToList().FindIndex(line => line.StartsWith("ENTRYPOINT", StringComparison.OrdinalIgnoreCase));
        Assert.True(index >= 0, "The runtime stage has no ENTRYPOINT line.");
        return index;
    }

    private static string DockerfilePath()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "Dockerfile");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException("No Dockerfile was found above the test output folder.");
    }
}
