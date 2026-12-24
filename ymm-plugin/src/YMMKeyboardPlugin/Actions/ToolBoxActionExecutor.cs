using YMMKeyboardPlugin.Integration.ToolBox;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

internal sealed class ToolBoxActionExecutor(ToolBoxCommandExecutor? probe = null) : IActionExecutor
{
    private bool executing;

    public ActionExecutionResult Execute(ActionExecutionContext context)
    {
        var commandName = string.Equals(context.Definition.Id, "toolbox.command", StringComparison.Ordinal)
            ? context.Parameters.GetValueOrDefault("CommandName", string.Empty)
            : context.Definition.Id;
        if (string.IsNullOrWhiteSpace(commandName))
            return ActionExecutionResult.Unsupported("ToolBox の操作名がありません。");

        // A probe is only supplied via the isolated test registry.
        if (probe is not null)
            return MapResult(commandName, probe.Execute(commandName));

        // Unqualified R1 (catalog-only) and old PoC IDs can be identical.
        // Require an explicit selection from the executable service.
        if (!context.Definition.Id.StartsWith("v3:", StringComparison.Ordinal))
            return ActionExecutionResult.Unsupported("旧割り当てを保持しました。実行するには v3 の操作を選び直してください。");
        commandName = context.Definition.Id[3..];
        var assembly = ToolBoxCommandCatalog.FindCompatibleAssembly();
        if (assembly is null || !YmmInteropHelpers.IsHostProcessForeground())
            return ActionExecutionResult.Unsupported("対応する ToolBox v3 専用サービスまたは前面の YMM4 がありません。");
        if (executing)
            return ActionExecutionResult.Skipped("ToolBox の操作を実行中です。");

        executing = true;
        try
        {
            var generation = KeyboardAction.Generation;
            var commands = new ToolBoxCommandCatalog(() => assembly).GetCommands();
            if (commands.Count(entry => entry.CommandName == commandName) != 1)
                return ActionExecutionResult.Unsupported("ToolBox の操作を一意に確認できません。");

            var executor = new ToolBoxCommandExecutor(() => assembly);
            return MapResult(commandName, executor.Execute(commandName,
                () => CanDispatch(assembly, generation, context.Input)));
        }
        finally
        {
            executing = false;
        }
    }

    private static bool CanDispatch(Assembly assembly, long generation, YMMKeyboardPlugin.Key.KeyEvent? input)
    {
        // Read the same public context provider as the pinned service immediately before invocation.
        // Both panels and the foreground host must agree on the same timeline.
        var instance = assembly.GetType("ToolBox.ViewModel.ToolBoxViewModel", true)!
            .GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)
            ?? throw new MissingMemberException("ToolBoxViewModel.Instance");
        if (instance.GetValue(null) is not { } panel) return false;
        var timeline = assembly.GetType("ToolBox.Commons.IToolBoxContext", true)!
            .GetProperty("Timeline")?.GetValue(panel);
        if (timeline is not YukkuriMovieMaker.Project.Timeline target ||
            !ReferenceEquals(target, KeyboardAction.TimelineInstance) ||
            YmmPreviewSeek.Resolve(Application.Current, target) is null)
            return false;

        return generation == KeyboardAction.Generation &&
            (input is null || (!input.Connection.IsCancellationRequested && input.TimelineGeneration == generation &&
                Environment.TickCount64 - input.ReceivedTicks <= 250)) &&
            ReferenceEquals(assembly, ToolBoxCommandCatalog.FindCompatibleAssembly()) &&
            YmmInteropHelpers.IsHostProcessForeground();
    }

    private static ActionExecutionResult MapResult(string commandName, ToolBoxCommandExecutionResult toolBoxResult)
    {
        var result = toolBoxResult.Status switch
        {
            ToolBoxCommandExecutionStatus.Succeeded => ActionExecutionResult.Success(toolBoxResult.Message, ActionImplementationKind.UnsafeInternal),
            ToolBoxCommandExecutionStatus.PluginUnavailable or ToolBoxCommandExecutionStatus.ContextUnavailable =>
                ActionExecutionResult.Unsupported(toolBoxResult.Message, ActionImplementationKind.UnsafeInternal),
            ToolBoxCommandExecutionStatus.CannotExecute => ActionExecutionResult.Skipped(toolBoxResult.Message),
            _ => ActionExecutionResult.Failed(toolBoxResult.Message, toolBoxResult.Exception, ActionImplementationKind.UnsafeInternal),
        };

        result.RequestedCommandName = commandName;
        result.ResolvedCommandName = toolBoxResult.Succeeded ? commandName : string.Empty;
        result.CanExecute = toolBoxResult.Status switch
        {
            ToolBoxCommandExecutionStatus.Succeeded => true,
            ToolBoxCommandExecutionStatus.CannotExecute => false,
            _ => null,
        };
        return result;
    }
}
