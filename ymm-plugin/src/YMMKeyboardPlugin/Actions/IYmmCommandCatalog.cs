namespace YMMKeyboardPlugin.Actions;

public interface IYmmCommandCatalog
{
    IReadOnlyList<YmmCommandInfo> GetAvailableCommands();
    YmmCommandInfo? ResolveByRequestedName(string requestedCommandName);
    YmmCommandInfo? ResolveByShortcutText(string shortcutText);
    IReadOnlyList<string> GetRequestedCandidates(string requestedCommandName);
    IReadOnlyList<string> FindNearCandidates(string requestedCommandName, IReadOnlyList<string> requestedCandidates);
}
