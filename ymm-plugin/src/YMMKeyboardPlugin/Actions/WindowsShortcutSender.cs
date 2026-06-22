using System.Windows.Input;

namespace YMMKeyboardPlugin.Actions;

public sealed class WindowsShortcutSender : IShortcutSender
{
    public string? LastFailureDetail => WindowsInputSender.LastFailureDetail;

    public bool SendKeyTap(ushort virtualKey) => WindowsInputSender.SendKeyTap(virtualKey);

    public bool SendKeyDown(ushort virtualKey) => WindowsInputSender.SendKeyDown(virtualKey);

    public bool SendKeyUp(ushort virtualKey) => WindowsInputSender.SendKeyUp(virtualKey);

    public bool SendShortcutTap(KeyGesture gesture) => WindowsInputSender.SendShortcutTap(gesture);

    public bool SendShortcutSequence(IEnumerable<KeyGesture> gestures) => WindowsInputSender.SendShortcutSequence(gestures);
}
