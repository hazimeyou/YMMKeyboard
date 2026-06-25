namespace YMMKeyboardPlugin.Actions;

public interface IShortcutExecutor
{
    ShortcutExecutionResult ExecuteCommand(ShortcutExecutionRequest request);
    ShortcutExecutionResult ExecuteTap(ShortcutExecutionRequest request);
    ShortcutExecutionResult ExecuteSequence(ShortcutExecutionRequest request);
    ShortcutExecutionResult ExecuteKeyDown(ShortcutExecutionRequest request);
    ShortcutExecutionResult ExecuteKeyUp(ShortcutExecutionRequest request);
}
