using YMMKeyboardPlugin.Key;
using YMMKeyboardPlugin.Settings;

namespace YMMKeyboardPlugin.Models;

public sealed class ActionExecutionContext
{
    public ActionExecutionContext(
        ActionDefinition definition,
        ButtonConfig config,
        string switchName,
        string sourceName,
        KeyEvent? input,
        IReadOnlyDictionary<string, string> parameters)
    {
        Definition = definition;
        Config = config;
        SwitchName = switchName;
        SourceName = sourceName;
        Input = input;
        Parameters = parameters;
    }

    public ActionDefinition Definition { get; }
    public ButtonConfig Config { get; }
    public string SwitchName { get; }
    public string SourceName { get; }
    public KeyEvent? Input { get; }
    public IReadOnlyDictionary<string, string> Parameters { get; }

    public bool IsUiScope => string.Equals(SourceName, "UIキーボード", StringComparison.OrdinalIgnoreCase);
}
