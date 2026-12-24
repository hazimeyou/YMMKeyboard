using System.Reflection;
using YMMKeyboardPlugin.Logging;

namespace YMMKeyboardPlugin.Integration.ToolBox;

/// <summary>
/// Optional-dependency adapter for the public command service exposed by ToolBoxPlugin.
/// It deliberately avoids a static assembly reference so YMMKeyboard remains loadable without ToolBoxPlugin.
/// </summary>
internal sealed class ToolBoxCommandExecutor
{
    private const string ServiceTypeName = "ToolBox.Commons.ToolBoxCommandService";

    private readonly Func<Assembly?> assemblyResolver;

    internal ToolBoxCommandExecutor(Func<Assembly?> assemblyResolver)
    {
        this.assemblyResolver = assemblyResolver;
    }

    public ToolBoxCommandExecutionResult Execute(string? commandName, Func<bool>? canDispatch = null)
    {
        var requestedName = commandName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(requestedName))
            return Result(ToolBoxCommandExecutionStatus.CommandNotFound, requestedName, "ToolBox CommandName is empty.");

        var assembly = assemblyResolver();
        if (assembly is null)
            return Result(ToolBoxCommandExecutionStatus.PluginUnavailable, requestedName, "ToolBoxPlugin is not loaded.");

        try
        {
            var serviceType = assembly.GetType(ServiceTypeName, throwOnError: false, ignoreCase: false);
            var service = serviceType?.GetProperty("Default", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            var tryExecute = service?.GetType().GetMethod("TryExecute", BindingFlags.Public | BindingFlags.Instance, null, [typeof(string)], null);
            if (canDispatch is not null && !canDispatch())
                return Result(ToolBoxCommandExecutionStatus.ContextUnavailable, requestedName, "ToolBox の編集対象を確認できません。");
            var serviceResult = tryExecute?.Invoke(service, [requestedName]);
            if (serviceResult is null)
                return Result(ToolBoxCommandExecutionStatus.PluginUnavailable, requestedName, "ToolBox public command service is unavailable.");

            var resultType = serviceResult.GetType();
            var statusName = resultType.GetProperty("Status", BindingFlags.Public | BindingFlags.Instance)?.GetValue(serviceResult)?.ToString();
            var message = resultType.GetProperty("Message", BindingFlags.Public | BindingFlags.Instance)?.GetValue(serviceResult) as string
                ?? $"ToolBox command returned {statusName ?? "an unknown status"}: {requestedName}";
            var exception = resultType.GetProperty("Exception", BindingFlags.Public | BindingFlags.Instance)?.GetValue(serviceResult) as Exception;
            return Result(MapStatus(statusName), requestedName, message, exception);
        }
        catch (Exception ex)
        {
            PluginLogger.Error("ToolBoxCommandExecutor", $"ToolBox command execution failed: {requestedName}", ex);
            return Result(ToolBoxCommandExecutionStatus.Failed, requestedName, $"ToolBox command execution failed: {requestedName}; {ex.Message}", ex);
        }
    }

    private static ToolBoxCommandExecutionStatus MapStatus(string? statusName) => statusName switch
    {
        "Success" => ToolBoxCommandExecutionStatus.Succeeded,
        "NotFound" => ToolBoxCommandExecutionStatus.CommandNotFound,
        "CannotExecute" => ToolBoxCommandExecutionStatus.CannotExecute,
        "ContextUnavailable" => ToolBoxCommandExecutionStatus.ContextUnavailable,
        _ => ToolBoxCommandExecutionStatus.Failed,
    };

    private static ToolBoxCommandExecutionResult Result(
        ToolBoxCommandExecutionStatus status,
        string commandName,
        string message,
        Exception? exception = null)
    {
        if (status == ToolBoxCommandExecutionStatus.Succeeded)
            PluginLogger.Info("ToolBoxCommandExecutor", message);
        else
            PluginLogger.Warn("ToolBoxCommandExecutor", message);

        return new(status, commandName, message, exception);
    }
}
