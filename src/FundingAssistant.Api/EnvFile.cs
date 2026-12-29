namespace FundingAssistant.Api;

/// <summary>
/// Loads a repo-root <c>.env</c> file into configuration. The file is gitignored;
/// <c>.env.example</c> documents the variables. Values already present in the
/// environment win, so Docker/CI injection still works.
/// </summary>
public static class EnvFile
{
    public static void Load(IConfigurationBuilder? _ = null)
    {
        var path = FindEnvFile();
        if (path is null) return;

        foreach (var raw in File.ReadAllLines(path))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;

            var eq = line.IndexOf('=');
            if (eq <= 0) continue;

            var key = line[..eq].Trim();
            var value = line[(eq + 1)..].Trim().Trim('"');

            if (value.Length == 0) continue;          // nothing to set (e.g. empty key)
            if (Environment.GetEnvironmentVariable(key) is not null) continue;

            Environment.SetEnvironmentVariable(key, value);
        }
    }

    private static string? FindEnvFile()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, ".env");
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }

        return null;
    }
}
