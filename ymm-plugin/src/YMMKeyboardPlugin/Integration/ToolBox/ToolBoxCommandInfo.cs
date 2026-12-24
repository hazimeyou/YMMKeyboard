namespace YMMKeyboardPlugin.Integration.ToolBox;

public sealed record ToolBoxCommandInfo(
    string CommandName,
    string DisplayName,
    string GroupName,
    bool IsAvailable)
{
    public string FullDisplayName => string.IsNullOrWhiteSpace(GroupName)
        ? DisplayName
        : $"{GroupName} / {DisplayName}";
}
