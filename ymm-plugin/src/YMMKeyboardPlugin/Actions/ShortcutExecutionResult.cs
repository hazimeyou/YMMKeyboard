using System.Text;
using System.Windows.Input;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public sealed record ShortcutExecutionResult
{
    public string ScenarioId { get; init; } = string.Empty;
    public string ActionId { get; init; } = string.Empty;
    public ShortcutExecutionMode ShortcutMode { get; init; }
    public string Key { get; init; } = string.Empty;
    public string Modifiers { get; init; } = string.Empty;
    public int SequenceCount { get; init; }
    public string TargetWindowTitle { get; init; } = string.Empty;
    public string TargetProcessName { get; init; } = string.Empty;
    public string BeforeForegroundWindowTitle { get; init; } = string.Empty;
    public string AfterForegroundWindowTitle { get; init; } = string.Empty;
    public string ActivateYmmResult { get; init; } = string.Empty;
    public int SendInputRequestedCount { get; init; }
    public int SendInputActualCount { get; init; }
    public string ExecutionResult { get; init; } = string.Empty;
    public string ExecutionMessage { get; init; } = string.Empty;
    public string ExceptionType { get; init; } = string.Empty;
    public string ExceptionMessage { get; init; } = string.Empty;
    public string StackTrace { get; init; } = string.Empty;
    public string ResolvedCommandName { get; init; } = string.Empty;
    public string Route { get; init; } = string.Empty;
    public IReadOnlyList<ShortcutInputStep> Steps { get; init; } = Array.Empty<ShortcutInputStep>();

    public ActionExecutionResult ToActionExecutionResult()
    {
        var status = ExecutionResult switch
        {
            nameof(ActionExecutionStatus.Succeeded) => ActionExecutionStatus.Succeeded,
            nameof(ActionExecutionStatus.Partial) => ActionExecutionStatus.Partial,
            nameof(ActionExecutionStatus.Skipped) => ActionExecutionStatus.Skipped,
            nameof(ActionExecutionStatus.Unsupported) => ActionExecutionStatus.Unsupported,
            nameof(ActionExecutionStatus.Failed) => ActionExecutionStatus.Failed,
            _ => ActionExecutionStatus.Failed,
        };

        var result = status switch
        {
            ActionExecutionStatus.Succeeded => ActionExecutionResult.Success(ExecutionMessage, ActionImplementationKind.Shortcut),
            ActionExecutionStatus.Partial => ActionExecutionResult.Partial(ExecutionMessage, ActionImplementationKind.Shortcut),
            ActionExecutionStatus.Skipped => ActionExecutionResult.Skipped(ExecutionMessage),
            ActionExecutionStatus.Unsupported => ActionExecutionResult.Unsupported(ExecutionMessage, ActionImplementationKind.Shortcut),
            _ => ActionExecutionResult.Failed(ExecutionMessage, null, ActionImplementationKind.Shortcut),
        };

        result.ExecutorName = Route;
        result.ExecutionResult = ExecutionResult;
        result.ExecutionMessage = ExecutionMessage;
        result.ResolvedCommandName = ResolvedCommandName;
        result.ExceptionType = ExceptionType;
        result.ExceptionMessage = ExceptionMessage;
        result.StackTrace = StackTrace;
        return result;
    }

    public string BuildLogMessage()
    {
        var sb = new StringBuilder();
        sb.Append($"ScenarioId={ScenarioId}; ActionId={ActionId}; Mode={ShortcutMode}; Key={Key}; Modifiers={Modifiers}; SequenceCount={SequenceCount}; ");
        sb.Append($"TargetWindowTitle={TargetWindowTitle}; TargetProcessName={TargetProcessName}; BeforeForegroundWindowTitle={BeforeForegroundWindowTitle}; AfterForegroundWindowTitle={AfterForegroundWindowTitle}; ");
        sb.Append($"ActivateYmmResult={ActivateYmmResult}; SendInputRequestedCount={SendInputRequestedCount}; SendInputActualCount={SendInputActualCount}; ");
        sb.Append($"ExecutionResult={ExecutionResult}; ExecutionMessage={ExecutionMessage}");
        if (!string.IsNullOrWhiteSpace(ExceptionType))
            sb.Append($"; Exception={ExceptionType}: {ExceptionMessage}");
        return sb.ToString();
    }
}
