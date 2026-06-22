using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public sealed class DiagnosticsActionExecutor : IActionExecutor
{
    public ActionExecutionResult Execute(ActionExecutionContext context)
    {
        var message = context.Definition.Id switch
        {
            "diagnostics.command-list" => LogCommandList(),
            "diagnostics.selected-item-type" => LogSelectedItemType(),
            "diagnostics.selected-item-properties" => LogSelectedItemProperties(),
            "diagnostics.timeline-position" => LogTimelinePosition(),
            "diagnostics.foreground-state" => LogForegroundState(),
            _ => $"Unsupported diagnostics action: {context.Definition.Id}",
        };

        return ActionExecutionResult.Success(message, ActionImplementationKind.DirectApi);
    }

    private static string LogCommandList()
    {
        var commands = YmmInteropHelpers.GetMainWindowCommandNames();
        var message = commands.Count == 0
            ? "No command bindings were found."
            : $"Commands: {string.Join(", ", commands)}";
        PluginLogger.Info("DiagnosticsActionExecutor", message);
        return message;
    }

    private static string LogSelectedItemType()
    {
        var message = YmmInteropHelpers.DescribeSelectedItemTypes();
        PluginLogger.Info("DiagnosticsActionExecutor", message);
        return message;
    }

    private static string LogSelectedItemProperties()
    {
        var message = YmmInteropHelpers.DescribeSelectedItemPublicProperties();
        PluginLogger.Info("DiagnosticsActionExecutor", message);
        return message;
    }

    private static string LogTimelinePosition()
    {
        var message = YmmInteropHelpers.DescribeTimelinePosition();
        PluginLogger.Info("DiagnosticsActionExecutor", message);
        return message;
    }

    private static string LogForegroundState()
    {
        var message = YmmInteropHelpers.DescribeForegroundState();
        PluginLogger.Info("DiagnosticsActionExecutor", message);
        return message;
    }
}
