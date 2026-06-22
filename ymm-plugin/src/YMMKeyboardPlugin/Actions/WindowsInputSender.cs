using System.Runtime.InteropServices;
using WpfKey = System.Windows.Input.Key;
using System.Windows.Input;
using YMMKeyboardPlugin.Logging;

namespace YMMKeyboardPlugin.Actions;

internal static class WindowsInputSender
{
    private const uint InputKeyboard = 1;
    private const uint KeyeventfKeyup = 0x0002;
    private const uint KeyeventfScancode = 0x0008;
    private const uint KeyeventfExtendedkey = 0x0001;

    public static string? LastFailureDetail { get; private set; }

    public static bool SendKeyTap(ushort virtualKey)
    {
        LastFailureDetail = null;
        var inputs = new[]
        {
            CreateKeyInput(virtualKey, keyUp: false),
            CreateKeyInput(virtualKey, keyUp: true),
        };

        var sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        if (sent != inputs.Length)
        {
            var lastError = Marshal.GetLastWin32Error();
            LastFailureDetail = $"SendInput failed. vk=0x{virtualKey:X2}, sent={sent}/{inputs.Length}, lastError={lastError}";
            PluginLogger.Warn("WindowsInputSender", LastFailureDetail);
            return false;
        }

        return true;
    }

    public static bool SendKeyDown(ushort virtualKey)
    {
        LastFailureDetail = null;
        return SendInputs(CreateKeyInput(virtualKey, keyUp: false));
    }

    public static bool SendKeyUp(ushort virtualKey)
    {
        LastFailureDetail = null;
        return SendInputs(CreateKeyInput(virtualKey, keyUp: true));
    }

    public static bool SendShortcutTap(IEnumerable<ushort> virtualKeys)
    {
        LastFailureDetail = null;
        var keys = virtualKeys.Where(vk => vk != 0).Distinct().ToArray();
        if (keys.Length == 0)
        {
            LastFailureDetail = "No virtual keys were provided.";
            return false;
        }

        var inputs = new List<INPUT>();
        foreach (var modifier in keys.Take(keys.Length - 1))
            inputs.Add(CreateKeyInput(modifier, keyUp: false));

        inputs.Add(CreateKeyInput(keys[^1], keyUp: false));
        inputs.Add(CreateKeyInput(keys[^1], keyUp: true));

        for (var i = keys.Length - 2; i >= 0; i--)
            inputs.Add(CreateKeyInput(keys[i], keyUp: true));

        return SendInputs(inputs.ToArray());
    }

    public static bool SendShortcutTap(KeyGesture gesture)
    {
        var keys = ConvertGestureToVirtualKeys(gesture);
        return SendShortcutTap(keys);
    }

    public static bool SendShortcutSequence(IEnumerable<KeyGesture> gestures)
    {
        LastFailureDetail = null;
        var list = gestures.Where(g => g.Key != WpfKey.None).ToList();
        if (list.Count == 0)
        {
            LastFailureDetail = "No shortcut gestures were provided.";
            return false;
        }

        foreach (var gesture in list)
        {
            if (!SendShortcutTap(gesture))
                return false;
        }

        return true;
    }

    public static bool TryParseGesture(string? gestureText, out KeyGesture? gesture, out string error)
    {
        gesture = null;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(gestureText))
        {
            error = "Gesture is empty.";
            return false;
        }

        var parts = gestureText.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            error = "Gesture is empty.";
            return false;
        }

        ModifierKeys modifiers = ModifierKeys.None;
        WpfKey? key = null;
        foreach (var part in parts)
        {
            switch (part.Trim().ToLowerInvariant())
            {
                case "ctrl":
                case "control":
                    modifiers |= ModifierKeys.Control;
                    continue;
                case "shift":
                    modifiers |= ModifierKeys.Shift;
                    continue;
                case "alt":
                    modifiers |= ModifierKeys.Alt;
                    continue;
                case "win":
                case "windows":
                    modifiers |= ModifierKeys.Windows;
                    continue;
            }

            if (!TryParseKey(part, out var parsedKey))
            {
                error = $"Unknown key: {part}";
                return false;
            }

            key = parsedKey;
        }

        if (key is null || key == WpfKey.None)
        {
            error = "No key specified.";
            return false;
        }

        gesture = new KeyGesture(key.Value, modifiers);
        return true;
    }

    private static INPUT CreateKeyInput(ushort virtualKey, bool keyUp)
    {
        return new INPUT
        {
            type = InputKeyboard,
            U = new InputUnion
            {
                ki = new KEYBDINPUT
                {
                    wVk = virtualKey,
                    wScan = 0,
                    dwFlags = (keyUp ? KeyeventfKeyup : 0) | KeyeventfScancode,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero,
                }
            }
        };
    }

    private static bool SendInputs(params INPUT[] inputs)
    {
        if (inputs.Length == 0)
        {
            LastFailureDetail = "No input events were created.";
            return false;
        }

        var sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        if (sent != inputs.Length)
        {
            var lastError = Marshal.GetLastWin32Error();
            LastFailureDetail = $"SendInput failed. sent={sent}/{inputs.Length}, lastError={lastError}";
            PluginLogger.Warn("WindowsInputSender", LastFailureDetail);
            return false;
        }

        return true;
    }

    private static IEnumerable<ushort> ConvertGestureToVirtualKeys(KeyGesture gesture)
    {
        if (gesture.Modifiers.HasFlag(ModifierKeys.Control))
            yield return 0x11;
        if (gesture.Modifiers.HasFlag(ModifierKeys.Shift))
            yield return 0x10;
        if (gesture.Modifiers.HasFlag(ModifierKeys.Alt))
            yield return 0x12;
        if (gesture.Modifiers.HasFlag(ModifierKeys.Windows))
            yield return 0x5B;

        var virtualKey = (ushort)KeyInterop.VirtualKeyFromKey(gesture.Key);
        if (virtualKey != 0)
            yield return virtualKey;
    }

    private static bool TryParseKey(string value, out WpfKey key)
    {
            if (Enum.TryParse(value, ignoreCase: true, out key))
                return true;

        if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase) && ushort.TryParse(value[2..], System.Globalization.NumberStyles.HexNumber, null, out var virtualKey))
        {
            key = KeyInterop.KeyFromVirtualKey(virtualKey);
            return key != WpfKey.None;
        }

        var converter = new KeyConverter();
        try
        {
            if (converter.ConvertFromString(value) is WpfKey parsed)
            {
                key = parsed;
                return true;
            }
        }
        catch
        {
            // ignore
        }

        key = WpfKey.None;
        return false;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint cInputs, INPUT[] pInputs, int cbSize);

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion U;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HARDWAREINPUT
    {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }
}
