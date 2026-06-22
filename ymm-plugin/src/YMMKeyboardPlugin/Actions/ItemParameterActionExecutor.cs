using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public sealed class ItemParameterActionExecutor : IActionExecutor
{
    public static Func<string, IReadOnlyList<object>> TargetResolver { get; set; } = YmmInteropHelpers.GetTargetItems;

    public ActionExecutionResult Execute(ActionExecutionContext context)
    {
        var target = context.Parameters.GetValueOrDefault("Target") ?? "SelectedItems";
        var parameterName = context.Parameters.GetValueOrDefault("ParameterName") ?? string.Empty;
        var operation = context.Parameters.GetValueOrDefault("Operation") ?? "Add";
        var value = context.Parameters.GetDouble("Value", 0);

        if (string.IsNullOrWhiteSpace(parameterName))
            return ActionExecutionResult.Failed("ParameterName is empty.");

        var items = TargetResolver(target);
        if (!YmmInteropHelpers.TryAdjustSelectedItemParameter(items, parameterName, operation, value, out var message))
        {
            PluginLogger.Warn("ItemParameterActionExecutor", $"{parameterName} update failed: {message}");
            var failed = ActionExecutionResult.Partial($"{parameterName} update failed: {message}", ActionImplementationKind.Partial);
            failed.ExecutorName = nameof(ItemParameterActionExecutor);
            failed.ExecutionResult = failed.Status.ToString();
            failed.ExecutionMessage = failed.Message;
            failed.ResolvedPropertyName = parameterName;
            failed.LogFilePath = YMMKeyboardPlugin.Logging.PluginLogger.CurrentLogFilePath;
            return failed;
        }

        var success = ActionExecutionResult.Success($"{parameterName} updated: {message}", ActionImplementationKind.Partial);
        success.ExecutorName = nameof(ItemParameterActionExecutor);
        success.ExecutionResult = success.Status.ToString();
        success.ExecutionMessage = success.Message;
        success.ResolvedPropertyName = parameterName;
        success.LogFilePath = YMMKeyboardPlugin.Logging.PluginLogger.CurrentLogFilePath;
        return success;
    }
}
