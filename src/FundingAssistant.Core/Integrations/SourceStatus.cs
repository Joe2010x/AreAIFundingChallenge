namespace FundingAssistant.Core.Integrations;

/// <summary>How a data source is currently answering.</summary>
public enum SourceState
{
    /// <summary>Configured and answering with live data.</summary>
    Live,
    /// <summary>Not configured — a local fallback or seed data is being used instead.</summary>
    Fallback,
    /// <summary>Configured but failing — a local fallback is being used instead.</summary>
    Degraded,
    /// <summary>Not available at all (e.g. requires authorised access or payment).</summary>
    Unavailable
}

/// <summary>
/// One row of the "what is missing / what are we substituting" report.
/// This is what the UI and the API show so nobody mistakes fallback data for live data.
/// </summary>
public class SourceStatus
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public SourceState State { get; set; }
    /// <summary>Name of the environment variable that would switch this to live, if any.</summary>
    public string? RequiredEnvVar { get; set; }
    /// <summary>Human sentence the UI can show verbatim.</summary>
    public string Message { get; set; } = "";
    /// <summary>Where to obtain the credential, when there is one.</summary>
    public string? CredentialUrl { get; set; }
    /// <summary>What the system uses instead while this source is not live.</summary>
    public string? Fallback { get; set; }
    public bool IsLive => State == SourceState.Live;
}
