namespace YMMKeyboardPlugin.Actions;

public interface IShortcutExecutor
{
    ShortcutExecutionResult ExecuteTap(ShortcutExecutionRequest request);
    ShortcutExecutionResult ExecuteSequence(ShortcutExecutionRequest request);
    ShortcutExecutionResult ExecuteKeyDown(ShortcutExecutionRequest request);
    ShortcutExecutionResult ExecuteKeyUp(ShortcutExecutionRequest request);
}
