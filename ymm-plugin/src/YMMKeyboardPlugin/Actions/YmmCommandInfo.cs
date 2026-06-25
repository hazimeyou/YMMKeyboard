namespace YMMKeyboardPlugin.Actions;

public sealed class YmmCommandInfo
{
    public string CommandTypeName { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string TextWithShortcut { get; init; } = string.Empty;
    public string RoutedCommandName { get; init; } = string.Empty;
    public string RoutedCommandText { get; init; } = string.Empty;

    public override string ToString() => TextWithShortcut;
}
