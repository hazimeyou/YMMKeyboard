namespace YMMKeyboardPlugin.Actions;

public interface IYmmCommandExecutor
{
    YmmCommandExecutionResult Execute(string requestedCommandName);
}
