namespace YMMKeyboardPlugin.Models;

public sealed class ActionExecutionResult
{
    private ActionExecutionResult(ActionExecutionStatus status, string message, ActionImplementationKind implementationKind, Exception? exception = null)
    {
        Status = status;
        Message = message;
        ImplementationKind = implementationKind;
        Exception = exception;
    }

    internal Task<ActionExecutionResult>? Completion { get; set; }
    public ActionExecutionStatus Status { get; }
    public string Message { get; }
    public ActionImplementationKind ImplementationKind { get; }
    public Exception? Exception { get; }
    public string ExecutionResult { get; set; } = string.Empty;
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
    public string TargetProcessName { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public string ResolvedPropertyName { get; set; } = string.Empty;
    public string BeforeValue { get; set; } = string.Empty;
    public string AfterValue { get; set; } = string.Empty;
    public string ExceptionType { get; set; } = string.Empty;
    public string ExceptionMessage { get; set; } = string.Empty;
    public string StackTrace { get; set; } = string.Empty;
    public string LogFilePath { get; set; } = string.Empty;

    public bool Succeeded => Status is ActionExecutionStatus.Succeeded or ActionExecutionStatus.Partial;

    public static ActionExecutionResult Success(string message = "", ActionImplementationKind implementationKind = ActionImplementationKind.DirectApi)
        => new(ActionExecutionStatus.Succeeded, message, implementationKind)
        {
            ExecutionResult = ActionExecutionStatus.Succeeded.ToString(),
            ExecutionMessage = message,
        };

    public static ActionExecutionResult Partial(string message, ActionImplementationKind implementationKind = ActionImplementationKind.Partial)
        => new(ActionExecutionStatus.Partial, message, implementationKind)
        {
            ExecutionResult = ActionExecutionStatus.Partial.ToString(),
            ExecutionMessage = message,
        };

    public static ActionExecutionResult Unsupported(string message, ActionImplementationKind implementationKind = ActionImplementationKind.Unsupported)
        => new(ActionExecutionStatus.Unsupported, message, implementationKind)
        {
            ExecutionResult = ActionExecutionStatus.Unsupported.ToString(),
            ExecutionMessage = message,
        };

    public static ActionExecutionResult Skipped(string message)
        => new(ActionExecutionStatus.Skipped, message, ActionImplementationKind.Unsupported)
        {
            ExecutionResult = ActionExecutionStatus.Skipped.ToString(),
            ExecutionMessage = message,
        };

    public static ActionExecutionResult Failed(string message, Exception? exception = null, ActionImplementationKind implementationKind = ActionImplementationKind.Partial)
        => new(ActionExecutionStatus.Failed, message, implementationKind, exception)
        {
            ExecutionResult = ActionExecutionStatus.Failed.ToString(),
            ExecutionMessage = message,
            ExceptionType = exception?.GetType().FullName ?? string.Empty,
            ExceptionMessage = exception?.Message ?? string.Empty,
            StackTrace = exception?.StackTrace ?? string.Empty,
        };
}
