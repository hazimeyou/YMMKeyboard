using System.Windows.Input;

namespace YMMKeyboardPlugin.Actions;

public readonly record struct ShortcutKeyStroke(ushort VirtualKey, ModifierKeys Modifiers)
{
    public bool HasModifiers => Modifiers != ModifierKeys.None;
}
