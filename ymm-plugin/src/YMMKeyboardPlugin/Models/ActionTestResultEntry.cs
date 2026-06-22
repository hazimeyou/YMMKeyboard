namespace YMMKeyboardPlugin.Models;

public sealed class ActionTestResultEntry
{
    public string ScenarioId { get; init; } = string.Empty;
    public string ActionId { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string ImplementationKind { get; init; } = string.Empty;
    public string CommandStatus { get; init; } = string.Empty;
    public string Result { get; set; } = string.Empty;
    public string UserMemo { get; set; } = string.Empty;
    public DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset FinishedAt { get; set; }
    public double ElapsedSeconds { get; set; }
    public string ExecutionStatus { get; set; } = string.Empty;
    public string ExecutionMessage { get; set; } = string.Empty;
    public string ParametersJson { get; init; } = string.Empty;
}
