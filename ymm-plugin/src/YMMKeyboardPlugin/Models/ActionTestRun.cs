namespace YMMKeyboardPlugin.Models;

public sealed class ActionTestRun
{
    public string PluginVersion { get; init; } = string.Empty;
    public string YmmVersion { get; init; } = string.Empty;
    public DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset FinishedAt { get; set; }
    public List<ActionTestResultEntry> Results { get; init; } = new();
    public List<string> ExcludedSucceededScenarioIds { get; init; } = new();
}
