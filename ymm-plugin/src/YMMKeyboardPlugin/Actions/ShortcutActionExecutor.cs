using System.Windows.Input;
using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public sealed class ShortcutActionExecutor : IActionExecutor
{
    public static IShortcutExecutor ShortcutExecutor { get; set; } = new YmmShortcutExecutor();

    public ActionExecutionResult Execute(ActionExecutionContext context)
    {
        var request = ShortcutExecutionRequest.From(context);
        if (string.Equals(request.ActionId, "shortcut.command", StringComparison.OrdinalIgnoreCase) && request.Mode != ShortcutExecutionMode.Command)
            request = request with { Mode = ShortcutExecutionMode.Command, Gestures = Array.Empty<ShortcutKeyStroke>() };

        if (request.Mode == ShortcutExecutionMode.Command && string.IsNullOrWhiteSpace(request.RequestedCommandName))
            return ActionExecutionResult.Failed("shortcut.command CommandName is empty.");

        if (request.Mode != ShortcutExecutionMode.Command && request.Gestures.Count == 0)
            return ActionExecutionResult.Failed($"Shortcut gesture is empty or invalid: {context.Parameters.GetValueOrDefault("Gesture") ?? context.Parameters.GetValueOrDefault("Key") ?? string.Empty}");

        var result = Execute(request);
        return result.ToActionExecutionResult();
    }

    public static ShortcutExecutionResult ExecuteCommand(string commandName, bool requireForeground = false, string? scenarioId = null, string? actionId = null)
        => Execute(new ShortcutExecutionRequest(
            scenarioId ?? string.Empty,
            actionId ?? "shortcut.command",
            ShortcutExecutionMode.Command,
            Array.Empty<ShortcutKeyStroke>(),
            requireForeground,
            commandName,
            string.Empty));

    public static ShortcutExecutionResult ExecuteTap(ShortcutKeyStroke stroke, bool requireForeground = false, string? scenarioId = null, string? actionId = null)
        => Execute(new ShortcutExecutionRequest(
            scenarioId ?? string.Empty,
            actionId ?? "shortcut.send",
            ShortcutExecutionMode.Tap,
            new[] { stroke },
            requireForeground,
            string.Empty,
            string.Empty));

    public static ShortcutExecutionResult ExecuteSequence(IEnumerable<ShortcutKeyStroke> gestures, bool requireForeground = false, string? scenarioId = null, string? actionId = null)
        => Execute(new ShortcutExecutionRequest(
            scenarioId ?? string.Empty,
            actionId ?? "shortcut.send",
            ShortcutExecutionMode.Sequence,
            gestures.ToArray(),
            requireForeground,
            string.Empty,
            string.Empty));

    public static ShortcutExecutionResult ExecuteKeyDown(ushort virtualKey, ModifierKeys modifiers = ModifierKeys.None, bool requireForeground = false, string? scenarioId = null, string? actionId = null)
        => Execute(new ShortcutExecutionRequest(
            scenarioId ?? string.Empty,
            actionId ?? "shortcut.send",
            ShortcutExecutionMode.KeyDown,
            new[] { new ShortcutKeyStroke(virtualKey, modifiers) },
            requireForeground,
            string.Empty,
            string.Empty));

    public static ShortcutExecutionResult ExecuteKeyUp(ushort virtualKey, ModifierKeys modifiers = ModifierKeys.None, bool requireForeground = false, string? scenarioId = null, string? actionId = null)
        => Execute(new ShortcutExecutionRequest(
            scenarioId ?? string.Empty,
            actionId ?? "shortcut.send",
            ShortcutExecutionMode.KeyUp,
            new[] { new ShortcutKeyStroke(virtualKey, modifiers) },
            requireForeground,
            string.Empty,
            string.Empty));

    private static ShortcutExecutionResult Execute(ShortcutExecutionRequest request)
    {
        return request.Mode switch
        {
            ShortcutExecutionMode.Command => ShortcutExecutor.ExecuteCommand(request),
            ShortcutExecutionMode.Sequence => ShortcutExecutor.ExecuteSequence(request),
            ShortcutExecutionMode.KeyDown => ShortcutExecutor.ExecuteKeyDown(request),
            ShortcutExecutionMode.KeyUp => ShortcutExecutor.ExecuteKeyUp(request),
            _ => ShortcutExecutor.ExecuteTap(request),
        };
    }
}
