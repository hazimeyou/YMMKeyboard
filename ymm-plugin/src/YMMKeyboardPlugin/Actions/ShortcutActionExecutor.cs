using System.Windows.Input;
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
            return ActionExecutionResult.Skipped(message);
        }

        var gestures = gestureText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (mode.Equals("sequence", StringComparison.OrdinalIgnoreCase))
        {
            var parsedSequence = new List<KeyGesture>();
            foreach (var gesturePart in gestures)
            {
                if (!WindowsInputSender.TryParseGesture(gesturePart, out var gesture, out var error) || gesture is null)
                    return ActionExecutionResult.Failed(error);
                parsedSequence.Add(gesture);
            }

            var ok = ShortcutSender.SendShortcutSequence(parsedSequence);
            return ok
                ? ActionExecutionResult.Success("Shortcut sequence sent.", ActionImplementationKind.Shortcut)
                : ActionExecutionResult.Failed(ShortcutSender.LastFailureDetail ?? "Shortcut sequence failed.");
        }

        if (!WindowsInputSender.TryParseGesture(gestureText, out var parsedGesture, out var parseError) || parsedGesture is null)
            return ActionExecutionResult.Failed(parseError);

        var success = mode.ToLowerInvariant() switch
        {
            "down" => ShortcutSender.SendKeyDown((ushort)KeyInterop.VirtualKeyFromKey(parsedGesture.Key)),
            "up" => ShortcutSender.SendKeyUp((ushort)KeyInterop.VirtualKeyFromKey(parsedGesture.Key)),
            _ => ShortcutSender.SendShortcutTap(parsedGesture),
        };

        if (!success)
            return ActionExecutionResult.Failed(ShortcutSender.LastFailureDetail ?? "Shortcut key send failed.");

        return ActionExecutionResult.Success("Shortcut key sent.", ActionImplementationKind.Shortcut);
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
}
