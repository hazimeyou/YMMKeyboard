using System.IO;
using System.Text.Json;
using YMMKeyboardPlugin.Actions;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Services;
using Xunit;

namespace YMMKeyboardPlugin.Tests;

public sealed class ActionTestWizardTests : IDisposable
{
    private readonly string tempRoot;
    private readonly Func<string> previousResultsResolver;

    public ActionTestWizardTests()
    {
        tempRoot = Path.Combine(Path.GetTempPath(), "YMMKeyboardPlugin.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        previousResultsResolver = ActionTestResultStore.ResultsDirectoryPathResolver;
        ActionTestResultStore.ResultsDirectoryPathResolver = () => tempRoot;
    }

    public void Dispose()
    {
        ActionTestResultStore.ResultsDirectoryPathResolver = previousResultsResolver;

        try
        {
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, recursive: true);
        }
        catch
        {
        }
    }

    [Fact]
    public void Scenarios_are_ordered_for_manual_verification_priority()
    {
        var scenarios = ActionTestScenarioFactory.CreateScenarios();
        var expectedOrder = new[]
        {
            "timeline.play",
            "timeline.stop",
            "timeline.seek.plus-frame",
            "timeline.seek.minus-frame",
            "timeline.go-start",
            "timeline.go-end",
            "timeline.zoom-in",
            "timeline.zoom-out",
            "item.copy",
            "item.paste",
            "item.delete",
            "item.parameter.adjust.x.plus10",
            "item.parameter.adjust.y.plus10",
            "item.parameter.adjust.scale.plus10",
            "item.parameter.adjust.opacity.plus10",
            "item.parameter.adjust.rotation.plus10",
            "item.parameter.adjust.speed.plus10",
            "item.parameter.adjust.layer.plus10",
            "item.parameter.adjust.startframe.plus10",
            "item.parameter.adjust.endframe.plus10",
            "item.parameter.adjust.length.plus10",
            "item.parameter.adjust.volume.plus10",
            "shortcut.send.tap.single",
            "shortcut.send.tap.ctrl",
            "shortcut.send.tap.shift",
            "shortcut.send.tap.alt",
            "shortcut.send.sequence",
            "shortcut.send.keydown",
            "shortcut.send.keyup",
            "shortcut.command.play-toggle",
            "shortcut.command.copy",
            "shortcut.command.paste",
            "other.key-a",
            "other.space",
            "template.load",
            "other.test-event",
            "timeline.toggle-play",
            "timeline.seek.plus-seconds",
            "timeline.seek.minus-seconds",
            "timeline.next-item",
            "timeline.prev-item",
            "timeline.selection-start",
            "timeline.selection-end",
            "timeline.layer-up",
            "timeline.layer-down",
            "item.duplicate",
            "item.split",
            "item.move-front",
            "item.move-back",
            "item.layer-up",
            "item.layer-down",
            "item.enable-toggle",
            "item.lock-toggle",
            "item.length-extend",
            "item.length-shrink",
        };

        Assert.Equal(expectedOrder, scenarios.Select(s => s.ScenarioId));
        Assert.DoesNotContain(scenarios, scenario => scenario.ActionId.StartsWith("diagnostics.", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(scenarios, scenario => scenario.ActionId == "other.run-full-action-test");
    }

    [Fact]
    public void Successful_scenarios_from_history_are_excluded_from_unsuccessful_only_mode()
    {
        var firstRun = new ActionTestRun
        {
            PluginVersion = "1.0.0",
            YmmVersion = "4.5.6",
            StartedAt = DateTimeOffset.Parse("2026-06-25T12:00:00+09:00"),
        };
        firstRun.Results.Add(new ActionTestResultEntry
        {
            ScenarioId = "timeline.play",
            ActionId = "timeline.play",
            DisplayName = "陷蜥ｲ蜃ｽ",
            Category = "Timeline",
            ImplementationKind = ActionImplementationKind.Command.ToString(),
            CommandStatus = "Confirmed",
            Result = ActionTestResultOutcome.Failure.ToString(),
            UserResult = ActionTestResultOutcome.Success.ToString(),
            StartedAt = DateTimeOffset.Now,
            FinishedAt = DateTimeOffset.Now.AddSeconds(1),
        });
        ActionTestResultStore.Save(firstRun);

        var secondRun = new ActionTestRun
        {
            PluginVersion = "1.0.0",
            YmmVersion = "4.5.6",
            StartedAt = DateTimeOffset.Parse("2026-06-25T12:00:01+09:00"),
        };
        secondRun.Results.Add(new ActionTestResultEntry
        {
            ScenarioId = "item.parameter.adjust.scale.plus10",
            ActionId = "item.parameter.adjust",
            DisplayName = "Scale",
            Category = "ItemParameter",
            ImplementationKind = ActionImplementationKind.Partial.ToString(),
            CommandStatus = "N/A",
            Result = ActionTestResultOutcome.Success.ToString(),
            UserResult = ActionTestResultOutcome.Success.ToString(),
            StartedAt = DateTimeOffset.Now,
            FinishedAt = DateTimeOffset.Now.AddSeconds(1),
        });
        secondRun.Results.Add(new ActionTestResultEntry
        {
            ScenarioId = "item.parameter.adjust.y.plus10",
            ActionId = "item.parameter.adjust",
            DisplayName = "Y",
            Category = "ItemParameter",
            ImplementationKind = ActionImplementationKind.Partial.ToString(),
            CommandStatus = "N/A",
            Result = ActionTestResultOutcome.Failure.ToString(),
            UserResult = ActionTestResultOutcome.Failure.ToString(),
            StartedAt = DateTimeOffset.Now,
            FinishedAt = DateTimeOffset.Now.AddSeconds(1),
        });

        ActionTestResultStore.Save(secondRun);
        var history = ActionTestResultStore.LoadAll();
        var excluded = ActionTestScenarioFactory.GetSuccessfulScenarioIds(history);
        var unsuccessfulOnly = ActionTestScenarioFactory.CreateScenarios(ActionTestScenarioDisplayMode.UnsuccessfulOnly, excluded);
        var allScenarios = ActionTestScenarioFactory.CreateScenarios(ActionTestScenarioDisplayMode.All, excluded);
        var successfulOnly = ActionTestScenarioFactory.CreateScenarios(ActionTestScenarioDisplayMode.SuccessfulOnly, excluded);

        Assert.DoesNotContain(unsuccessfulOnly, scenario => scenario.ScenarioId == "timeline.play");
        Assert.Contains(unsuccessfulOnly, scenario => scenario.ScenarioId == "item.parameter.adjust.y.plus10");
        Assert.DoesNotContain(unsuccessfulOnly, scenario => scenario.ScenarioId == "item.parameter.adjust.scale.plus10");
        Assert.Contains(allScenarios, scenario => scenario.ScenarioId == "timeline.play");
        Assert.Contains(successfulOnly, scenario => scenario.ScenarioId == "timeline.play");
        Assert.Contains(successfulOnly, scenario => scenario.ScenarioId == "item.parameter.adjust.scale.plus10");
        Assert.DoesNotContain(successfulOnly, scenario => scenario.ScenarioId == "item.parameter.adjust.y.plus10");
    }

    [Fact]
    public void Item_parameter_scenarios_are_expanded_by_parameter_name()
    {
        var scenarios = ActionTestScenarioFactory.CreateScenarios()
            .Where(scenario => scenario.ActionId == "item.parameter.adjust")
            .ToList();

        Assert.Equal(new[]
        {
            "X",
            "Y",
            "Scale",
            "Opacity",
            "Rotation",
            "Speed",
            "Layer",
            "StartFrame",
            "EndFrame",
            "Length",
            "Volume",
        }, scenarios.Select(scenario => scenario.Parameters["ParameterName"]));

        Assert.All(scenarios, scenario =>
        {
            Assert.Equal("ItemParameter", scenario.Category);
            Assert.Equal(ActionImplementationKind.Partial, scenario.ImplementationKind);
            Assert.Equal("N/A", scenario.CommandStatus);
            Assert.Equal("Target=SelectedItems, ParameterName=" + scenario.Parameters["ParameterName"] + ", Operation=Add, Value=10", scenario.ParameterSummary);
        });
    }

    [Fact]
    public void Shortcut_send_expands_into_multiple_manual_verification_scenarios()
    {
        var scenarios = ActionTestScenarioFactory.CreateScenarios()
            .Where(scenario => scenario.ActionId == "shortcut.send")
            .ToList();

        Assert.Equal(7, scenarios.Count);
        Assert.Contains(scenarios, scenario => scenario.ScenarioId == "shortcut.send.tap.single" && scenario.Parameters["Mode"] == "Tap");
        Assert.Contains(scenarios, scenario => scenario.ScenarioId == "shortcut.send.tap.ctrl" && scenario.Parameters["Gesture"] == "Ctrl+S");
        Assert.Contains(scenarios, scenario => scenario.ScenarioId == "shortcut.send.tap.shift" && scenario.Parameters["Gesture"] == "Shift+S");
        Assert.Contains(scenarios, scenario => scenario.ScenarioId == "shortcut.send.tap.alt" && scenario.Parameters["Gesture"] == "Alt+S");
        Assert.Contains(scenarios, scenario => scenario.ScenarioId == "shortcut.send.sequence" && scenario.Parameters["Mode"] == "Sequence");
        Assert.Contains(scenarios, scenario => scenario.ScenarioId == "shortcut.send.keydown" && scenario.Parameters["Mode"] == "Down");
        Assert.Contains(scenarios, scenario => scenario.ScenarioId == "shortcut.send.keyup" && scenario.Parameters["Mode"] == "Up");
    }

    [Fact]
    public void Shortcut_command_expands_into_multiple_manual_verification_scenarios()
    {
        var scenarios = ActionTestScenarioFactory.CreateScenarios()
            .Where(scenario => scenario.ActionId == "shortcut.command")
            .ToList();

        Assert.Equal(3, scenarios.Count);
        Assert.Contains(scenarios, scenario => scenario.ScenarioId == "shortcut.command.play-toggle" && scenario.Parameters["CommandName"] == "再生/一時停止");
        Assert.Contains(scenarios, scenario => scenario.ScenarioId == "shortcut.command.copy" && scenario.Parameters["CommandName"] == "コピー");
        Assert.Contains(scenarios, scenario => scenario.ScenarioId == "shortcut.command.paste" && scenario.Parameters["CommandName"] == "貼り付け");
    }

    [Fact]
    public void Result_store_saves_scenario_id_action_id_and_user_result()
    {
        var run = ActionTestResultStore.CreateRun("1.2.3", "4.5.6");
        run.ExcludedSucceededScenarioIds.Add("timeline.play");
        run.Results.Add(new ActionTestResultEntry
        {
            ScenarioId = "item.parameter.adjust.x.plus10",
            ActionId = "item.parameter.adjust",
            DisplayName = "X",
            Category = "ItemParameter",
            ImplementationKind = ActionImplementationKind.Partial.ToString(),
            CommandStatus = "N/A",
            Result = ActionTestResultOutcome.Success.ToString(),
            UserResult = ActionTestResultOutcome.Success.ToString(),
            UserMemo = "changed X by +10",
            StartedAt = DateTimeOffset.Parse("2026-06-22T12:00:00+09:00"),
            FinishedAt = DateTimeOffset.Parse("2026-06-22T12:00:05+09:00"),
            ElapsedSeconds = 5,
            ExecutionResult = "Succeeded",
            ExecutionStatus = "Succeeded",
            ExecutionMessage = "X updated",
            ExecutorName = "ItemParameterActionExecutor",
            ResolvedPropertyName = "X",
            BeforeValue = "1",
            AfterValue = "11",
            LogFilePath = "C:/temp/YMMKeyboard.log",
            ParametersJson = """{"Target":"SelectedItems","ParameterName":"X","Operation":"Add","Value":"10"}""",
        });

        var jsonPath = ActionTestResultStore.Save(run);
        var mdPath = Path.ChangeExtension(jsonPath, ".md");

        Assert.True(File.Exists(jsonPath));
        Assert.True(File.Exists(mdPath));

        var saved = JsonSerializer.Deserialize<ActionTestRun>(File.ReadAllText(jsonPath));
        Assert.NotNull(saved);
        Assert.Single(saved!.Results);

        var entry = saved.Results[0];
        Assert.Equal("item.parameter.adjust.x.plus10", entry.ScenarioId);
        Assert.Equal("item.parameter.adjust", entry.ActionId);
        Assert.Equal("changed X by +10", entry.UserMemo);
        Assert.Equal(ActionTestResultOutcome.Success.ToString(), entry.Result);
        Assert.Equal(ActionTestResultOutcome.Success.ToString(), entry.UserResult);
        Assert.Equal("Succeeded", entry.ExecutionResult);
        Assert.Equal("ItemParameterActionExecutor", entry.ExecutorName);
        Assert.Equal("X", entry.ResolvedPropertyName);
        Assert.Contains("timeline.play", saved.ExcludedSucceededScenarioIds);
        Assert.Contains("## 成功済みのため今回除外した項目", File.ReadAllText(mdPath));
    }

    [Theory]
    [InlineData(ActionTestResultOutcome.Success)]
    [InlineData(ActionTestResultOutcome.Failure)]
    [InlineData(ActionTestResultOutcome.Skipped)]
    [InlineData(ActionTestResultOutcome.Unconfirmed)]
    public void Result_store_persists_all_outcomes(ActionTestResultOutcome outcome)
    {
        var run = ActionTestResultStore.CreateRun();
        run.Results.Add(new ActionTestResultEntry
        {
            ScenarioId = $"scenario.{outcome}",
            ActionId = "item.parameter.adjust",
            DisplayName = "X",
            Category = "ItemParameter",
            ImplementationKind = ActionImplementationKind.Partial.ToString(),
            CommandStatus = "N/A",
            Result = outcome.ToString(),
            UserResult = outcome.ToString(),
            UserMemo = $"memo-{outcome}",
            StartedAt = DateTimeOffset.Now,
            FinishedAt = DateTimeOffset.Now.AddSeconds(1),
            ElapsedSeconds = 1,
            ExecutionResult = "Executed",
            ExecutionStatus = "Executed",
            ExecutionMessage = "ok",
            ExecutorName = "ItemParameterActionExecutor",
            LogFilePath = "C:/temp/YMMKeyboard.log",
            ParametersJson = "{}",
        });

        var jsonPath = ActionTestResultStore.Save(run);
        var saved = JsonSerializer.Deserialize<ActionTestRun>(File.ReadAllText(jsonPath));

        Assert.NotNull(saved);
        Assert.Single(saved!.Results);
        Assert.Equal(outcome.ToString(), saved.Results[0].Result);
        Assert.Equal(outcome.ToString(), saved.Results[0].UserResult);
        Assert.Equal($"memo-{outcome}", saved.Results[0].UserMemo);
        Assert.Equal("Executed", saved.Results[0].ExecutionResult);
    }

    [Fact]
    public void Markdown_includes_execution_mismatch_and_failure_sections()
    {
        var run = ActionTestResultStore.CreateRun();
        run.Results.Add(new ActionTestResultEntry
        {
            ScenarioId = "scenario.failure",
            ActionId = "timeline.play",
            DisplayName = "髯ｷﾂ陷･・ｲ陷・ｽｽ",
            Category = "Timeline",
            ImplementationKind = ActionImplementationKind.Command.ToString(),
            CommandStatus = "Confirmed",
            Result = ActionTestResultOutcome.Failure.ToString(),
            UserResult = ActionTestResultOutcome.Failure.ToString(),
            UserMemo = "failed",
            StartedAt = DateTimeOffset.Now,
            FinishedAt = DateTimeOffset.Now.AddSeconds(1),
            ElapsedSeconds = 1,
            ExecutionResult = "Failed",
            ExecutionStatus = "Failed",
            ExecutionMessage = "Timeline command unavailable: timeline.play",
            ExecutorName = "TimelineActionExecutor",
            LogFilePath = "C:/temp/YMMKeyboard.log",
            ParametersJson = "{}",
        });
        run.Results.Add(new ActionTestResultEntry
        {
            ScenarioId = "scenario.manual-fail",
            ActionId = "shortcut.send",
            DisplayName = "A",
            Category = "Shortcut",
            ImplementationKind = ActionImplementationKind.Shortcut.ToString(),
            CommandStatus = "N/A",
            Result = ActionTestResultOutcome.Failure.ToString(),
            UserResult = ActionTestResultOutcome.Failure.ToString(),
            UserMemo = "manual fail",
            StartedAt = DateTimeOffset.Now,
            FinishedAt = DateTimeOffset.Now.AddSeconds(1),
            ElapsedSeconds = 1,
            ExecutionResult = "Succeeded",
            ExecutionStatus = "Succeeded",
            ExecutionMessage = "Shortcut key sent: A",
            ExecutorName = "ShortcutActionExecutor",
            LogFilePath = "C:/temp/YMMKeyboard.log",
            ParametersJson = "{}",
        });

        var jsonPath = ActionTestResultStore.Save(run);
        var mdPath = Path.ChangeExtension(jsonPath, ".md");
        var markdown = File.ReadAllText(mdPath);

        Assert.Contains("## 実行成功だが手動判定は失敗", markdown);
        Assert.Contains("## 失敗項目", markdown);
        Assert.Contains("scenario.failure", markdown);
        Assert.Contains("scenario.manual-fail", markdown);
        Assert.Contains("Timeline command unavailable", markdown);
    }
}


