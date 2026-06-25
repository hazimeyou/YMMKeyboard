namespace YMMKeyboardPlugin.Actions;

public interface IShortcutCommandExecutor
{
    ShortcutExecutionResult ExecuteCommand(ShortcutExecutionRequest request);
}
