using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public sealed class TemplateActionExecutor : IActionExecutor
{
    public ActionExecutionResult Execute(ActionExecutionContext context)
    {
        LoadYmmtCatalogAction.Execute($"{context.SwitchName} ({context.SourceName})", context.Config.Parameter);
        return ActionExecutionResult.Success("YMMT 読み込みを実行しました。", ActionImplementationKind.DirectApi);
    }
}
