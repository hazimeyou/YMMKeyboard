using System.Windows.Input;
using WpfKey = System.Windows.Input.Key;
using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public sealed class ShortcutActionExecutor : IActionExecutor
{
    public static IShortcutSender ShortcutSender { get; set; } = new WindowsShortcutSender();

    public ActionExecutionResult Execute(ActionExecutionContext context)
    {
        var gestureText = context.Parameters.GetValueOrDefault("Gesture") ?? context.Parameters.GetValueOrDefault("Key") ?? string.Empty;
        var mode = (context.Parameters.GetValueOrDefault("Mode") ?? "Tap").Trim();
        var requireForeground = TryParseBool(context.Parameters.GetValueOrDefault("RequireForeground"));

        if (string.IsNullOrWhiteSpace(gestureText))
            return ActionExecutionResult.Failed("Shortcut gesture is empty.");

        if (requireForeground && !YmmInteropHelpers.IsYmmForeground(out var foregroundDetail))
        {
            var message = $"YMM4 is not foreground: {foregroundDetail}";
            PluginLogger.Warn("ShortcutActionExecutor", message);
            var skipped = ActionExecutionResult.Skipped(message);
            skipped.ExecutorName = nameof(ShortcutActionExecutor);
            skipped.ExecutionResult = skipped.Status.ToString();
            skipped.ExecutionMessage = skipped.Message;
            return skipped;
        }

        var gestures = gestureText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (mode.Equals("sequence", StringComparison.OrdinalIgnoreCase))
            return ExecuteSequence(gestures);

        if (!TryParseShortcutKeyGesture(gestureText, out var key, out var modifiers, out var parseError))
            return ActionExecutionResult.Failed(parseError);

        var isKeyTapOnly = modifiers == ModifierKeys.None;
        var success = mode.ToLowerInvariant() switch
        {
            "down" => ShortcutSender.SendKeyDown((ushort)KeyInterop.VirtualKeyFromKey(key)),
            "up" => ShortcutSender.SendKeyUp((ushort)KeyInterop.VirtualKeyFromKey(key)),
            _ when isKeyTapOnly => ShortcutSender.SendKeyTap((ushort)KeyInterop.VirtualKeyFromKey(key)),
            _ => ShortcutSender.SendShortcutTap(new KeyGesture(key, modifiers)),
        };

        if (!success)
            return BuildFailure("Shortcut key send failed.");

        var tapMessage = isKeyTapOnly && mode.Equals("tap", StringComparison.OrdinalIgnoreCase)
            ? $"Shortcut key sent: {key}"
            : "Shortcut key sent.";
        var result = ActionExecutionResult.Success(tapMessage, ActionImplementationKind.Shortcut);
        result.ExecutorName = nameof(ShortcutActionExecutor);
        result.ExecutionResult = result.Status.ToString();
        result.ExecutionMessage = result.Message;
        return result;
    }

    private static bool TryParseBool(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        return value.Equals("1", StringComparison.OrdinalIgnoreCase)
            || value.Equals("true", StringComparison.OrdinalIgnoreCase)
            || value.Equals("yes", StringComparison.OrdinalIgnoreCase)
            || value.Equals("on", StringComparison.OrdinalIgnoreCase);
    }

    private static ActionExecutionResult ExecuteSequence(IEnumerable<string> gestures)
    {
        foreach (var gesturePart in gestures)
        {
            if (!TryParseShortcutKeyGesture(gesturePart, out var key, out var modifiers, out var error))
                return ActionExecutionResult.Failed(error);

            var success = modifiers == ModifierKeys.None
                ? ShortcutSender.SendKeyTap((ushort)KeyInterop.VirtualKeyFromKey(key))
                : ShortcutSender.SendShortcutTap(new KeyGesture(key, modifiers));

            if (!success)
                return BuildFailure(ShortcutSender.LastFailureDetail ?? "Shortcut sequence failed.");
        }

        var result = ActionExecutionResult.Success("Shortcut sequence sent.", ActionImplementationKind.Shortcut);
        result.ExecutorName = nameof(ShortcutActionExecutor);
        result.ExecutionResult = result.Status.ToString();
        result.ExecutionMessage = result.Message;
        return result;
    }

    private static ActionExecutionResult BuildFailure(string message)
    {
        var failed = ActionExecutionResult.Failed(message);
        failed.ExecutorName = nameof(ShortcutActionExecutor);
        failed.ExecutionResult = failed.Status.ToString();
        failed.ExecutionMessage = failed.Message;
        return failed;
    }

    private static bool TryParseShortcutKeyGesture(string gestureText, out WpfKey key, out ModifierKeys modifiers, out string error)
    {
        key = WpfKey.None;
        modifiers = ModifierKeys.None;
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

            if (!TryParseKey(part, out key))
            {
                error = $"Unknown key: {part}";
                return false;
            }
        }

        if (key == WpfKey.None)
        {
            error = "No key specified.";
            return false;
        }

        return true;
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
}
