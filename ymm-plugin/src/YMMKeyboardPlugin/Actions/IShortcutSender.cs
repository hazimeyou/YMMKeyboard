using System.Windows.Input;

namespace YMMKeyboardPlugin.Actions;

public interface IShortcutSender
{
    string? LastFailureDetail { get; }
    bool SendKeyTap(ushort virtualKey);
    bool SendKeyDown(ushort virtualKey);
    bool SendKeyUp(ushort virtualKey);
    bool SendShortcutTap(KeyGesture gesture);
    bool SendShortcutSequence(IEnumerable<KeyGesture> gestures);
}
