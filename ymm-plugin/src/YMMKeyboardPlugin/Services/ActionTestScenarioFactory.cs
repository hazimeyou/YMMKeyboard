using YMMKeyboardPlugin.Actions;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Services;

public static class ActionTestScenarioFactory
{
    private static readonly HashSet<string> diagnosticsExcludedActionIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "diagnostics.command-list",
        "diagnostics.selected-item-type",
        "diagnostics.selected-item-properties",
        "diagnostics.timeline-position",
        "diagnostics.foreground-state",
        "other.run-full-action-test",
    };

    public static IReadOnlyList<ActionTestScenario> CreateScenarios()
        => CreateScenarios(Array.Empty<string>());

    public static IReadOnlyList<ActionTestScenario> CreateScenarios(
        ActionTestScenarioDisplayMode displayMode,
        IEnumerable<string>? successfulScenarioIds = null)
    {
        var allScenarios = CreateScenarios(Array.Empty<string>());
        var successful = successfulScenarioIds is null
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : successfulScenarioIds.Where(id => !string.IsNullOrWhiteSpace(id)).ToHashSet(StringComparer.OrdinalIgnoreCase);

        return displayMode switch
        {
            ActionTestScenarioDisplayMode.All => allScenarios,
            ActionTestScenarioDisplayMode.SuccessfulOnly => allScenarios.Where(scenario => successful.Contains(scenario.ScenarioId)).ToList(),
            _ => allScenarios.Where(scenario => !successful.Contains(scenario.ScenarioId)).ToList(),
        };
    }

    public static IReadOnlyList<ActionTestScenario> CreateScenarios(IEnumerable<string> excludedScenarioIds)
    {
        var scenarios = new List<ActionTestScenario>();

        AddIfExists(scenarios, "timeline.play");
        AddIfExists(scenarios, "timeline.stop");
        AddIfExists(scenarios, "timeline.seek.plus-frame");
        AddIfExists(scenarios, "timeline.seek.minus-frame");
        AddIfExists(scenarios, "timeline.go-start");
        AddIfExists(scenarios, "timeline.go-end");
        AddIfExists(scenarios, "timeline.zoom-in");
        AddIfExists(scenarios, "timeline.zoom-out");
        AddIfExists(scenarios, "item.copy");
        AddIfExists(scenarios, "item.paste");
        AddIfExists(scenarios, "item.delete");

        AddItemParameterScenarios(scenarios);
        AddShortcutScenarios(scenarios);
        AddIfExists(scenarios, "template.load");
        AddIfExists(scenarios, "other.test-event");
        AddIfExists(scenarios, "timeline.toggle-play");
        AddIfExists(scenarios, "timeline.seek.plus-seconds");
        AddIfExists(scenarios, "timeline.seek.minus-seconds");
        AddIfExists(scenarios, "timeline.next-item");
        AddIfExists(scenarios, "timeline.prev-item");
        AddIfExists(scenarios, "timeline.selection-start");
        AddIfExists(scenarios, "timeline.selection-end");
        AddIfExists(scenarios, "timeline.layer-up");
        AddIfExists(scenarios, "timeline.layer-down");
        AddIfExists(scenarios, "item.duplicate");
        AddIfExists(scenarios, "item.split");
        AddIfExists(scenarios, "item.move-front");
        AddIfExists(scenarios, "item.move-back");
        AddIfExists(scenarios, "item.layer-up");
        AddIfExists(scenarios, "item.layer-down");
        AddIfExists(scenarios, "item.enable-toggle");
        AddIfExists(scenarios, "item.lock-toggle");
        AddIfExists(scenarios, "item.length-extend");
        AddIfExists(scenarios, "item.length-shrink");

        var excluded = excludedScenarioIds is null
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : excludedScenarioIds.Where(id => !string.IsNullOrWhiteSpace(id)).ToHashSet(StringComparer.OrdinalIgnoreCase);

        return scenarios
            .Where(scenario => !diagnosticsExcludedActionIds.Contains(scenario.ActionId))
            .Where(scenario => !excluded.Contains(scenario.ScenarioId))
            .ToList();
    }

    public static HashSet<string> GetSuccessfulScenarioIds(ActionTestRun? latestRun)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (latestRun is null)
            return result;

        foreach (var entry in latestRun.Results)
        {
            if (string.IsNullOrWhiteSpace(entry.ScenarioId))
                continue;

            if (!IsSuccessful(entry))
                continue;

            result.Add(entry.ScenarioId);
        }

        return result;
    }

    public static HashSet<string> GetSuccessfulScenarioIds(IEnumerable<ActionTestRun> runs)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var run in runs)
        {
            foreach (var scenarioId in GetSuccessfulScenarioIds(run))
                result.Add(scenarioId);
        }

        return result;
    }

    private static bool IsSuccessful(ActionTestResultEntry entry)
    {
        return string.Equals(entry.Result, ActionTestResultOutcome.Success.ToString(), StringComparison.OrdinalIgnoreCase)
               || string.Equals(entry.UserResult, ActionTestResultOutcome.Success.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    private static void AddShortcutScenarios(ICollection<ActionTestScenario> scenarios)
    {
        AddScenario(scenarios, "shortcut.send", "shortcut.send.tap.single", "単独キー", new Dictionary<string, string>
        {
            ["Gesture"] = "A",
            ["Mode"] = "Tap",
            ["RequireForeground"] = "false",
        }, "A キーを送信してください。", "テスト開始で A を送信します。", "A キーが送信されます。", "単独キー送信の確認。");

        AddScenario(scenarios, "shortcut.send", "shortcut.send.tap.ctrl", "Ctrl + キー", new Dictionary<string, string>
        {
            ["Gesture"] = "Ctrl+S",
            ["Mode"] = "Tap",
            ["RequireForeground"] = "false",
        }, "Ctrl を押した状態の送信を確認します。", "テスト開始で Ctrl+S を送信します。", "Ctrl+S が送信されます。", "修飾キー付き送信の確認。");

        AddScenario(scenarios, "shortcut.send", "shortcut.send.tap.shift", "Shift + キー", new Dictionary<string, string>
        {
            ["Gesture"] = "Shift+S",
            ["Mode"] = "Tap",
            ["RequireForeground"] = "false",
        }, "Shift を押した状態の送信を確認します。", "テスト開始で Shift+S を送信します。", "Shift+S が送信されます。", "修飾キー付き送信の確認。");

        AddScenario(scenarios, "shortcut.send", "shortcut.send.tap.alt", "Alt + キー", new Dictionary<string, string>
        {
            ["Gesture"] = "Alt+S",
            ["Mode"] = "Tap",
            ["RequireForeground"] = "false",
        }, "Alt を押した状態の送信を確認します。", "テスト開始で Alt+S を送信します。", "Alt+S が送信されます。", "修飾キー付き送信の確認。");

        AddScenario(scenarios, "shortcut.send", "shortcut.send.sequence", "複数キーの順次送信", new Dictionary<string, string>
        {
            ["Gesture"] = "A,Space",
            ["Mode"] = "Sequence",
            ["RequireForeground"] = "false",
        }, "順次送信の動作を確認します。", "テスト開始で A -> Space を順番に送信します。", "A の後に Space が送信されます。", "連続送信の確認。");

        AddScenario(scenarios, "shortcut.send", "shortcut.send.keydown", "KeyDown", new Dictionary<string, string>
        {
            ["Gesture"] = "A",
            ["Mode"] = "Down",
            ["RequireForeground"] = "false",
        }, "KeyDown の送信を確認します。", "テスト開始で A の押下を送信します。", "キー押下のみが送信されます。", "押下イベントの確認。");

        AddScenario(scenarios, "shortcut.send", "shortcut.send.keyup", "KeyUp", new Dictionary<string, string>
        {
            ["Gesture"] = "A",
            ["Mode"] = "Up",
            ["RequireForeground"] = "false",
        }, "KeyUp の送信を確認します。", "テスト開始で A の離上を送信します。", "キー離上のみが送信されます。", "離上イベントの確認。");

        AddScenario(scenarios, "shortcut.command", "shortcut.command.play-toggle", "再生/一時停止", new Dictionary<string, string>
        {
            ["CommandName"] = "再生/一時停止",
            ["RequireForeground"] = "true",
        }, "YMM4 の command binding を直接実行します。", "YMM command の直接実行経路を確認します。", "command 実行が成功すれば成功です。", "command 実行経路の確認用です。");

        AddScenario(scenarios, "shortcut.command", "shortcut.command.copy", "コピー", new Dictionary<string, string>
        {
            ["CommandName"] = "コピー",
            ["RequireForeground"] = "true",
        }, "YMM4 の command binding を直接実行します。", "YMM command の直接実行経路を確認します。", "command 実行が成功すれば成功です。", "command 実行経路の確認用です。");

        AddScenario(scenarios, "shortcut.command", "shortcut.command.paste", "貼り付け", new Dictionary<string, string>
        {
            ["CommandName"] = "貼り付け",
            ["RequireForeground"] = "true",
        }, "YMM4 の command binding を直接実行します。", "YMM command の直接実行経路を確認します。", "command 実行が成功すれば成功です。", "command 実行経路の確認用です。");

        AddIfExists(scenarios, "other.key-a");
        AddIfExists(scenarios, "other.space");
    }

    private static void AddItemParameterScenarios(ICollection<ActionTestScenario> scenarios)
    {
        var parameterNames = new[]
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
        };

        foreach (var parameterName in parameterNames)
        {
            var actionId = "item.parameter.adjust";
            var scenarioId = $"item.parameter.adjust.{parameterName.ToLowerInvariant()}.plus10";
            var parameters = new Dictionary<string, string>
            {
                ["Target"] = "SelectedItems",
                ["ParameterName"] = parameterName,
                ["Operation"] = "Add",
                ["Value"] = "10",
            };

            var preparation = parameterName switch
            {
                "X" or "Y" or "Scale" or "Opacity" or "Rotation" or "Speed" or "Volume" =>
                    "TextItem を 1 つ選択してください。現在値を目視で確認しておくと比較しやすいです。",
                "Layer" or "StartFrame" or "EndFrame" or "Length" =>
                    "対象アイテムを選択し、レイヤーや開始/終了位置を確認してください。",
                _ => "TextItem を 1 つ選択してください。",
            };

            var execution = $"テスト開始で {parameterName} を +10 します。";
            var expected = parameterName switch
            {
                "Scale" => "選択中 TextItem の Zoom が増えれば成功です。",
                "Speed" => "選択中 TextItem の PlaybackRate が増えれば成功です。",
                "StartFrame" => "選択中 TextItem の Frame が 10 増えれば成功です。",
                "EndFrame" => "選択中 TextItem の Length が 10 増えれば成功です。",
                _ => $"選択中 TextItem の {parameterName} が変化すれば成功です。",
            };

            var notes = parameterName switch
            {
                "Scale" => "実体は Zoom です。",
                "Speed" => "実体は PlaybackRate です。",
                "StartFrame" => "実体は Frame です。",
                "EndFrame" => "実体は Length です。EndFrame = Frame + Length として扱います。",
                _ => string.Empty,
            };

            scenarios.Add(new ActionTestScenario
            {
                ScenarioId = scenarioId,
                ActionId = actionId,
                DisplayName = parameterName,
                Category = "ItemParameter",
                ImplementationKind = ActionImplementationKind.Partial,
                CommandStatus = "N/A",
                PreparationText = preparation,
                ExecutionText = execution,
                ExpectedResultText = expected,
                NotesText = notes,
                Parameters = parameters,
            });
        }
    }

    private static void AddIfExists(ICollection<ActionTestScenario> scenarios, string actionId)
    {
        var definition = ActionCatalog.Definitions.FirstOrDefault(def => def.Id == actionId);
        if (definition is null)
            return;

        scenarios.Add(new ActionTestScenario
        {
            ScenarioId = actionId,
            ActionId = definition.Id,
            DisplayName = definition.DisplayName,
            Category = definition.Category.ToString(),
            ImplementationKind = definition.ImplementationKind,
            CommandStatus = GetCommandStatus(definition),
            PreparationText = GetPreparationText(definition),
            ExecutionText = GetExecutionText(definition),
            ExpectedResultText = GetExpectedResultText(definition),
            NotesText = GetNotesText(definition),
        });
    }

    private static void AddScenario(
        ICollection<ActionTestScenario> scenarios,
        string actionId,
        string scenarioId,
        string displayName,
        IReadOnlyDictionary<string, string> parameters,
        string preparationText,
        string executionText,
        string expectedResultText,
        string notesText)
    {
        var definition = ActionCatalog.Definitions.FirstOrDefault(def => def.Id == actionId);
        if (definition is null)
            return;

        scenarios.Add(new ActionTestScenario
        {
            ScenarioId = scenarioId,
            ActionId = actionId,
            DisplayName = displayName,
            Category = definition.Category.ToString(),
            ImplementationKind = definition.ImplementationKind,
            CommandStatus = GetCommandStatus(definition),
            PreparationText = preparationText,
            ExecutionText = executionText,
            ExpectedResultText = expectedResultText,
            NotesText = notesText,
            Parameters = parameters,
        });
    }

    private static string GetCommandStatus(ActionDefinition definition)
    {
        var confirmed = definition.Category switch
        {
            ActionCategory.Timeline => TimelineCommandCatalog.GetConfirmedCommands(definition.Id).Count > 0,
            ActionCategory.Item => ItemCommandCatalog.GetConfirmedCommands(definition.Id).Count > 0,
            _ => false,
        };

        if (confirmed)
            return "Confirmed";

        var fallback = definition.Category switch
        {
            ActionCategory.Timeline => TimelineCommandCatalog.GetFallbackCommands(definition.Id).Count > 0,
            ActionCategory.Item => ItemCommandCatalog.GetFallbackCommands(definition.Id).Count > 0,
            _ => false,
        };

        if (fallback)
            return "Fallback";

        return definition.ImplementationKind is ActionImplementationKind.Command
            ? "Confirmed"
            : "N/A";
    }

    private static string GetPreparationText(ActionDefinition definition)
    {
        return definition.Id switch
        {
            "timeline.play" or "timeline.stop" or "timeline.seek.plus-frame" or "timeline.seek.minus-frame" or "timeline.go-start" or "timeline.go-end" or "timeline.zoom-in" or "timeline.zoom-out" =>
                "タイムライン操作が確認できる状態にしてください。",
            "item.copy" or "item.paste" or "item.delete" =>
                "タイムライン上のアイテムを 1 つ選択してください。",
            "template.load" =>
                "読み込む .ymmt ファイルまたはテンプレート名を準備してください。",
            "other.test-event" =>
                "内部テストメッセージを確認するだけで十分です。",
            "other.key-a" or "other.space" =>
                "YMM4 上でキー入力を確認できる状態にしてください。",
            _ => "必要な状態を整えてください。",
        };
    }

    private static string GetExecutionText(ActionDefinition definition)
    {
        return definition.Id switch
        {
            "template.load" => "テスト開始で YMMT の読み込みを実行します。",
            "other.test-event" => "テスト開始でテストイベントを実行します。",
            _ => $"テスト開始で {definition.DisplayName} を実行します。",
        };
    }

    private static string GetExpectedResultText(ActionDefinition definition)
    {
        return definition.Id switch
        {
            "timeline.play" => "再生が開始されれば成功です。",
            "timeline.stop" => "再生が停止されれば成功です。",
            "timeline.seek.plus-frame" => "再生ヘッドが 1 フレーム進めば成功です。",
            "timeline.seek.minus-frame" => "再生ヘッドが 1 フレーム戻れば成功です。",
            "timeline.go-start" => "タイムラインの先頭へ移動すれば成功です。",
            "timeline.go-end" => "タイムラインの末尾へ移動すれば成功です。",
            "timeline.zoom-in" => "タイムラインが拡大されれば成功です。",
            "timeline.zoom-out" => "タイムラインが縮小されれば成功です。",
            "item.copy" => "エラーなくコピーできれば成功です。",
            "item.paste" => "エラーなく貼り付けできれば成功です。",
            "item.delete" => "選択アイテムが削除されれば成功です。",
            "shortcut.send" => "想定したキー送信が行われれば成功です。",
            "template.load" => "テンプレートが読み込まれれば成功です。",
            "other.test-event" => "テストメッセージが表示されれば成功です。",
            "other.key-a" or "other.space" => "キー入力が送信されれば成功です。",
            _ => "実行結果を確認してください。",
        };
    }

    private static string GetNotesText(ActionDefinition definition)
    {
        return definition.Id switch
        {
            "timeline.toggle-play" => "Partial ですが fallback command を持ちます。",
            "item.duplicate" => "コピー → 貼り付けの fallback です。",
            "item.parameter.adjust" => "ParameterName ごとに別シナリオで確認します。",
            _ => definition.SupportStatusDisplayName,
        };
    }
}
