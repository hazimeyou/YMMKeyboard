using System.Windows.Input;
using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public sealed class YmmCommandExecutor : IYmmCommandExecutor
{
    public YmmCommandExecutor(IYmmCommandCatalog catalog)
    {
        Catalog = catalog;
    }

    public IYmmCommandCatalog Catalog { get; }

    public YmmCommandExecutionResult Execute(string requestedCommandName)
    {
        var trimmedName = requestedCommandName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmedName))
            return Fail(ActionExecutionStatus.Failed, "shortcut.command CommandName is empty.", trimmedName);

        var requestedCandidates = Catalog.GetRequestedCandidates(trimmedName);
        var command = Catalog.ResolveByRequestedName(trimmedName);
        if (command is null)
        {
            var nearCandidates = Catalog.FindNearCandidates(trimmedName, requestedCandidates);
            var message = $"No YMM command matched: {trimmedName}";
            if (nearCandidates.Count > 0)
                message += $"; Near candidates: {string.Join(", ", nearCandidates)}";

            return Fail(ActionExecutionStatus.Failed, message, trimmedName, requestedCandidates, nearCandidates);
        }

        if (!YmmCommandCatalog.TryGetCommandRuntime(out var commandSettingsType, out var commandTypeEnumType, out var defaultInstance))
        {
            return Fail(ActionExecutionStatus.Failed, "YMM command settings unavailable.", trimmedName, requestedCandidates, Array.Empty<string>(), command);
        }

        try
        {
            if (!Enum.IsDefined(commandTypeEnumType!, command.CommandTypeName))
            {
                return Fail(ActionExecutionStatus.Failed, $"YMM command not found: {command.CommandTypeName}", trimmedName, requestedCandidates, Array.Empty<string>(), command);
            }

            var commandTypeValue = Enum.Parse(commandTypeEnumType!, command.CommandTypeName);
            var indexer = YmmCommandCatalog.FindIndexer(commandSettingsType!, commandTypeEnumType!);
            var routedCommand = indexer?.GetValue(defaultInstance, new[] { commandTypeValue }) as ICommand;
            if (routedCommand is null)
            {
                return Fail(ActionExecutionStatus.Failed, $"YMM command not resolved: {command.CommandTypeName}", trimmedName, requestedCandidates, Array.Empty<string>(), command);
            }

            var canExecute = routedCommand is RoutedCommand routedCommandEx
                ? routedCommandEx.CanExecute(null, null)
                : routedCommand.CanExecute(null);

            if (!canExecute)
            {
                return Fail(ActionExecutionStatus.Partial, $"YMM command cannot execute: {command.CommandTypeName}", trimmedName, requestedCandidates, Array.Empty<string>(), command, false);
            }

            if (routedCommand is RoutedCommand routedCommandExec)
                routedCommandExec.Execute(null, null);
            else
                routedCommand.Execute(null);

            PluginLogger.Info("YmmCommandExecutor", $"Executed YMM command: {command.CommandTypeName}");
            return new YmmCommandExecutionResult
            {
                Status = ActionExecutionStatus.Succeeded,
                RequestedCommandName = trimmedName,
                ResolvedCommandTypeName = command.CommandTypeName,
                ResolvedDisplayName = command.DisplayName,
                ResolvedTextWithShortcut = command.TextWithShortcut,
                CommandCandidates = YmmCommandCatalog.FormatCandidate(command),
                CanExecute = true,
                ExecuteResult = "Executed",
                ExecutionMessage = $"Shortcut command executed: {command.DisplayName}",
            };
        }
        catch (Exception ex)
        {
            PluginLogger.Warn("YmmCommandExecutor", $"Execute failed for {command.CommandTypeName}: {ex.Message}");
            return Fail(ActionExecutionStatus.Failed, ex.Message, trimmedName, requestedCandidates, Array.Empty<string>(), command, false, ex);
        }
    }

    private static YmmCommandExecutionResult Fail(
        ActionExecutionStatus status,
        string message,
        string requestedCommandName,
        IReadOnlyList<string>? commandCandidates = null,
        IReadOnlyList<string>? nearCandidates = null,
        YmmCommandInfo? command = null,
        bool? canExecute = null,
        Exception? exception = null)
    {
        return new YmmCommandExecutionResult
        {
            Status = status,
            RequestedCommandName = requestedCommandName,
            ResolvedCommandTypeName = command?.CommandTypeName ?? string.Empty,
            ResolvedDisplayName = command?.DisplayName ?? string.Empty,
            ResolvedTextWithShortcut = command?.TextWithShortcut ?? string.Empty,
            CommandCandidates = command is not null
                ? YmmCommandCatalog.FormatCandidate(command)
                : string.Join(", ", commandCandidates ?? Array.Empty<string>()),
            NearCandidates = string.Join(", ", nearCandidates ?? Array.Empty<string>()),
            CanExecute = canExecute,
            ExecuteResult = status == ActionExecutionStatus.Succeeded ? "Executed" : status.ToString(),
            ExecutionMessage = message,
            ErrorMessage = message,
            ExceptionType = exception?.GetType().FullName ?? string.Empty,
            ExceptionMessage = exception?.Message ?? string.Empty,
            StackTrace = exception?.StackTrace ?? string.Empty,
        };
    }
}
