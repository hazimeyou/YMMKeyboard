using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Views;

public sealed partial class ActionTestWizardWindow
{
    private void UpdateFilterStateTexts()
    {
        var excludedCount = GetCurrentExcludedSucceededScenarioIds().Count;
        countTextBlock.Text = $"今回の対象: {scenarioItems.Count}件  成功済み除外: {excludedCount}件  全シナリオ: {allScenarioItems.Count}件";
        modeTextBlock.Text = $"表示対象: {GetDisplayModeLabel(displayMode)} / 成功済み除外: {(successExclusionEnabled ? "有効" : "無効")}";

        unsuccessfulOnlyButton.IsEnabled = displayMode != ActionTestScenarioDisplayMode.UnsuccessfulOnly;
        allButton.IsEnabled = displayMode != ActionTestScenarioDisplayMode.All;
        successfulOnlyButton.IsEnabled = displayMode != ActionTestScenarioDisplayMode.SuccessfulOnly;
        resetSuccessExclusionButton.IsEnabled = successExclusionEnabled;
    }

    private void UpdateCurrentRunExclusions()
    {
        run.ExcludedSucceededScenarioIds.Clear();
        if (!successExclusionEnabled || displayMode != ActionTestScenarioDisplayMode.UnsuccessfulOnly)
            return;

        run.ExcludedSucceededScenarioIds.AddRange(historicalSucceededScenarioIds.OrderBy(id => id, StringComparer.OrdinalIgnoreCase));
    }

    private IReadOnlyCollection<string> GetCurrentExcludedSucceededScenarioIds()
    {
        if (!successExclusionEnabled || displayMode != ActionTestScenarioDisplayMode.UnsuccessfulOnly)
            return Array.Empty<string>();

        return historicalSucceededScenarioIds;
    }

    private static string GetDisplayModeLabel(ActionTestScenarioDisplayMode mode)
    {
        return mode switch
        {
            ActionTestScenarioDisplayMode.All => "全件",
            ActionTestScenarioDisplayMode.SuccessfulOnly => "成功済みのみ",
            _ => "未成功のみ",
        };
    }
}
