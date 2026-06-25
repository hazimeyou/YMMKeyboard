using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public sealed class YmmCommandExecutionResult
{
    public ActionExecutionStatus Status { get; init; } = ActionExecutionStatus.Failed;
    public string RequestedCommandName { get; init; } = string.Empty;
    public string ResolvedCommandTypeName { get; init; } = string.Empty;
    public string ResolvedDisplayName { get; init; } = string.Empty;
    public string ResolvedTextWithShortcut { get; init; } = string.Empty;
    public string CommandCandidates { get; init; } = string.Empty;
    public string NearCandidates { get; init; } = string.Empty;
    public bool? CanExecute { get; init; }
    public string ExecuteResult { get; init; } = string.Empty;
    public string ExecutionMessage { get; init; } = string.Empty;
    public string ErrorMessage { get; init; } = string.Empty;
    public string ExceptionType { get; init; } = string.Empty;
    public string ExceptionMessage { get; init; } = string.Empty;
    public string StackTrace { get; init; } = string.Empty;
}
