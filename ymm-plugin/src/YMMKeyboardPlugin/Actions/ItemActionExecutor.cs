using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public sealed class ItemActionExecutor : IActionExecutor
{
    public static IReadOnlyList<string> GetConfirmedCommandCandidates(string actionId) => ItemCommandCatalog.GetConfirmedCommands(actionId);

    public static IReadOnlyList<string> GetFallbackCommandCandidates(string actionId) => ItemCommandCatalog.GetFallbackCommands(actionId);

    public static IReadOnlyList<string> GetCommandCandidates(string actionId) => ItemCommandCatalog.GetAllCommands(actionId);

    public ActionExecutionResult Execute(ActionExecutionContext context)
    {
        return context.Definition.Id switch
        {
            "item.delete" => ExecuteCommandBased("item.delete", "選択アイテムを削除"),
            "item.copy" => ExecuteCommandBased("item.copy", "選択アイテムをコピー"),
            "item.paste" => ExecuteCommandBased("item.paste", "選択アイテムを貼り付け"),
            "item.duplicate" => TryDuplicate(),
            "item.split" => ExecuteFallbackCommand("item.split", "選択アイテムを分割"),
            "item.move-front" => ExecuteFallbackCommand("item.move-front", "選択アイテムを前方へ移動"),
            "item.move-back" => ExecuteFallbackCommand("item.move-back", "選択アイテムを後方へ移動"),
            "item.layer-up" => ExecuteFallbackCommand("item.layer-up", "選択アイテムを上のレイヤーへ移動"),
            "item.layer-down" => ExecuteFallbackCommand("item.layer-down", "選択アイテムを下のレイヤーへ移動"),
            "item.enable-toggle" => ExecuteFallbackCommand("item.enable-toggle", "選択アイテムを有効 / 無効切り替え"),
            "item.lock-toggle" => ExecuteFallbackCommand("item.lock-toggle", "選択アイテムをロック / ロック解除"),
            "item.length-extend" => ExecuteFallbackCommand("item.length-extend", "選択アイテムの長さを伸ばす"),
            "item.length-shrink" => ExecuteFallbackCommand("item.length-shrink", "選択アイテムの長さを縮める"),
            _ => ActionExecutionResult.Unsupported($"Unsupported Item action: {context.Definition.Id}"),
        };
    }

    private static ActionExecutionResult TryDuplicate()
    {
        if (!YmmInteropHelpers.TryInvokeMainWindowCommand(new[] { "コピー" }))
            return ActionExecutionResult.Partial("Item duplicate fallback failed at copy step.", ActionImplementationKind.Partial);

        if (YmmInteropHelpers.TryInvokeMainWindowCommand(new[] { "貼り付け" }))
            return ActionExecutionResult.Partial("Item duplicate executed via copy then paste.", ActionImplementationKind.Partial);

        return ActionExecutionResult.Partial("Item duplicate fallback failed at paste step.", ActionImplementationKind.Partial);
    }

    private static ActionExecutionResult ExecuteCommandBased(string actionId, string label)
    {
        if (TryExecuteCommand(actionId, out var result))
            return result;

        return ActionExecutionResult.Partial($"{label} command unavailable.", ActionImplementationKind.Partial);
    }

    private static ActionExecutionResult ExecuteFallbackCommand(string actionId, string label)
    {
        var fallback = ItemCommandCatalog.GetFallbackCommands(actionId);
        if (fallback.Count > 0 && YmmInteropHelpers.TryInvokeMainWindowCommand(fallback))
            return ActionExecutionResult.Partial($"{label} executed via fallback command: {string.Join(", ", fallback)}", ActionImplementationKind.Partial);

        return ActionExecutionResult.Partial($"{label} command unavailable.", ActionImplementationKind.Partial);
    }

    private static bool TryExecuteCommand(string actionId, out ActionExecutionResult result)
    {
        var confirmed = ItemCommandCatalog.GetConfirmedCommands(actionId);
        if (confirmed.Count > 0 && YmmInteropHelpers.TryInvokeMainWindowCommand(confirmed))
        {
            result = ActionExecutionResult.Success(
                $"Item confirmed command executed: {string.Join(", ", confirmed)}",
                ActionImplementationKind.Command);
            return true;
        }

        var fallback = ItemCommandCatalog.GetFallbackCommands(actionId);
        if (fallback.Count > 0 && YmmInteropHelpers.TryInvokeMainWindowCommand(fallback))
        {
            result = ActionExecutionResult.Partial(
                $"Item fallback command executed: {string.Join(", ", fallback)}",
                ActionImplementationKind.Partial);
            return true;
        }

        result = ActionExecutionResult.Partial($"Item command unavailable: {actionId}", ActionImplementationKind.Partial);
        return false;
    }
}
