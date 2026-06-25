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
    public string UserResult { get; set; } = string.Empty;
    public string UserMemo { get; set; } = string.Empty;
    public DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset FinishedAt { get; set; }
    public double ElapsedSeconds { get; set; }
    public string ExecutionResult { get; set; } = string.Empty;
    public string ExecutionStatus { get; set; } = string.Empty;
    public string ExecutionMessage { get; set; } = string.Empty;
    public string ExecutorName { get; set; } = string.Empty;
    public string RequestedCommandName { get; set; } = string.Empty;
    public string ResolvedCommandName { get; set; } = string.Empty;
    public string ResolvedDisplayName { get; set; } = string.Empty;
    public string ResolvedTextWithShortcut { get; set; } = string.Empty;
    public string CommandCandidates { get; set; } = string.Empty;
    public string NearCandidates { get; set; } = string.Empty;
    public bool? CanExecute { get; set; }
    public string ExecuteResult { get; set; } = string.Empty;
    public string TargetWindowTitle { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public string ResolvedPropertyName { get; set; } = string.Empty;
    public string BeforeValue { get; set; } = string.Empty;
    public string AfterValue { get; set; } = string.Empty;
    public string ExceptionType { get; set; } = string.Empty;
    public string ExceptionMessage { get; set; } = string.Empty;
    public string StackTrace { get; set; } = string.Empty;
    public string LogFilePath { get; set; } = string.Empty;
    public string ParametersJson { get; init; } = string.Empty;
}
