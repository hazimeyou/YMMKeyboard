using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public sealed record ShortcutExecutionRequest(
    string ScenarioId,
    string ActionId,
    ShortcutExecutionMode Mode,
    bool RequireForeground,
    string RequestedCommandName)
{
    public static ShortcutExecutionRequest From(ActionExecutionContext context)
    {
        var requestedCommandName = context.Parameters.GetValueOrDefault("CommandName")
            ?? context.Parameters.GetValueOrDefault("Command")
            ?? context.Parameters.GetValueOrDefault("Name")
            ?? context.Parameters.GetValueOrDefault("Parameter")
            ?? string.Empty;
        var requireForeground = TryParseBool(context.Parameters.GetValueOrDefault("RequireForeground"));

        return new ShortcutExecutionRequest(
            context.SwitchName,
            context.Definition.Id,
            ShortcutExecutionMode.Command,
            requireForeground,
            requestedCommandName);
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
