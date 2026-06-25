using System.Text;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public sealed record ShortcutExecutionResult
{
    public string ScenarioId { get; init; } = string.Empty;
    public string ActionId { get; init; } = string.Empty;
    public ShortcutExecutionMode ShortcutMode { get; init; } = ShortcutExecutionMode.Command;
    public string RequestedCommandName { get; init; } = string.Empty;
    public string TargetWindowTitle { get; init; } = string.Empty;
    public string TargetProcessName { get; init; } = string.Empty;
    public string BeforeForegroundWindowTitle { get; init; } = string.Empty;
    public string AfterForegroundWindowTitle { get; init; } = string.Empty;
    public string ActivateYmmResult { get; init; } = string.Empty;
    public string ExecutionResult { get; init; } = string.Empty;
    public string ExecutionMessage { get; init; } = string.Empty;
    public string CommandCandidates { get; init; } = string.Empty;
    public string NearCandidates { get; init; } = string.Empty;
    public bool? CanExecute { get; init; }
    public string ExecuteResult { get; init; } = string.Empty;
    public string ErrorMessage { get; init; } = string.Empty;
    public string ExceptionType { get; init; } = string.Empty;
    public string ExceptionMessage { get; init; } = string.Empty;
    public string StackTrace { get; init; } = string.Empty;
    public string ResolvedCommandName { get; init; } = string.Empty;
    public string ResolvedDisplayName { get; init; } = string.Empty;
    public string ResolvedTextWithShortcut { get; init; } = string.Empty;
    public string Route { get; init; } = string.Empty;

    public ActionExecutionResult ToActionExecutionResult()
    {
        var status = ExecutionResult switch
        {
            nameof(ActionExecutionStatus.Succeeded) => ActionExecutionStatus.Succeeded,
            nameof(ActionExecutionStatus.Partial) => ActionExecutionStatus.Partial,
            nameof(ActionExecutionStatus.Skipped) => ActionExecutionStatus.Skipped,
            nameof(ActionExecutionStatus.Unsupported) => ActionExecutionStatus.Unsupported,
            _ => ActionExecutionStatus.Failed,
        };

        var result = status switch
        {
            ActionExecutionStatus.Succeeded => ActionExecutionResult.Success(ExecutionMessage, ActionImplementationKind.Command),
            ActionExecutionStatus.Partial => ActionExecutionResult.Partial(ExecutionMessage, ActionImplementationKind.Command),
            ActionExecutionStatus.Skipped => ActionExecutionResult.Skipped(ExecutionMessage),
            ActionExecutionStatus.Unsupported => ActionExecutionResult.Unsupported(ExecutionMessage, ActionImplementationKind.Command),
            _ => ActionExecutionResult.Failed(ExecutionMessage, null, ActionImplementationKind.Command),
        };

        result.ExecutorName = Route;
        result.ExecutionResult = ExecutionResult;
        result.ExecutionMessage = ExecutionMessage;
        result.RequestedCommandName = RequestedCommandName;
        result.ResolvedCommandName = ResolvedCommandName;
        result.ResolvedDisplayName = ResolvedDisplayName;
        result.ResolvedTextWithShortcut = ResolvedTextWithShortcut;
        result.CommandCandidates = CommandCandidates;
        result.NearCandidates = NearCandidates;
        result.CanExecute = CanExecute;
        result.ExecuteResult = ExecuteResult;
        result.TargetWindowTitle = TargetWindowTitle;
        result.TargetProcessName = TargetProcessName;
        result.ErrorMessage = ErrorMessage;
        result.ExceptionType = ExceptionType;
        result.ExceptionMessage = ExceptionMessage;
        result.StackTrace = StackTrace;
        return result;
    }

    public string BuildLogMessage()
    {
        var sb = new StringBuilder();
        sb.Append($"ScenarioId={ScenarioId}; ActionId={ActionId}; Mode={ShortcutMode}; ");
        sb.Append($"RequestedCommandName={RequestedCommandName}; ResolvedCommandName={ResolvedCommandName}; ");
        sb.Append($"ResolvedDisplayName={ResolvedDisplayName}; ResolvedTextWithShortcut={ResolvedTextWithShortcut}; ");
        sb.Append($"TargetWindowTitle={TargetWindowTitle}; TargetProcessName={TargetProcessName}; ");
        sb.Append($"BeforeForegroundWindowTitle={BeforeForegroundWindowTitle}; AfterForegroundWindowTitle={AfterForegroundWindowTitle}; ");
        sb.Append($"ActivateYmmResult={ActivateYmmResult}; CommandCandidates={CommandCandidates}; NearCandidates={NearCandidates}; ");
        sb.Append($"CanExecute={CanExecute}; ExecuteResult={ExecuteResult}; ErrorMessage={ErrorMessage}; ");
        sb.Append($"ExecutionResult={ExecutionResult}; ExecutionMessage={ExecutionMessage}");
        if (!string.IsNullOrWhiteSpace(ExceptionType))
            sb.Append($"; Exception={ExceptionType}: {ExceptionMessage}");
        return sb.ToString();
    }
}
