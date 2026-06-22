namespace YMMKeyboardPlugin.Models;

public sealed class ActionDefinition
{
    public string Id { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public ActionCategory Category { get; init; }
    public string Description { get; init; } = string.Empty;
    public ActionImplementationKind ImplementationKind { get; init; } = ActionImplementationKind.Unsupported;
    public IReadOnlyList<string> LegacyNames { get; init; } = Array.Empty<string>();
    public IReadOnlyList<ActionParameterDefinition> Parameters { get; init; } = Array.Empty<ActionParameterDefinition>();
    public string SupportStatusDisplayName => ImplementationKind switch
    {
        ActionImplementationKind.DirectApi => "直接 API",
        ActionImplementationKind.Command => "確認済み command",
        ActionImplementationKind.Shortcut => "ショートカット",
        ActionImplementationKind.Partial => "部分対応",
        ActionImplementationKind.UnsafeInternal => "内部依存",
        ActionImplementationKind.Unsupported => "未対応",
        _ => ImplementationKind.ToString(),
    };

    public override string ToString() => DisplayName;
}
