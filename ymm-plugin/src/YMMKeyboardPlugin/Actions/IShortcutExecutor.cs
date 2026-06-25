namespace YMMKeyboardPlugin.Actions;

public interface IShortcutExecutor
{
    ShortcutExecutionResult ExecuteCommand(ShortcutExecutionRequest request);
}
