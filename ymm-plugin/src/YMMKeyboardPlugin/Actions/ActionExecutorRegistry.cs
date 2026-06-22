using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Settings;
using YMMKeyboardPlugin.Key;

namespace YMMKeyboardPlugin.Actions;

public static class ActionExecutorRegistry
{
    private static readonly IReadOnlyDictionary<ActionCategory, IActionExecutor> executors = new Dictionary<ActionCategory, IActionExecutor>
    {
        [ActionCategory.Timeline] = new TimelineActionExecutor(),
        [ActionCategory.Item] = new ItemActionExecutor(),
        [ActionCategory.ItemParameter] = new ItemParameterActionExecutor(),
        [ActionCategory.Shortcut] = new ShortcutActionExecutor(),
        [ActionCategory.Template] = new TemplateActionExecutor(),
        [ActionCategory.Diagnostics] = new DiagnosticsActionExecutor(),
        [ActionCategory.Other] = new LegacyActionExecutor(),
    };

    public static ActionExecutionResult Execute(ButtonConfig config, string switchName, string sourceName, KeyEvent? input = null)
    {
        var definition = ActionCatalog.Resolve(config);
        if (definition is null)
        {
            var message = $"Unknown action: category={config.ActionCategory}, id={config.ActionId}, name={config.ActionName}";
            PluginLogger.Warn("ActionExecutorRegistry", message);
            return ActionExecutionResult.Unsupported(message);
        }

        var parameters = ActionParameterBag.Parse(config.Parameter);
        var context = new ActionExecutionContext(definition, config, switchName, sourceName, input, parameters.Values);

        if (!executors.TryGetValue(definition.Category, out var executor))
            return ActionExecutionResult.Unsupported($"No executor registered for {definition.Category}");

        try
        {
            var result = executor.Execute(context);
            PluginLogger.Info("ActionExecutorRegistry", $"Executed {definition.Category}/{definition.Id} => {result.Status}; {result.Message}");
            return result;
        }
        catch (Exception ex)
        {
            PluginLogger.Error("ActionExecutorRegistry", $"Execution failed: {definition.Category}/{definition.Id}", ex);
            return ActionExecutionResult.Failed(ex.Message, ex, definition.ImplementationKind);
        }
    }
}
