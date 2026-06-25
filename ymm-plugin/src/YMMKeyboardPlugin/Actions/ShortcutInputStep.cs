using System.Windows.Input;

namespace YMMKeyboardPlugin.Actions;

public readonly record struct ShortcutInputStep(ShortcutInputStepType StepType, ushort VirtualKey, ModifierKeys Modifiers, int DelayMilliseconds = 0)
{
    public static ShortcutInputStep KeyDown(ushort virtualKey, ModifierKeys modifiers)
        => new(ShortcutInputStepType.KeyDown, virtualKey, modifiers);

    public static ShortcutInputStep KeyUp(ushort virtualKey, ModifierKeys modifiers)
        => new(ShortcutInputStepType.KeyUp, virtualKey, modifiers);

    public static ShortcutInputStep Delay(int milliseconds)
        => new(ShortcutInputStepType.Delay, 0, ModifierKeys.None, milliseconds);
}
