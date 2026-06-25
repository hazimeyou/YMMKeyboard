namespace YMMKeyboardPlugin.Actions;

public interface IShortcutCommandExecutor
{
    ShortcutExecutionResult ExecuteCommand(ShortcutExecutionRequest request);
    bool TryExecuteShortcutTap(ShortcutKeyStroke gesture, out string message, out string resolvedCommandName);

    bool TryExecuteShortcutSequence(IEnumerable<ShortcutKeyStroke> gestures, out string message, out string resolvedCommandName);
}
