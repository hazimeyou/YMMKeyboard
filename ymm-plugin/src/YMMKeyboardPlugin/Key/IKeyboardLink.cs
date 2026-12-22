using YMMKeyboardPlugin.Key;

namespace YMMKeyboardPlugin;

internal interface IInputResetSource
{
    event Action<string>? InputReset;
}

public interface IKeyboardLink : IDisposable
{
    event Action<SerialKeyboardDevice>? DeviceDetected;
    event Action<SerialKeyboardDevice, KeyEvent>? KeyEventReceived;
    IReadOnlyList<string> KnownUids { get; }
    void Start();
}
