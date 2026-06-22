using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public interface IActionExecutor
{
    ActionExecutionResult Execute(ActionExecutionContext context);
}
