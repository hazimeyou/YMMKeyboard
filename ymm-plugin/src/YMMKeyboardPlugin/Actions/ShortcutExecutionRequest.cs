using System.Windows.Input;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public sealed record ShortcutExecutionRequest(
    string ScenarioId,
    string ActionId,
    ShortcutExecutionMode Mode,
    IReadOnlyList<ShortcutKeyStroke> Gestures,
    bool RequireForeground,
    string RequestedCommandName,
    string RawGestureText)
{
    public static ShortcutExecutionRequest From(ActionExecutionContext context)
    {
        var gestureText = context.Parameters.GetValueOrDefault("Gesture") ?? context.Parameters.GetValueOrDefault("Key") ?? string.Empty;
        var requestedCommandName = context.Parameters.GetValueOrDefault("CommandName")
            ?? context.Parameters.GetValueOrDefault("Command")
            ?? context.Parameters.GetValueOrDefault("Name")
            ?? context.Parameters.GetValueOrDefault("Parameter")
            ?? string.Empty;
        var modeText = (context.Parameters.GetValueOrDefault("Mode") ?? "Tap").Trim();
        var requireForeground = TryParseBool(context.Parameters.GetValueOrDefault("RequireForeground"));

        var mode = context.Definition.Id == "shortcut.command"
            ? ShortcutExecutionMode.Command
            : modeText.Equals("command", StringComparison.OrdinalIgnoreCase)
            ? ShortcutExecutionMode.Command
            : modeText.Equals("sequence", StringComparison.OrdinalIgnoreCase)
            ? ShortcutExecutionMode.Sequence
            : modeText.Equals("down", StringComparison.OrdinalIgnoreCase)
                ? ShortcutExecutionMode.KeyDown
                : modeText.Equals("up", StringComparison.OrdinalIgnoreCase)
                    ? ShortcutExecutionMode.KeyUp
                    : ShortcutExecutionMode.Tap;

        var gestures = new List<ShortcutKeyStroke>();
        if (mode == ShortcutExecutionMode.Sequence)
        {
            foreach (var gesturePart in gestureText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (WindowsInputSender.TryParseShortcutKeyStroke(gesturePart, out var stroke, out _))
                    gestures.Add(stroke);
            }
        }
        else if (mode != ShortcutExecutionMode.Command && WindowsInputSender.TryParseShortcutKeyStroke(gestureText, out var stroke, out _))
        {
            gestures.Add(stroke);
        }

        return new ShortcutExecutionRequest(
            context.SwitchName,
            context.Definition.Id,
            mode,
            gestures,
            requireForeground,
            requestedCommandName,
            gestureText);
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
