namespace ToolBox.Commons;

public enum ToolBoxCommandStatus
{
    Success,
    NotFound,
    CannotExecute,
    ContextUnavailable,
    Failed,
}

public sealed record CommandCatalogEntry(string CommandName, string DisplayName, string GroupName);

public sealed record ToolBoxCommandResult(ToolBoxCommandStatus Status, string? Message = null, Exception? Exception = null);

public sealed class ToolBoxCommandService
{
    public static ToolBoxCommandService Default { get; } = new();
    public IReadOnlyList<CommandCatalogEntry> Commands { get; set; } = [];
    public Func<string, ToolBoxCommandResult> Execute { get; set; } = commandName =>
        new(ToolBoxCommandStatus.NotFound, $"ToolBox command was not found: {commandName}");

    public IReadOnlyList<CommandCatalogEntry> GetCommands() => Commands;
    public ToolBoxCommandResult TryExecute(string commandName) => Execute(commandName);

    public void Reset()
    {
        Commands = [];
        Execute = commandName => new(ToolBoxCommandStatus.NotFound, $"ToolBox command was not found: {commandName}");
    }
}
