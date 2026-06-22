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
        {
            var failed = ActionExecutionResult.Partial("Item duplicate fallback failed at copy step.", ActionImplementationKind.Partial);
            failed.ExecutorName = nameof(ItemActionExecutor);
            failed.ExecutionResult = failed.Status.ToString();
            failed.ExecutionMessage = failed.Message;
            failed.ResolvedCommandName = "コピー";
            return failed;
        }

        if (YmmInteropHelpers.TryInvokeMainWindowCommand(new[] { "貼り付け" }))
        {
            var partial = ActionExecutionResult.Partial("Item duplicate executed via copy then paste.", ActionImplementationKind.Partial);
            partial.ExecutorName = nameof(ItemActionExecutor);
            partial.ExecutionResult = partial.Status.ToString();
            partial.ExecutionMessage = partial.Message;
            partial.ResolvedCommandName = "コピー -> 貼り付け";
            return partial;
        }

        var failedPaste = ActionExecutionResult.Partial("Item duplicate fallback failed at paste step.", ActionImplementationKind.Partial);
        failedPaste.ExecutorName = nameof(ItemActionExecutor);
        failedPaste.ExecutionResult = failedPaste.Status.ToString();
        failedPaste.ExecutionMessage = failedPaste.Message;
        failedPaste.ResolvedCommandName = "コピー -> 貼り付け";
        return failedPaste;
    }

    private static ActionExecutionResult ExecuteCommandBased(string actionId, string label)
    {
        if (TryExecuteCommand(actionId, out var result))
            return result;

        var unavailable = ActionExecutionResult.Partial($"{label} command unavailable.", ActionImplementationKind.Partial);
        unavailable.ExecutorName = nameof(ItemActionExecutor);
        unavailable.ExecutionResult = unavailable.Status.ToString();
        unavailable.ExecutionMessage = unavailable.Message;
        unavailable.ResolvedCommandName = string.Join(", ", ItemCommandCatalog.GetAllCommands(actionId));
        return unavailable;
    }

    private static ActionExecutionResult ExecuteFallbackCommand(string actionId, string label)
    {
        var fallback = ItemCommandCatalog.GetFallbackCommands(actionId);
        if (fallback.Count > 0 && YmmInteropHelpers.TryInvokeMainWindowCommand(fallback))
        {
            var partial = ActionExecutionResult.Partial($"{label} executed via fallback command: {string.Join(", ", fallback)}", ActionImplementationKind.Partial);
            partial.ExecutorName = nameof(ItemActionExecutor);
            partial.ExecutionResult = partial.Status.ToString();
            partial.ExecutionMessage = partial.Message;
            partial.ResolvedCommandName = string.Join(", ", fallback);
            return partial;
        }

        var unavailable = ActionExecutionResult.Partial($"{label} command unavailable.", ActionImplementationKind.Partial);
        unavailable.ExecutorName = nameof(ItemActionExecutor);
        unavailable.ExecutionResult = unavailable.Status.ToString();
        unavailable.ExecutionMessage = unavailable.Message;
        unavailable.ResolvedCommandName = string.Join(", ", fallback);
        return unavailable;
    }

    private static bool TryExecuteCommand(string actionId, out ActionExecutionResult result)
    {
        var confirmed = ItemCommandCatalog.GetConfirmedCommands(actionId);
        if (confirmed.Count > 0 && YmmInteropHelpers.TryInvokeMainWindowCommand(confirmed))
        {
            result = ActionExecutionResult.Success(
                $"Item confirmed command executed: {string.Join(", ", confirmed)}",
                ActionImplementationKind.Command);
            result.ExecutorName = nameof(ItemActionExecutor);
            result.ExecutionResult = result.Status.ToString();
            result.ExecutionMessage = result.Message;
            result.ResolvedCommandName = string.Join(", ", confirmed);
            return true;
        }

        var fallback = ItemCommandCatalog.GetFallbackCommands(actionId);
        if (fallback.Count > 0 && YmmInteropHelpers.TryInvokeMainWindowCommand(fallback))
        {
            result = ActionExecutionResult.Partial(
                $"Item fallback command executed: {string.Join(", ", fallback)}",
                ActionImplementationKind.Partial);
            result.ExecutorName = nameof(ItemActionExecutor);
            result.ExecutionResult = result.Status.ToString();
            result.ExecutionMessage = result.Message;
            result.ResolvedCommandName = string.Join(", ", fallback);
            return true;
        }

        result = ActionExecutionResult.Partial($"Item command unavailable: {actionId}", ActionImplementationKind.Partial);
        result.ExecutorName = nameof(ItemActionExecutor);
        result.ExecutionResult = result.Status.ToString();
        result.ExecutionMessage = result.Message;
        result.ResolvedCommandName = string.Join(", ", ItemCommandCatalog.GetAllCommands(actionId));
        return false;
    }
}
