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
            var skipped = ActionExecutionResult.Skipped(message);
            skipped.ExecutorName = nameof(ShortcutActionExecutor);
            skipped.ExecutionResult = skipped.Status.ToString();
            skipped.ExecutionMessage = skipped.Message;
            return skipped;
        }

        if (!requireForeground && YmmInteropHelpers.TryEnsureYmmForeground(out var activationDetail))
        {
            PluginLogger.Info("ShortcutActionExecutor", $"YMM4 foreground ensured: {activationDetail}");
        }

        var gestures = gestureText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        PluginLogger.Info("ShortcutActionExecutor", $"Shortcut request: mode={mode}, gestures={string.Join(" | ", gestures)}");

        if (mode.Equals("sequence", StringComparison.OrdinalIgnoreCase))
            return ExecuteSequence(gestures);

        if (!WindowsInputSender.TryParseShortcutKeyStroke(gestureText, out var stroke, out var parseError))
            return ActionExecutionResult.Failed(parseError);

        var success = mode.ToLowerInvariant() switch
        {
            "down" => ShortcutSender.SendKeyDown(stroke.VirtualKey),
            "up" => ShortcutSender.SendKeyUp(stroke.VirtualKey),
            _ when !stroke.HasModifiers => ShortcutSender.SendKeyTap(stroke.VirtualKey),
            _ => ShortcutSender.SendShortcutTap(stroke),
        };

        if (!success)
            return BuildFailure("Shortcut key send failed.");

        var tapMessage = !stroke.HasModifiers && mode.Equals("tap", StringComparison.OrdinalIgnoreCase)
            ? $"Shortcut key sent: {KeyInterop.KeyFromVirtualKey(stroke.VirtualKey)}"
            : "Shortcut key sent.";
        PluginLogger.Info("ShortcutActionExecutor", $"Shortcut sent: vk=0x{stroke.VirtualKey:X2}, modifiers={stroke.Modifiers}, mode={mode}");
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
        var parsedGestures = new List<ShortcutKeyStroke>();
        foreach (var gesturePart in gestures)
        {
            if (!WindowsInputSender.TryParseShortcutKeyStroke(gesturePart, out var stroke, out var error))
                return ActionExecutionResult.Failed(error);

            parsedGestures.Add(stroke);
        }

        if (!ShortcutSender.SendShortcutSequence(parsedGestures))
            return BuildFailure(ShortcutSender.LastFailureDetail ?? "Shortcut sequence failed.");

        PluginLogger.Info("ShortcutActionExecutor", $"Shortcut sequence sent: {string.Join(", ", parsedGestures.Select(stroke => $"0x{stroke.VirtualKey:X2}/{stroke.Modifiers}"))}");
        var result = ActionExecutionResult.Success("Shortcut sequence sent.", ActionImplementationKind.Shortcut);
        result.ExecutorName = nameof(ShortcutActionExecutor);
        result.ExecutionResult = result.Status.ToString();
        result.ExecutionMessage = result.Message;
        return result;
    }

    private static ActionExecutionResult BuildFailure(string message)
    {
        PluginLogger.Warn("ShortcutActionExecutor", message);
        var failed = ActionExecutionResult.Failed(message);
        failed.ExecutorName = nameof(ShortcutActionExecutor);
        failed.ExecutionResult = failed.Status.ToString();
        failed.ExecutionMessage = failed.Message;
        return failed;
    }

}
