using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public sealed class ShortcutActionExecutor : IActionExecutor
{
    public static IShortcutExecutor ShortcutExecutor { get; set; } = new YmmShortcutExecutor();

    public ActionExecutionResult Execute(ActionExecutionContext context)
    {
        var request = ShortcutExecutionRequest.From(context);
        if (string.IsNullOrWhiteSpace(request.RequestedCommandName))
            return ActionExecutionResult.Failed("shortcut.command CommandName is empty.");

        var result = ShortcutExecutor.ExecuteCommand(request);
        return result.ToActionExecutionResult();
    }

    public static ShortcutExecutionResult ExecuteCommand(string commandName, bool requireForeground = false, string? scenarioId = null, string? actionId = null)
    {
        return ShortcutExecutor.ExecuteCommand(new ShortcutExecutionRequest(
            scenarioId ?? string.Empty,
            actionId ?? "shortcut.command",
            ShortcutExecutionMode.Command,
            requireForeground,
            commandName));
    }
}
