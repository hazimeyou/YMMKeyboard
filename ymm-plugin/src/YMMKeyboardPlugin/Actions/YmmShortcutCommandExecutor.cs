namespace YMMKeyboardPlugin.Actions;

public sealed class YmmShortcutCommandExecutor : IShortcutCommandExecutor
{
    public YmmShortcutCommandExecutor()
        : this(new YmmCommandCatalog(), null)
    {
    }

    internal YmmShortcutCommandExecutor(IYmmCommandCatalog catalog, IYmmCommandExecutor? executor = null)
    {
        Catalog = catalog;
        Executor = executor ?? new YmmCommandExecutor(catalog);
    }

    public IYmmCommandCatalog Catalog { get; }
    public IYmmCommandExecutor Executor { get; }

    public ShortcutExecutionResult ExecuteCommand(ShortcutExecutionRequest request)
    {
        var commandResult = Executor.Execute(request.RequestedCommandName);
        return new ShortcutExecutionResult
        {
            ScenarioId = request.ScenarioId,
            ActionId = request.ActionId,
            ShortcutMode = request.Mode,
            RequestedCommandName = commandResult.RequestedCommandName,
            ResolvedCommandName = commandResult.ResolvedCommandTypeName,
            ResolvedDisplayName = commandResult.ResolvedDisplayName,
            ResolvedTextWithShortcut = commandResult.ResolvedTextWithShortcut,
            CommandCandidates = commandResult.CommandCandidates,
            NearCandidates = commandResult.NearCandidates,
            CanExecute = commandResult.CanExecute,
            ExecuteResult = commandResult.ExecuteResult,
            ExecutionResult = commandResult.Status.ToString(),
            ExecutionMessage = commandResult.ExecutionMessage,
            ErrorMessage = commandResult.ErrorMessage,
            ExceptionType = commandResult.ExceptionType,
            ExceptionMessage = commandResult.ExceptionMessage,
            StackTrace = commandResult.StackTrace,
            Route = "Command",
        };
    }

    public bool TryExecuteShortcutTap(ShortcutKeyStroke gesture, out string message, out string resolvedCommandName)
    {
        var command = Catalog.ResolveByShortcutText(YmmCommandCatalog.BuildShortcutText(gesture));
        if (command is null)
        {
            message = $"No YMM shortcut command matched: {YmmCommandCatalog.BuildShortcutText(gesture)}";
            resolvedCommandName = string.Empty;
            return false;
        }

        var result = Executor.Execute(command.CommandTypeName);
        message = result.ExecutionMessage;
        resolvedCommandName = result.ResolvedCommandTypeName;
        return result.Status == Models.ActionExecutionStatus.Succeeded;
    }

    public bool TryExecuteShortcutSequence(IEnumerable<ShortcutKeyStroke> gestures, out string message, out string resolvedCommandName)
    {
        var executed = 0;
        var resolvedNames = new List<string>();
        foreach (var gesture in gestures)
        {
            if (!TryExecuteShortcutTap(gesture, out var itemMessage, out var itemName))
            {
                message = executed == 0 ? itemMessage : $"Shortcut command sequence partially executed: {executed}";
                resolvedCommandName = string.Join(", ", resolvedNames);
                return false;
            }

            executed++;
            if (!string.IsNullOrWhiteSpace(itemName))
                resolvedNames.Add(itemName);
        }

        message = executed == 0
            ? "No YMM shortcut command matched."
            : $"Shortcut command sequence executed: {string.Join(", ", resolvedNames)}";
        resolvedCommandName = string.Join(", ", resolvedNames);
        return executed > 0;
    }
}
