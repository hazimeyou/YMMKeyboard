using YMMKeyboardPlugin.Key;
using YMMKeyboardPlugin.Settings;

namespace YMMKeyboardPlugin.Mapping;

/// <summary>
/// Immutable execution request created from persisted mapping settings.
/// </summary>
internal sealed record ActionRequest(
    string Category,
    string ActionId,
    string ActionName,
    string Parameter,
    string SwitchName,
    string SourceName,
    KeyEvent? Input)
{
    public static ActionRequest FromConfig(
        ButtonConfig config,
        string switchName,
        string sourceName,
        KeyEvent? input = null) =>
        new(
            config.ActionCategory ?? string.Empty,
            config.ActionId ?? string.Empty,
            config.ActionName ?? string.Empty,
            config.Parameter ?? string.Empty,
            switchName,
            sourceName,
            input);

    public ButtonConfig ToButtonConfig() => new()
    {
        ActionCategory = Category,
        ActionId = ActionId,
        ActionName = ActionName,
        Parameter = Parameter,
    };
}
