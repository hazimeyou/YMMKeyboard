using System.Runtime.InteropServices;
using System.Windows.Input;
using WpfKey = System.Windows.Input.Key;
using YMMKeyboardPlugin.Logging;

namespace YMMKeyboardPlugin.Actions;

internal static class WindowsInputSender
{
    private const uint InputKeyboard = 1;
    private const uint KeyeventfKeyup = 0x0002;
    private const uint KeyeventfScancode = 0x0008;

    public static string? LastFailureDetail { get; private set; }

    public static bool SendKeyTap(ushort virtualKey)
    {
        LastFailureDetail = null;
        PluginLogger.Info("WindowsInputSender", $"KeyTap start: vk=0x{virtualKey:X2}");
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

        PluginLogger.Info("WindowsInputSender", $"KeyTap sent: vk=0x{virtualKey:X2}");
        return true;
    }

    public static bool SendKeyDown(ushort virtualKey)
    {
        LastFailureDetail = null;
        PluginLogger.Info("WindowsInputSender", $"KeyDown start: vk=0x{virtualKey:X2}");
        return SendInputs(CreateKeyInput(virtualKey, keyUp: false));
    }

    public static bool SendKeyUp(ushort virtualKey)
    {
        LastFailureDetail = null;
        PluginLogger.Info("WindowsInputSender", $"KeyUp start: vk=0x{virtualKey:X2}");
        return SendInputs(CreateKeyInput(virtualKey, keyUp: true));
    }

    public static bool SendShortcutTap(ShortcutKeyStroke gesture)
    {
        LastFailureDetail = null;
        PluginLogger.Info("WindowsInputSender", $"ShortcutTap start: vk=0x{gesture.VirtualKey:X2}, modifiers={gesture.Modifiers}");

        var inputs = new List<INPUT>();
        foreach (var modifier in GetModifierVirtualKeys(gesture.Modifiers))
            inputs.Add(CreateKeyInput(modifier, keyUp: false));

        if (gesture.VirtualKey == 0)
        {
            LastFailureDetail = "No virtual key was provided.";
            return false;
        }

        inputs.Add(CreateKeyInput(gesture.VirtualKey, keyUp: false));
        inputs.Add(CreateKeyInput(gesture.VirtualKey, keyUp: true));

        foreach (var modifier in GetModifierVirtualKeys(gesture.Modifiers).Reverse())
            inputs.Add(CreateKeyInput(modifier, keyUp: true));

        var success = SendInputs(inputs.ToArray());
        if (success)
            PluginLogger.Info("WindowsInputSender", $"ShortcutTap sent: vk=0x{gesture.VirtualKey:X2}, modifiers={gesture.Modifiers}");
        return success;
    }

    public static bool SendShortcutSequence(IEnumerable<ShortcutKeyStroke> gestures)
    {
        LastFailureDetail = null;
        var list = gestures.Where(g => g.VirtualKey != 0).ToList();
        if (list.Count == 0)
        {
            LastFailureDetail = "No shortcut gestures were provided.";
            return false;
        }

        PluginLogger.Info("WindowsInputSender", $"ShortcutSequence start: {string.Join(", ", list.Select(g => $"0x{g.VirtualKey:X2}/{g.Modifiers}"))}");
        foreach (var gesture in list)
        {
            if (!SendShortcutTap(gesture))
                return false;
        }

        PluginLogger.Info("WindowsInputSender", $"ShortcutSequence sent: count={list.Count}");
        return true;
    }

    public static bool TryParseShortcutKeyStroke(string? gestureText, out ShortcutKeyStroke gesture, out string error)
    {
        gesture = default;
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

        var virtualKey = (ushort)KeyInterop.VirtualKeyFromKey(key.Value);
        if (virtualKey == 0)
        {
            error = $"Unsupported key: {key}";
            return false;
        }

        gesture = new ShortcutKeyStroke(virtualKey, modifiers);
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

        PluginLogger.Info("WindowsInputSender", $"SendInput sent: count={inputs.Length}");
        return true;
    }

    private static IEnumerable<ushort> GetModifierVirtualKeys(ModifierKeys modifiers)
    {
        if (modifiers.HasFlag(ModifierKeys.Control))
            yield return 0x11;
        if (modifiers.HasFlag(ModifierKeys.Shift))
            yield return 0x10;
        if (modifiers.HasFlag(ModifierKeys.Alt))
            yield return 0x12;
        if (modifiers.HasFlag(ModifierKeys.Windows))
            yield return 0x5B;
    }

    private static bool TryParseKey(string value, out WpfKey key)
    {
        if (Enum.TryParse(value, ignoreCase: true, out key))
            return true;

        if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase) &&
            ushort.TryParse(value[2..], System.Globalization.NumberStyles.HexNumber, null, out var virtualKey))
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
