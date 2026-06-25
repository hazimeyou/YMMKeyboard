using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public sealed class YmmShortcutExecutor : IShortcutExecutor
{
    public YmmShortcutExecutor()
        : this(new YmmWindowActivator(), new YmmShortcutCommandExecutor())
    {
    }

    public YmmShortcutExecutor(IYmmWindowActivator windowActivator, IShortcutCommandExecutor commandExecutor)
    {
        WindowActivator = windowActivator;
        CommandExecutor = commandExecutor;
    }

    public IYmmWindowActivator WindowActivator { get; }
    public IShortcutCommandExecutor CommandExecutor { get; }

    public ShortcutExecutionResult ExecuteCommand(ShortcutExecutionRequest request)
    {
        var result = CreateBaseResult(request);

        try
        {
            result = EnsureForeground(result, request.RequireForeground);
            if (request.RequireForeground && string.Equals(result.ExecutionResult, nameof(ActionExecutionStatus.Skipped), StringComparison.OrdinalIgnoreCase))
                return result;

            if (string.IsNullOrWhiteSpace(request.RequestedCommandName))
                return Fail(result, "shortcut.command CommandName is empty.");

            var commandResult = CommandExecutor.ExecuteCommand(request);
            result = result with
            {
                Route = "Command",
                RequestedCommandName = commandResult.RequestedCommandName,
                ResolvedCommandName = commandResult.ResolvedCommandName,
                ResolvedDisplayName = commandResult.ResolvedDisplayName,
                ResolvedTextWithShortcut = commandResult.ResolvedTextWithShortcut,
                CommandCandidates = commandResult.CommandCandidates,
                NearCandidates = commandResult.NearCandidates,
                CanExecute = commandResult.CanExecute,
                ExecuteResult = commandResult.ExecuteResult,
                ErrorMessage = commandResult.ErrorMessage,
                TargetWindowTitle = string.IsNullOrWhiteSpace(commandResult.TargetWindowTitle) ? result.TargetWindowTitle : commandResult.TargetWindowTitle,
                TargetProcessName = string.IsNullOrWhiteSpace(commandResult.TargetProcessName) ? result.TargetProcessName : commandResult.TargetProcessName,
                BeforeForegroundWindowTitle = string.IsNullOrWhiteSpace(commandResult.BeforeForegroundWindowTitle) ? result.BeforeForegroundWindowTitle : commandResult.BeforeForegroundWindowTitle,
                AfterForegroundWindowTitle = string.IsNullOrWhiteSpace(commandResult.AfterForegroundWindowTitle) ? result.AfterForegroundWindowTitle : commandResult.AfterForegroundWindowTitle,
                ActivateYmmResult = string.IsNullOrWhiteSpace(commandResult.ActivateYmmResult) ? result.ActivateYmmResult : commandResult.ActivateYmmResult,
                ExecutionResult = commandResult.ExecutionResult,
                ExecutionMessage = commandResult.ExecutionMessage,
                ExceptionType = commandResult.ExceptionType,
                ExceptionMessage = commandResult.ExceptionMessage,
                StackTrace = commandResult.StackTrace,
            };
            Log(result);
            return result;
        }
        catch (Exception ex)
        {
            return Fail(result, ex);
        }
    }

    private ShortcutExecutionResult EnsureForeground(ShortcutExecutionResult result, bool requireForeground)
    {
        if (!WindowActivator.TryEnsureForeground(out var activation))
            activation = activation with { Succeeded = false };

        var updated = result with
        {
            TargetWindowTitle = activation.TargetWindowTitle,
            TargetProcessName = activation.TargetProcessName,
            BeforeForegroundWindowTitle = activation.BeforeForegroundWindowTitle,
            AfterForegroundWindowTitle = activation.AfterForegroundWindowTitle,
            ActivateYmmResult = activation.Message,
        };

        if (requireForeground && !activation.Succeeded)
        {
            var skipped = updated with
            {
                ExecutionResult = nameof(ActionExecutionStatus.Skipped),
                ExecutionMessage = $"YMM4 is not foreground: {activation.Message}",
            };
            Log(skipped);
            return skipped;
        }

        return updated;
    }

    private static ShortcutExecutionResult CreateBaseResult(ShortcutExecutionRequest request)
    {
        return new ShortcutExecutionResult
        {
            ScenarioId = request.ScenarioId,
            ActionId = request.ActionId,
            ShortcutMode = request.Mode,
            RequestedCommandName = request.RequestedCommandName,
            Route = "Command",
            ExecutionMessage = string.Empty,
        };
    }

    private static ShortcutExecutionResult Fail(ShortcutExecutionResult result, string message)
    {
        var failed = result with
        {
            ExecutionResult = nameof(ActionExecutionStatus.Failed),
            ExecutionMessage = message,
        };

        Log(failed);
        return failed;
    }

    private static ShortcutExecutionResult Fail(ShortcutExecutionResult result, Exception ex)
    {
        var failed = result with
        {
            ExecutionResult = nameof(ActionExecutionStatus.Failed),
            ExecutionMessage = ex.Message,
            ExceptionType = ex.GetType().FullName ?? string.Empty,
            ExceptionMessage = ex.Message,
            StackTrace = ex.StackTrace ?? string.Empty,
        };

        Log(failed);
        return failed;
    }

    private static void Log(ShortcutExecutionResult result)
    {
        PluginLogger.Info("YmmShortcutExecutor", result.BuildLogMessage());
    }
}
