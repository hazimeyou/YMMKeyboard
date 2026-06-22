namespace YMMKeyboardPlugin.Actions;

public static class TimelineCommandCatalog
{
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> confirmed = new Dictionary<string, IReadOnlyList<string>>
    {
        ["timeline.play"] = new[] { "再生/一時停止" },
        ["timeline.stop"] = new[] { "停止" },
        ["timeline.seek.plus-frame"] = new[] { "次のフレームに移動" },
        ["timeline.seek.minus-frame"] = new[] { "前のフレームに移動" },
        ["timeline.go-start"] = new[] { "動画の先頭に移動" },
        ["timeline.go-end"] = new[] { "動画の末尾に移動" },
        ["timeline.zoom-in"] = new[] { "タイムラインを拡大" },
        ["timeline.zoom-out"] = new[] { "タイムラインを縮小" },
    };

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> fallback = new Dictionary<string, IReadOnlyList<string>>
    {
        ["timeline.play"] = Array.Empty<string>(),
        ["timeline.stop"] = Array.Empty<string>(),
        ["timeline.toggle-play"] = new[] { "再生/一時停止" },
        ["timeline.seek.plus-seconds"] = Array.Empty<string>(),
        ["timeline.seek.minus-seconds"] = Array.Empty<string>(),
        ["timeline.go-start"] = Array.Empty<string>(),
        ["timeline.go-end"] = Array.Empty<string>(),
        ["timeline.next-item"] = new[] { "次の編集点へ移動" },
        ["timeline.prev-item"] = new[] { "前の編集点へ移動" },
        ["timeline.selection-start"] = new[] { "選択中のアイテムの左のアイテムを選択" },
        ["timeline.selection-end"] = new[] { "選択中のアイテムの右のアイテムを選択" },
        ["timeline.zoom-in"] = Array.Empty<string>(),
        ["timeline.zoom-out"] = Array.Empty<string>(),
        ["timeline.layer-up"] = new[] { "上のレイヤーへ移動", "上レイヤーに移動" },
        ["timeline.layer-down"] = new[] { "下のレイヤーへ移動", "下レイヤーに移動" },
    };

    public static IReadOnlyList<string> GetConfirmedCommands(string actionId)
        => confirmed.TryGetValue(actionId, out var commands) ? commands : Array.Empty<string>();

    public static IReadOnlyList<string> GetFallbackCommands(string actionId)
        => fallback.TryGetValue(actionId, out var commands) ? commands : Array.Empty<string>();

    public static IReadOnlyList<string> GetAllCommands(string actionId)
    {
        var list = new List<string>();
        foreach (var command in GetConfirmedCommands(actionId))
            list.Add(command);

        foreach (var command in GetFallbackCommands(actionId))
        {
            if (!list.Contains(command, StringComparer.OrdinalIgnoreCase))
                list.Add(command);
        }

        return list;
    }
}
