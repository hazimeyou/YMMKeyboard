using System.Windows.Input;
using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public sealed class ShortcutActionExecutor : IActionExecutor
{
    public static IShortcutSender ShortcutSender { get; set; } = new WindowsShortcutSender();
    public static IShortcutCommandExecutor ShortcutCommandExecutor { get; set; } = new YmmShortcutCommandExecutor();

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
        PluginLogger.Info("ShortcutActionExecutor", $"Shortcut request: mode={mode}, gestures={string.Join(" | ", gestures)}");

        if (mode.Equals("sequence", StringComparison.OrdinalIgnoreCase))
        {
            var sequence = new List<ShortcutKeyStroke>();
            foreach (var gesturePart in gestures)
            {
                if (!WindowsInputSender.TryParseShortcutKeyStroke(gesturePart, out var sequenceStroke, out var sequenceParseError))
                    return ActionExecutionResult.Failed(sequenceParseError);

                sequence.Add(sequenceStroke);
            }

            return ExecuteSequence(sequence, requireForeground);
        }

        if (!WindowsInputSender.TryParseShortcutKeyStroke(gestureText, out var stroke, out var parseError))
            return ActionExecutionResult.Failed(parseError);

        return mode.ToLowerInvariant() switch
        {
            "down" => ExecuteKeyDown(stroke.VirtualKey),
            "up" => ExecuteKeyUp(stroke.VirtualKey),
            _ => ExecuteTap(stroke, requireForeground),
        };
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

    public static ActionExecutionResult ExecuteTap(ShortcutKeyStroke stroke, bool requireForeground = false)
    {
        if (ShortcutCommandExecutor.TryExecuteShortcutTap(stroke, out var commandMessage, out var resolvedCommandName))
        {
            var result = ActionExecutionResult.Success(commandMessage, ActionImplementationKind.Shortcut);
            result.ExecutorName = nameof(ShortcutActionExecutor);
            result.ExecutionResult = result.Status.ToString();
            result.ExecutionMessage = result.Message;
            result.ResolvedCommandName = resolvedCommandName;
            PluginLogger.Info("ShortcutActionExecutor", $"Shortcut command executed: {resolvedCommandName}; {commandMessage}");
            return result;
        }

        if (!requireForeground && YmmInteropHelpers.TryEnsureYmmForeground(out var activationDetail))
            PluginLogger.Info("ShortcutActionExecutor", $"YMM4 foreground ensured: {activationDetail}");

        if (!SendTap(stroke))
            return BuildFailure(ShortcutSender.LastFailureDetail ?? "Shortcut key send failed.");

        PluginLogger.Info("ShortcutActionExecutor", $"Shortcut sent: vk=0x{stroke.VirtualKey:X2}, modifiers={stroke.Modifiers}");
        return BuildSuccess(stroke, "tap");
    }

    public static ActionExecutionResult ExecuteSequence(IEnumerable<ShortcutKeyStroke> gestures, bool requireForeground = false)
    {
        var parsedGestures = gestures.Where(gesture => gesture.VirtualKey != 0).ToList();
        if (parsedGestures.Count == 0)
            return ActionExecutionResult.Failed("Shortcut sequence is empty.");

        if (!requireForeground && YmmInteropHelpers.TryEnsureYmmForeground(out var activationDetail))
            PluginLogger.Info("ShortcutActionExecutor", $"YMM4 foreground ensured: {activationDetail}");

        var resolvedCommands = new List<string>();
        var usedSenderCount = 0;
        foreach (var gesture in parsedGestures)
        {
            if (ShortcutCommandExecutor.TryExecuteShortcutTap(gesture, out var commandMessage, out var resolvedCommandName))
            {
                if (!string.IsNullOrWhiteSpace(resolvedCommandName))
                    resolvedCommands.Add(resolvedCommandName);

                PluginLogger.Info("ShortcutActionExecutor", $"Shortcut command executed in sequence: {resolvedCommandName}; {commandMessage}");
                continue;
            }

            if (!SendTap(gesture))
                return BuildFailure(ShortcutSender.LastFailureDetail ?? "Shortcut sequence failed.");

            usedSenderCount++;
            PluginLogger.Info("ShortcutActionExecutor", $"Shortcut sent in sequence: vk=0x{gesture.VirtualKey:X2}, modifiers={gesture.Modifiers}");
        }

        var resultMessage = resolvedCommands.Count > 0
            ? $"Shortcut sequence executed via commands: {string.Join(", ", resolvedCommands)}"
            : usedSenderCount > 0
                ? "Shortcut sequence sent."
                : "Shortcut sequence executed.";

        var result = ActionExecutionResult.Success(resultMessage, ActionImplementationKind.Shortcut);
        result.ExecutorName = nameof(ShortcutActionExecutor);
        result.ExecutionResult = result.Status.ToString();
        result.ExecutionMessage = result.Message;
        result.ResolvedCommandName = string.Join(", ", resolvedCommands);
        return result;
    }

    public static ActionExecutionResult ExecuteKeyDown(ushort virtualKey)
    {
        if (!ShortcutSender.SendKeyDown(virtualKey))
            return BuildFailure(ShortcutSender.LastFailureDetail ?? "Shortcut key down failed.");

        var result = ActionExecutionResult.Success("Shortcut key sent.", ActionImplementationKind.Shortcut);
        result.ExecutorName = nameof(ShortcutActionExecutor);
        result.ExecutionResult = result.Status.ToString();
        result.ExecutionMessage = result.Message;
        return result;
    }

    public static ActionExecutionResult ExecuteKeyUp(ushort virtualKey)
    {
        if (!ShortcutSender.SendKeyUp(virtualKey))
            return BuildFailure(ShortcutSender.LastFailureDetail ?? "Shortcut key up failed.");

        var result = ActionExecutionResult.Success("Shortcut key sent.", ActionImplementationKind.Shortcut);
        result.ExecutorName = nameof(ShortcutActionExecutor);
        result.ExecutionResult = result.Status.ToString();
        result.ExecutionMessage = result.Message;
        return result;
    }

    private static bool SendTap(ShortcutKeyStroke stroke)
    {
        return stroke.HasModifiers
            ? ShortcutSender.SendShortcutTap(stroke)
            : ShortcutSender.SendKeyTap(stroke.VirtualKey);
    }

    private static ActionExecutionResult BuildSuccess(ShortcutKeyStroke stroke, string mode)
    {
        var tapMessage = !stroke.HasModifiers && mode.Equals("tap", StringComparison.OrdinalIgnoreCase)
            ? $"Shortcut key sent: {KeyInterop.KeyFromVirtualKey(stroke.VirtualKey)}"
            : "Shortcut key sent.";
        var result = ActionExecutionResult.Success(tapMessage, ActionImplementationKind.Shortcut);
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
