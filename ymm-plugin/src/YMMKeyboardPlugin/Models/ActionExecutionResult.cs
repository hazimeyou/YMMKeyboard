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

    public ActionExecutionStatus Status { get; }
    public string Message { get; }
    public ActionImplementationKind ImplementationKind { get; }
    public Exception? Exception { get; }

    public bool Succeeded => Status is ActionExecutionStatus.Succeeded or ActionExecutionStatus.Partial;

    public static ActionExecutionResult Success(string message = "", ActionImplementationKind implementationKind = ActionImplementationKind.DirectApi)
        => new(ActionExecutionStatus.Succeeded, message, implementationKind);

    public static ActionExecutionResult Partial(string message, ActionImplementationKind implementationKind = ActionImplementationKind.Partial)
        => new(ActionExecutionStatus.Partial, message, implementationKind);

    public static ActionExecutionResult Unsupported(string message, ActionImplementationKind implementationKind = ActionImplementationKind.Unsupported)
        => new(ActionExecutionStatus.Unsupported, message, implementationKind);

    public static ActionExecutionResult Skipped(string message)
        => new(ActionExecutionStatus.Skipped, message, ActionImplementationKind.Unsupported);

    public static ActionExecutionResult Failed(string message, Exception? exception = null, ActionImplementationKind implementationKind = ActionImplementationKind.Partial)
        => new(ActionExecutionStatus.Failed, message, implementationKind, exception);
}
