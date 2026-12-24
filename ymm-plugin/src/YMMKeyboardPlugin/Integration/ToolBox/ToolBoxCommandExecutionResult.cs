namespace YMMKeyboardPlugin.Integration.ToolBox;

public enum ToolBoxCommandExecutionStatus
{
    Succeeded,
    PluginUnavailable,
    ContextUnavailable,
    CommandNotFound,
    CannotExecute,
    Failed,
}

public sealed record ToolBoxCommandExecutionResult(
    ToolBoxCommandExecutionStatus Status,
    string CommandName,
    string Message,
    Exception? Exception = null)
{
    public bool Succeeded => Status == ToolBoxCommandExecutionStatus.Succeeded;
}
