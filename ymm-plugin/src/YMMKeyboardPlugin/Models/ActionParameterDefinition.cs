namespace YMMKeyboardPlugin.Models;

public sealed class ActionParameterDefinition
{
    public string Name { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public ActionParameterKind Kind { get; init; } = ActionParameterKind.Text;
    public string DefaultValue { get; init; } = string.Empty;
    public bool IsRequired { get; init; }
    public IReadOnlyList<string> Choices { get; init; } = Array.Empty<string>();
}
