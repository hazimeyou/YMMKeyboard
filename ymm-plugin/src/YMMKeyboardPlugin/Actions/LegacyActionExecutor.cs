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
            "other.key-a" => ExecuteTap(0x41, "A"),
            "other.space" => ExecuteTap(0x20, "Space"),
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

    private static ActionExecutionResult ExecuteTap(ushort vk, string name)
    {
        var stroke = new ShortcutKeyStroke(vk, System.Windows.Input.ModifierKeys.None);
        var result = ShortcutActionExecutor.ExecuteTap(stroke);
        if (result.Status == ActionExecutionStatus.Failed)
            return ActionExecutionResult.Failed(result.Message, result.Exception, ActionImplementationKind.Shortcut);

        return result;
    }
}
