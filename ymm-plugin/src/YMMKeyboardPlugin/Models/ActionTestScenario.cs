namespace YMMKeyboardPlugin.Models;

public sealed class ActionTestScenario
{
    public string ScenarioId { get; init; } = string.Empty;
    public string ActionId { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public ActionImplementationKind ImplementationKind { get; init; } = ActionImplementationKind.Unsupported;
    public string CommandStatus { get; init; } = "N/A";
    public string PreparationText { get; init; } = string.Empty;
    public string ExecutionText { get; init; } = string.Empty;
    public string ExpectedResultText { get; init; } = string.Empty;
    public string NotesText { get; init; } = string.Empty;
    public IReadOnlyDictionary<string, string> Parameters { get; init; } = new Dictionary<string, string>();
    public string ParameterSummary => Parameters.Count == 0
        ? "なし"
        : string.Join(", ", Parameters.Select(pair => $"{pair.Key}={pair.Value}"));
}
