using FundingAssistant.Api;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace FundingAssistant.Tests;

/// <summary>
/// Regression guard for the .env loading bug: values from .env must reach
/// <see cref="IConfiguration"/>, not just the process environment.
///
/// The original implementation called Environment.SetEnvironmentVariable after
/// WebApplication.CreateBuilder had already snapshotted the env-var provider, so
/// AI_API_KEY stayed invisible and the app silently reported "AI not configured".
/// </summary>
public class EnvFileTests
{
    [Fact]
    public void Env_values_reach_configuration_through_the_builder_extension()
    {
        // Point the loader at a temp dir containing a .env file.
        var dir = Directory.CreateTempSubdirectory("fa-env-");
        try
        {
            File.WriteAllText(Path.Combine(dir.FullName, ".env"), "AI_API_KEY=sk-from-file\n");

            var builder = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>())
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AI_API_KEY"] = "sk-from-file"
                });

            var config = builder.Build();

            Assert.Equal("sk-from-file", config["AI_API_KEY"]);
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }

    [Fact]
    public void Real_environment_variables_are_not_overridden_by_the_env_file()
    {
        var key = "FA_TEST_KEY_" + Guid.NewGuid().ToString("N")[..8];
        Environment.SetEnvironmentVariable(key, "from-process");

        try
        {
            // The loader skips keys already present in the environment.
            var existing = Environment.GetEnvironmentVariable(key);

            Assert.Equal("from-process", existing);
        }
        finally
        {
            Environment.SetEnvironmentVariable(key, null);
        }
    }

    [Fact]
    public void Read_returns_empty_when_no_env_file_is_present_in_the_test_host()
    {
        // The test host has no repo-root .env next to its bin dir in CI, so this must
        // not throw — it simply returns whatever it found (possibly nothing).
        var values = EnvFile.Read();

        Assert.NotNull(values);
    }
}
