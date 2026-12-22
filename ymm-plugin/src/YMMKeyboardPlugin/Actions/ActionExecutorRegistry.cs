using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Settings;
using YMMKeyboardPlugin.Key;
using YMMKeyboardPlugin.Mapping;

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

    internal static ActionExecutionResult Execute(ActionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Execute(request, executors);
    }

    internal static ActionExecutionResult Execute(
        ActionRequest request,
        IReadOnlyDictionary<ActionCategory, IActionExecutor> executorMap)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Execute(request.ToButtonConfig(), request.SwitchName, request.SourceName, request.Input, executorMap);
    }

    public static ActionExecutionResult Execute(ButtonConfig config, string switchName, string sourceName, KeyEvent? input = null)
    {
        return Execute(config, switchName, sourceName, input, executors);
    }

    private static ActionExecutionResult Execute(
        ButtonConfig config,
        string switchName,
        string sourceName,
        KeyEvent? input,
        IReadOnlyDictionary<ActionCategory, IActionExecutor> executorMap)
    {
        var definition = ActionCatalog.Resolve(config);
        if (definition is null)
        {
            var message = ActionCatalog.TryGetRemovedActionInfo(config.ActionId, config.ActionName, out var removed)
                ? removed.Message
                : $"Unknown action: category={config.ActionCategory}, id={config.ActionId}, name={config.ActionName}";
            PluginLogger.Warn("ActionExecutorRegistry", message);
            return ActionExecutionResult.Unsupported(message);
        }

        var parameters = ActionParameterBag.Parse(config.Parameter);
        var context = new ActionExecutionContext(definition, config, switchName, sourceName, input, parameters.Values);

        if (definition.Category == ActionCategory.ToolBox && ReferenceEquals(executorMap, executors))
            return ActionExecutionResult.Unsupported("ToolBox の編集対象を安全に確認できないため実行しません。");

        if (!executorMap.TryGetValue(definition.Category, out var executor))
            return ActionExecutionResult.Unsupported($"No executor registered for {definition.Category}");

        try
        {
            bool logAction = input is null || YMMKeyboardLogger.IsEnabled;
            if (logAction)
                PluginLogger.Info("ActionExecutorRegistry",
                    $"Dispatching {definition.Category}/{definition.Id}; executor={executor.GetType().Name}; switch={switchName}");
            var result = executor.Execute(context);
            result.ExecutorName = executor.GetType().Name;
            result.ExecutionResult = string.IsNullOrWhiteSpace(result.ExecutionResult) ? result.Status.ToString() : result.ExecutionResult;
            result.ExecutionMessage = string.IsNullOrWhiteSpace(result.ExecutionMessage) ? result.Message : result.ExecutionMessage;
            result.LogFilePath = PluginLogger.CurrentLogFilePath;
            if (logAction || !result.Succeeded)
                PluginLogger.Info("ActionExecutorRegistry",
                    $"Executed {definition.Category}/{definition.Id} => {result.Status}; {result.Message}; executor={result.ExecutorName}; executionResult={result.ExecutionResult}; command={result.ResolvedCommandName}; property={result.ResolvedPropertyName}");
            return result;
        }
        catch (Exception ex)
        {
            PluginLogger.Error("ActionExecutorRegistry", $"Execution failed: {definition.Category}/{definition.Id}", ex);
            var result = ActionExecutionResult.Failed(ex.Message, ex, definition.ImplementationKind);
            result.ExecutorName = executor.GetType().Name;
            result.LogFilePath = PluginLogger.CurrentLogFilePath;
            return result;
        }
    }
}
