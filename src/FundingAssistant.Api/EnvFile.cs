using Microsoft.Extensions.Configuration;

namespace FundingAssistant.Api;

/// <summary>
/// Loads a repo-root <c>.env</c> file into configuration. The file is gitignored;
/// <c>.env.example</c> documents the variables. Real environment variables win, so
/// Docker/CI injection still works.
///
/// Values are added as an in-memory configuration source AND exported to the process
/// environment. Exporting alone is not enough: <c>WebApplication.CreateBuilder</c> has
/// already built the environment-variable provider by the time this runs, so a value
/// set afterwards would never reach <see cref="IConfiguration"/>.
/// </summary>
public static class EnvFile
{
    /// <summary>Reads the .env file into a dictionary of key/value pairs.</summary>
    public static Dictionary<string, string> Read()
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        var path = FindEnvFile();
        if (path is null) return values;

        foreach (var raw in File.ReadAllLines(path))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;

            var eq = line.IndexOf('=');
            if (eq <= 0) continue;

            var key = line[..eq].Trim();
            var value = line[(eq + 1)..].Trim().Trim('"');

            if (value.Length == 0) continue;   // empty value = leave unset

            values[key] = value;
        }

        return values;
    }

    /// <summary>
    /// Adds the .env values to a configuration builder. Call this <b>before</b>
    /// <c>WebApplication.CreateBuilder</c> returns, or use <see cref="ApplyTo"/>.
    /// </summary>
    public static IConfigurationBuilder AddEnvFile(this IConfigurationBuilder builder)
    {
        var pairs = Read().ToDictionary(kv => kv.Key, kv => (string?)kv.Value);
        return builder.AddInMemoryCollection(pairs);
    }

    /// <summary>
    /// Applies the .env values to an already-built <see cref="IConfiguration"/> and the
    /// process environment. Existing environment variables are not overridden.
    /// </summary>
    public static void ApplyTo(IConfiguration config)
    {
        foreach (var (key, value) in Read())
        {
            if (Environment.GetEnvironmentVariable(key) is not null) continue;

            Environment.SetEnvironmentVariable(key, value);
            config[key] = value;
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
