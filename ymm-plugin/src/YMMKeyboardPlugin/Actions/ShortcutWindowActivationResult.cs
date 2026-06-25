namespace YMMKeyboardPlugin.Actions;

public sealed record ShortcutWindowActivationResult
{
    public bool Succeeded { get; init; }
    public string TargetWindowTitle { get; init; } = string.Empty;
    public string TargetProcessName { get; init; } = string.Empty;
    public string BeforeForegroundWindowTitle { get; init; } = string.Empty;
    public string AfterForegroundWindowTitle { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
}
