namespace YMMKeyboardPlugin.Actions;

public static class ItemCommandCatalog
{
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> confirmed = new Dictionary<string, IReadOnlyList<string>>
    {
        ["item.copy"] = new[] { "コピー" },
        ["item.paste"] = new[] { "貼り付け" },
        ["item.delete"] = new[] { "削除" },
    };

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> fallback = new Dictionary<string, IReadOnlyList<string>>
    {
        ["item.duplicate"] = new[] { "複製" },
        ["item.split"] = new[] { "カーソル位置のアイテムを分割", "カーソル位置で分割" },
        ["item.move-front"] = new[] { "上へ移動", "上へ移動(_W)" },
        ["item.move-back"] = new[] { "下へ移動", "下へ移動(_S)" },
        ["item.layer-up"] = new[] { "上のレイヤーへ移動", "上レイヤーに移動" },
        ["item.layer-down"] = new[] { "下のレイヤーへ移動", "下レイヤーに移動" },
        ["item.enable-toggle"] = new[] { "表示(_V)", "アイテムを表示/非表示" },
        ["item.lock-toggle"] = new[] { "ロック", "ロック解除" },
        ["item.length-extend"] = new[] { "アイテムの長さを変更" },
        ["item.length-shrink"] = new[] { "アイテムの長さを変更" },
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
