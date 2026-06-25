using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Views;

namespace YMMKeyboardPlugin.Actions;

public sealed class LegacyActionExecutor : IActionExecutor
{
    public ActionExecutionResult Execute(ActionExecutionContext context)
    {
        return context.Definition.Id switch
        {
            "other.test-event" => ExecuteTestEvent(context),
            "other.run-full-action-test" => ExecuteFullActionTest(),
            _ => ActionExecutionResult.Unsupported($"Unknown Other action: {context.Definition.Id}"),
        };
    }

    private static ActionExecutionResult ExecuteTestEvent(ActionExecutionContext context)
    {
        TestEvent.Execute($"{context.SwitchName} ({context.SourceName})", context.Config.Parameter);
        return ActionExecutionResult.Success("Test event executed.", ActionImplementationKind.DirectApi);
    }

    private static ActionExecutionResult ExecuteFullActionTest()
    {
        return ActionTestWizardLauncher.Show()
            ? ActionExecutionResult.Success("Opened the full action test wizard.", ActionImplementationKind.DirectApi)
            : ActionExecutionResult.Failed("Failed to open the full action test wizard.");
    }
}
