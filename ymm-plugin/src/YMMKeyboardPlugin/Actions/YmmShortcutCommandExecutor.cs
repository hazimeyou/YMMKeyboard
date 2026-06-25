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
}
