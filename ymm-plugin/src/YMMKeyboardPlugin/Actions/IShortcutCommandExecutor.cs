namespace YMMKeyboardPlugin.Actions;

public interface IShortcutCommandExecutor
{
    bool TryExecuteShortcutTap(ShortcutKeyStroke gesture, out string message, out string resolvedCommandName);

    bool TryExecuteShortcutSequence(IEnumerable<ShortcutKeyStroke> gestures, out string message, out string resolvedCommandName);
}
