using YMMKeyboardPlugin.Mapping;
using YMMKeyboardPlugin.Integration.ToolBox;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public static class ActionCatalog
{
    private static readonly IReadOnlyList<ActionDefinition> definitions = BuildDefinitions();
    private static readonly Dictionary<string, ActionDefinition> byKey = definitions.ToDictionary(GetKey, StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, ActionDefinition> byLegacyName = BuildLegacyMap();
    private static readonly IReadOnlyDictionary<string, RemovedActionInfo> removedActions = BuildRemovedActions();

    public static IReadOnlyList<ActionDefinition> Definitions => definitions;

    public static IReadOnlyList<ActionCategory> Categories { get; } = Enum.GetValues<ActionCategory>();

    public static IEnumerable<ActionDefinition> GetDefinitions(ActionCategory category)
    {
        if (category != ActionCategory.ToolBox)
            return definitions.Where(def => def.Category == category);

        if (ToolBoxCommandCatalog.FindCompatibleAssembly() is { } assembly)
            return new ToolBoxCommandCatalog(() => assembly).GetCommands().Select(entry => new ActionDefinition
            {
                Category = category, Id = "v3:" + entry.CommandName,
                DisplayName = "[v3] " + entry.FullDisplayName,
                Description = "ToolBox v3 の専用サービスを使用します。",
                ImplementationKind = ActionImplementationKind.UnsafeInternal,
            });

        return ToolBoxBridge.ReadCatalog().Entries.Select(entry => new ActionDefinition
        {
            Category = category, Id = entry.Id,
            DisplayName = $"{entry.Group} / {entry.DisplayName}",
            Description = "割り当ての保存のみ。編集対象を保証できるまで実行は無効です。",
        });
    }

    public static ActionDefinition? Find(ActionCategory category, string? actionId)
    {
        if (string.IsNullOrWhiteSpace(actionId))
            return null;

        byKey.TryGetValue(GetKey(category, actionId), out var definition);
        return definition;
    }

    public static ActionDefinition? FindByLegacyName(string? actionName)
    {
        if (string.IsNullOrWhiteSpace(actionName))
            return null;

        return byLegacyName.TryGetValue(actionName.Trim(), out var definition)
            ? definition
            : null;
    }

    public static ActionDefinition? Resolve(YMMKeyboardPlugin.Settings.ButtonConfig config)
    {
        var category = ParseCategory(config.ActionCategory);
        // Never match a missing provider command against a legacy display name.
        if (category == ActionCategory.ToolBox)
            return new ActionDefinition
            {
                Category = category, Id = config.ActionId ?? string.Empty,
                DisplayName = string.IsNullOrWhiteSpace(config.ActionName) ? config.ActionId ?? "" : config.ActionName,
                Description = "保存済み ToolBox 操作。専用サービスと編集対象を確認できる場合のみ実行します。",
            };
        var definition = Find(category, config.ActionId);
        if (definition is not null)
            return definition;

        definition = FindByLegacyName(config.ActionName);
        if (definition is not null)
            return definition;

        return FindByLegacyName(MappingConverter.NormalizeActionName(config.ActionName));
    }

    public static bool IsRemovedAction(string? actionId, string? actionName)
        => TryGetRemovedActionInfo(actionId, actionName, out _);

    public static bool TryGetRemovedActionInfo(string? actionId, string? actionName, out RemovedActionInfo info)
    {
        foreach (var key in EnumerateRemovedActionKeys(actionId, actionName))
        {
            if (removedActions.TryGetValue(key, out info))
                return true;
        }

        info = RemovedActionInfo.Empty;
        return false;
    }

    public static string GetRemovedActionDisplayName(string? actionId, string? actionName)
    {
        return TryGetRemovedActionInfo(actionId, actionName, out var info)
            ? $"{info.DisplayName} (削除済み)"
            : actionName?.Trim() ?? string.Empty;
    }

    public static string GetKey(ActionDefinition definition) => GetKey(definition.Category, definition.Id);

    public static string GetKey(ActionCategory category, string actionId) => $"{category}:{actionId}";

    public static string GetDisplayCategoryName(ActionCategory category)
    {
        return category switch
        {
            ActionCategory.Timeline => "タイムライン",
            ActionCategory.Item => "アイテム",
            ActionCategory.ItemParameter => "アイテムパラメーター",
            ActionCategory.Shortcut => "ショートカットキー",
            ActionCategory.Template => "テンプレート",
            ActionCategory.Diagnostics => "その他/診断",
            ActionCategory.Other => "その他",
            ActionCategory.ToolBox => "ToolBox",
            _ => category.ToString(),
        };
    }

    public static string GetDisplayCategoryName(string? category)
        => GetDisplayCategoryName(ParseCategory(category));

    public static ActionCategory ParseCategory(string? category)
    {
        if (string.IsNullOrWhiteSpace(category))
            return ActionCategory.Other;

        if (category.Trim() == "ToolBox（割り当てのみ）")
            return ActionCategory.ToolBox;

        foreach (var candidate in Enum.GetValues<ActionCategory>())
        {
            if (string.Equals(GetDisplayCategoryName(candidate), category.Trim(), StringComparison.OrdinalIgnoreCase))
                return candidate;
        }

        return Enum.TryParse<ActionCategory>(category, ignoreCase: true, out var parsed)
            ? parsed
            : ActionCategory.Other;
    }

    private static Dictionary<string, ActionDefinition> BuildLegacyMap()
    {
        var map = new Dictionary<string, ActionDefinition>(StringComparer.OrdinalIgnoreCase);
        foreach (var definition in definitions)
        {
            map[definition.DisplayName] = definition;
            foreach (var legacy in definition.LegacyNames)
                map[legacy] = definition;
        }

        return map;
    }

    private static IReadOnlyList<ActionDefinition> BuildDefinitions()
    {
        var list = new List<ActionDefinition>();

        list.Add(CreateTimelineAction(
            "timeline.seek.plus-frame",
            "1フレーム進む",
            "現在のタイムライン位置を 1 フレーム進めます。",
            ActionImplementationKind.Command,
            new ActionParameterDefinition
            {
                Name = "Frames",
                DisplayName = "フレーム数",
                Description = "進めるフレーム数。",
                Kind = ActionParameterKind.Integer,
                DefaultValue = "1",
            },
            "シークバーを進める",
            "PlusSeekFrame"));

        list.Add(CreateTimelineAction(
            "timeline.seek.minus-frame",
            "1フレーム戻る",
            "現在のタイムライン位置を 1 フレーム戻します。",
            ActionImplementationKind.Command,
            new ActionParameterDefinition
            {
                Name = "Frames",
                DisplayName = "フレーム数",
                Description = "戻すフレーム数。",
                Kind = ActionParameterKind.Integer,
                DefaultValue = "1",
            },
            "シークバーを戻す",
            "MinusSeekFrame"));

        list.Add(CreateTimelineAction(
            "timeline.seek.plus-seconds",
            "指定秒数進む",
            "現在のタイムライン位置を指定秒数進めます。",
            ActionImplementationKind.Partial,
            new ActionParameterDefinition
            {
                Name = "Seconds",
                DisplayName = "秒数",
                Description = "進める秒数。",
                Kind = ActionParameterKind.Decimal,
                DefaultValue = "1",
            }));

        list.Add(CreateTimelineAction(
            "timeline.seek.minus-seconds",
            "指定秒数戻る",
            "現在のタイムライン位置を指定秒数戻します。",
            ActionImplementationKind.Partial,
            new ActionParameterDefinition
            {
                Name = "Seconds",
                DisplayName = "秒数",
                Description = "戻す秒数。",
                Kind = ActionParameterKind.Decimal,
                DefaultValue = "1",
            }));

        list.Add(CreateTimelineAction("timeline.play", "再生", "タイムラインの再生を開始します。", ActionImplementationKind.Command, legacyNames: new[] { "Play" }));
        list.Add(CreateTimelineAction("timeline.stop", "停止", "タイムラインの再生を停止します。", ActionImplementationKind.Command));
        list.Add(CreateTimelineAction("timeline.toggle-play", "再生/一時停止", "再生と一時停止を切り替えます。", ActionImplementationKind.Partial, legacyNames: new[] { "再生トグル", "TogglePlay" }));
        list.Add(CreateTimelineAction("timeline.go-start", "先頭へ移動", "タイムラインを先頭へ移動します。", ActionImplementationKind.Command));
        list.Add(CreateTimelineAction("timeline.go-end", "末尾へ移動", "タイムラインを末尾へ移動します。", ActionImplementationKind.Command));
        list.Add(CreateTimelineAction("timeline.next-item", "次のアイテムへ移動", "次のアイテムへ移動します。", ActionImplementationKind.Partial));
        list.Add(CreateTimelineAction("timeline.prev-item", "前のアイテムへ移動", "前のアイテムへ移動します。", ActionImplementationKind.Partial));
        list.Add(CreateTimelineAction("timeline.selection-start", "選択アイテムの開始位置へ移動", "選択アイテムの開始位置へ移動します。", ActionImplementationKind.Partial));
        list.Add(CreateTimelineAction("timeline.selection-end", "選択アイテムの終了位置へ移動", "選択アイテムの終了位置へ移動します。", ActionImplementationKind.Partial));
        list.Add(CreateTimelineAction("timeline.zoom-in", "タイムライン拡大", "タイムラインを拡大します。", ActionImplementationKind.Command));
        list.Add(CreateTimelineAction("timeline.zoom-out", "タイムライン縮小", "タイムラインを縮小します。", ActionImplementationKind.Command));
        list.Add(CreateTimelineAction("timeline.layer-up", "レイヤー上へ移動", "選択中のレイヤーを 1 つ上へ移動します。", ActionImplementationKind.Partial));
        list.Add(CreateTimelineAction("timeline.layer-down", "レイヤー下へ移動", "選択中のレイヤーを 1 つ下へ移動します。", ActionImplementationKind.Partial));

        list.Add(CreateItemAction("item.delete", "削除", "選択中のアイテムを削除します。", ActionImplementationKind.Command));
        list.Add(CreateItemAction("item.duplicate", "複製", "選択中のアイテムを複製します。", ActionImplementationKind.Partial));
        list.Add(CreateItemAction("item.copy", "コピー", "選択中のアイテムをコピーします。", ActionImplementationKind.Command));
        list.Add(CreateItemAction("item.paste", "貼り付け", "クリップボードのアイテムを貼り付けます。", ActionImplementationKind.Command));
        list.Add(CreateItemAction("item.split", "分割", "選択中のアイテムを分割します。", ActionImplementationKind.Partial));
        list.Add(CreateItemAction("item.move-front", "前方へ移動", "選択中のアイテムを前方へ移動します。", ActionImplementationKind.Partial));
        list.Add(CreateItemAction("item.move-back", "後方へ移動", "選択中のアイテムを後方へ移動します。", ActionImplementationKind.Partial));
        list.Add(CreateItemAction("item.layer-up", "上のレイヤーへ移動", "選択中のアイテムを上のレイヤーへ移動します。", ActionImplementationKind.Partial));
        list.Add(CreateItemAction("item.layer-down", "下のレイヤーへ移動", "選択中のアイテムを下のレイヤーへ移動します。", ActionImplementationKind.Partial));
        list.Add(CreateItemAction("item.enable-toggle", "有効 / 無効切り替え", "選択中のアイテムの有効 / 無効を切り替えます。", ActionImplementationKind.Partial));
        list.Add(CreateItemAction("item.lock-toggle", "ロック / ロック解除", "選択中のアイテムのロックを切り替えます。", ActionImplementationKind.Partial));
        list.Add(CreateItemAction("item.length-extend", "長さを伸ばす", "選択中のアイテムの長さを伸ばします。", ActionImplementationKind.Partial));
        list.Add(CreateItemAction("item.length-shrink", "長さを縮める", "選択中のアイテムの長さを縮めます。", ActionImplementationKind.Partial));

        list.Add(new ActionDefinition
        {
            Id = "item.parameter.adjust",
            DisplayName = "アイテムパラメーターを調整",
            Category = ActionCategory.ItemParameter,
            Description = "選択中のアイテムの数値パラメーターを調整します。",
            ImplementationKind = ActionImplementationKind.Partial,
            Parameters = new[]
            {
                new ActionParameterDefinition
                {
                    Name = "Target",
                    DisplayName = "対象",
                    Description = "SelectedItems または ActiveItem を指定します。",
                    Kind = ActionParameterKind.Choice,
                    DefaultValue = "SelectedItems",
                    Choices = new[] { "SelectedItems", "ActiveItem" },
                    IsRequired = true,
                },
                new ActionParameterDefinition
                {
                    Name = "ParameterName",
                    DisplayName = "パラメーター名",
                    Description = "X / Y / Scale / Opacity / Rotation / Volume / Speed / Layer / StartFrame / EndFrame / Length など。",
                    Kind = ActionParameterKind.Choice,
                    DefaultValue = "X",
                    Choices = new[] { "X", "Y", "Scale", "Opacity", "Rotation", "Volume", "Speed", "Layer", "StartFrame", "EndFrame", "Length" },
                    IsRequired = true,
                },
                new ActionParameterDefinition
                {
                    Name = "Operation",
                    DisplayName = "操作",
                    Description = "Add / Subtract / Set を指定します。",
                    Kind = ActionParameterKind.Choice,
                    DefaultValue = "Add",
                    Choices = new[] { "Add", "Subtract", "Set" },
                    IsRequired = true,
                },
                new ActionParameterDefinition
                {
                    Name = "Value",
                    DisplayName = "値",
                    Description = "増減または設定する値です。",
                    Kind = ActionParameterKind.Decimal,
                    DefaultValue = "1",
                    IsRequired = true,
                },
            },
        });

        list.Add(new ActionDefinition
        {
            Id = "template.load",
            DisplayName = "YMMT読み込み",
            Category = ActionCategory.Template,
            Description = ".ymmt を読み込むか、テンプレートをタイムラインへ適用します。",
            ImplementationKind = ActionImplementationKind.DirectApi,
            LegacyNames = new[] { "ymmt読み込み", "LoadYmmtCatalog" },
            Parameters = new[]
            {
                new ActionParameterDefinition
                {
                    Name = "TemplateName",
                    DisplayName = "テンプレート名",
                    Description = "テンプレート名または .ymmt のパスです。",
                    Kind = ActionParameterKind.Text,
                },
                new ActionParameterDefinition
                {
                    Name = "ApplyToTimeline",
                    DisplayName = "タイムラインへ適用",
                    Description = "読み込んだアイテムをタイムラインへ配置します。",
                    Kind = ActionParameterKind.Boolean,
                    DefaultValue = "true",
                },
                new ActionParameterDefinition
                {
                    Name = "Layer",
                    DisplayName = "レイヤー",
                    Description = "配置先のレイヤーです。",
                    Kind = ActionParameterKind.Integer,
                    DefaultValue = "1",
                },
            },
        });

        list.Add(new ActionDefinition
        {
            Id = "diagnostics.command-list",
            DisplayName = "YMM command 一覧ログ出力",
            Category = ActionCategory.Diagnostics,
            Description = "YMM4 の command binding 名をログへ出力します。",
            ImplementationKind = ActionImplementationKind.DirectApi,
        });

        list.Add(new ActionDefinition
        {
            Id = "diagnostics.selected-item-type",
            DisplayName = "選択アイテム型名ログ出力",
            Category = ActionCategory.Diagnostics,
            Description = "選択中アイテムの型名をログへ出力します。",
            ImplementationKind = ActionImplementationKind.DirectApi,
        });

        list.Add(new ActionDefinition
        {
            Id = "diagnostics.selected-item-properties",
            DisplayName = "選択アイテム public property 一覧ログ出力",
            Category = ActionCategory.Diagnostics,
            Description = "選択中アイテムの public property をログへ出力します。",
            ImplementationKind = ActionImplementationKind.DirectApi,
        });

        list.Add(new ActionDefinition
        {
            Id = "diagnostics.timeline-position",
            DisplayName = "現在のタイムライン位置ログ出力",
            Category = ActionCategory.Diagnostics,
            Description = "現在のタイムライン位置をログへ出力します。",
            ImplementationKind = ActionImplementationKind.DirectApi,
        });

        list.Add(new ActionDefinition
        {
            Id = "diagnostics.foreground-state",
            DisplayName = "YMM4 前面状態ログ出力",
            Category = ActionCategory.Diagnostics,
            Description = "YMM4 が前面かどうかをログへ出力します。",
            ImplementationKind = ActionImplementationKind.DirectApi,
        });

        list.Add(new ActionDefinition
        {
            Id = "other.test-event",
            DisplayName = "テストイベント",
            Category = ActionCategory.Other,
            Description = "内部のテストメッセージを表示します。",
            ImplementationKind = ActionImplementationKind.DirectApi,
            LegacyNames = new[] { "TestEvent", "テスト本番削除" },
        });

        list.Add(new ActionDefinition
        {
            Id = "other.run-full-action-test",
            DisplayName = "総合動作検証ウィザード",
            Category = ActionCategory.Other,
            Description = "実機確認用の総合動作検証ウィザードを開きます。",
            ImplementationKind = ActionImplementationKind.DirectApi,
            LegacyNames = new[] { "RunFullActionTest", "総合動作検証" },
        });

        list.Add(new ActionDefinition
        {
            Id = "shortcut.command",
            DisplayName = "YMM command を実行",
            Category = ActionCategory.Shortcut,
            Description = "YMM4 の command binding を直接実行します。",
            ImplementationKind = ActionImplementationKind.Command,
            Parameters = new[]
            {
                new ActionParameterDefinition
                {
                    Name = "CommandName",
                    DisplayName = "Command 名",
                    Description = "再生/一時停止、コピー、貼り付け、削除などを指定します。",
                    Kind = ActionParameterKind.Text,
                    DefaultValue = string.Empty,
                    IsRequired = true,
                },
                new ActionParameterDefinition
                {
                    Name = "RequireForeground",
                    DisplayName = "YMM4 を前面化",
                    Description = "前面化できない場合は失敗にします。",
                    Kind = ActionParameterKind.Boolean,
                    DefaultValue = "true",
                },
            },
        });

        return list;
    }

    private static ActionDefinition CreateTimelineAction(
        string id,
        string displayName,
        string description,
        ActionImplementationKind implementationKind,
        ActionParameterDefinition? parameter = null,
        params string[] legacyNames)
    {
        return CreateAction(
            id,
            displayName,
            ActionCategory.Timeline,
            description,
            implementationKind,
            parameter is null ? Array.Empty<ActionParameterDefinition>() : new[] { parameter },
            legacyNames);
    }

    private static ActionDefinition CreateItemAction(
        string id,
        string displayName,
        string description,
        ActionImplementationKind implementationKind,
        params string[] legacyNames)
    {
        return CreateAction(
            id,
            displayName,
            ActionCategory.Item,
            description,
            implementationKind,
            Array.Empty<ActionParameterDefinition>(),
            legacyNames);
    }

    private static ActionDefinition CreateAction(
        string id,
        string displayName,
        ActionCategory category,
        string description,
        ActionImplementationKind implementationKind,
        IReadOnlyList<ActionParameterDefinition> parameters,
        IReadOnlyList<string> legacyNames)
    {
        return new ActionDefinition
        {
            Id = id,
            DisplayName = displayName,
            Category = category,
            Description = description,
            ImplementationKind = implementationKind,
            Parameters = parameters,
            LegacyNames = legacyNames,
        };
    }

    private static IReadOnlyDictionary<string, RemovedActionInfo> BuildRemovedActions()
    {
        var map = new Dictionary<string, RemovedActionInfo>(StringComparer.OrdinalIgnoreCase);
        AddRemovedAction(map, "shortcut.send", "ショートカットキーを送信", new[] { "shortcut.send", "ショートカットキーを送信" });
        AddRemovedAction(map, "other.key-a", "A", new[] { "other.key-a", "A" });
        AddRemovedAction(map, "other.space", "Space", new[] { "other.space", "Space" });
        return map;
    }

    private static void AddRemovedAction(
        IDictionary<string, RemovedActionInfo> map,
        string id,
        string displayName,
        IEnumerable<string> keys)
    {
        var info = new RemovedActionInfo(
            id,
            displayName,
            $"{id} was removed. Use shortcut.command or dedicated action instead.");

        foreach (var key in keys.Where(key => !string.IsNullOrWhiteSpace(key)))
            map[key] = info;
    }

    private static IEnumerable<string> EnumerateRemovedActionKeys(string? actionId, string? actionName)
    {
        if (!string.IsNullOrWhiteSpace(actionId))
            yield return actionId.Trim();

        if (string.IsNullOrWhiteSpace(actionName))
            yield break;

        var trimmed = actionName.Trim();
        yield return trimmed;

        var normalized = MappingConverter.NormalizeActionName(trimmed);
        if (!string.Equals(normalized, trimmed, StringComparison.OrdinalIgnoreCase))
            yield return normalized;
    }

    public readonly record struct RemovedActionInfo(string Id, string DisplayName, string Message)
    {
        public static RemovedActionInfo Empty => new(string.Empty, string.Empty, string.Empty);
    }
}
