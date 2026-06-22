using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public sealed class TimelineActionExecutor : IActionExecutor
{
    public static IReadOnlyList<string> GetConfirmedCommandCandidates(string actionId) => TimelineCommandCatalog.GetConfirmedCommands(actionId);

    public static IReadOnlyList<string> GetFallbackCommandCandidates(string actionId) => TimelineCommandCatalog.GetFallbackCommands(actionId);

    public static IReadOnlyList<string> GetCommandCandidates(string actionId) => TimelineCommandCatalog.GetAllCommands(actionId);

    public ActionExecutionResult Execute(ActionExecutionContext context)
    {
        return context.Definition.Id switch
        {
            "timeline.seek.plus-frame" => SeekFrames(1, context),
            "timeline.seek.minus-frame" => SeekFrames(-1, context),
            "timeline.seek.plus-seconds" => SeekSeconds(1, context),
            "timeline.seek.minus-seconds" => SeekSeconds(-1, context),
            _ => ExecuteCommandBased(context.Definition.Id),
        };
    }

    private static ActionExecutionResult SeekFrames(int directionSign, ActionExecutionContext context)
    {
        var frames = Math.Max(1, context.Parameters.GetInt("Frames", 1));
        var delta = frames * directionSign;

        if (TryExecuteCommand(directionSign >= 0 ? "timeline.seek.plus-frame" : "timeline.seek.minus-frame", out var commandResult))
            return commandResult;

        try
        {
            if (delta >= 0)
                KeyboardAction.PlusSeekFrame(delta);
            else
                KeyboardAction.MinusSeekFrame(Math.Abs(delta));

            return ActionExecutionResult.Success($"Timeline seek executed: {delta} frame(s)", ActionImplementationKind.DirectApi);
        }
        catch (Exception ex)
        {
            PluginLogger.Warn("TimelineActionExecutor", $"Frame seek failed: {delta}; {ex.Message}");
            return ActionExecutionResult.Partial($"Timeline seek failed: {delta}; {ex.Message}", ActionImplementationKind.Partial);
        }
    }

    private static ActionExecutionResult SeekSeconds(int directionSign, ActionExecutionContext context)
    {
        var seconds = Math.Max(0.1, context.Parameters.GetDouble("Seconds", 1));
        if (!YmmInteropHelpers.TryGetTimelineFrameRate(out var fps) || fps <= 0)
            fps = 60;

        var frames = Math.Max(1, (int)Math.Round(seconds * fps, MidpointRounding.AwayFromZero));
        var delta = frames * directionSign;

        if (TryExecuteCommand(directionSign >= 0 ? "timeline.seek.plus-seconds" : "timeline.seek.minus-seconds", out var commandResult))
            return commandResult;

        try
        {
            if (delta >= 0)
                KeyboardAction.PlusSeekFrame(delta);
            else
                KeyboardAction.MinusSeekFrame(Math.Abs(delta));

            return ActionExecutionResult.Success($"Timeline seek executed: {seconds:0.###} second(s) => {delta} frame(s)", ActionImplementationKind.DirectApi);
        }
        catch (Exception ex)
        {
            PluginLogger.Warn("TimelineActionExecutor", $"Second seek failed: {seconds}; {ex.Message}");
            return ActionExecutionResult.Partial($"Timeline seek failed: {seconds:0.###} second(s); {ex.Message}", ActionImplementationKind.Partial);
        }
    }

    private static ActionExecutionResult ExecuteCommandBased(string actionId)
    {
        if (TryExecuteCommand(actionId, out var result))
            return result;

        return ActionExecutionResult.Partial($"Timeline command unavailable: {actionId}", ActionImplementationKind.Partial);
    }

    private static bool TryExecuteCommand(string actionId, out ActionExecutionResult result)
    {
        var confirmed = TimelineCommandCatalog.GetConfirmedCommands(actionId);
        if (confirmed.Count > 0 && YmmInteropHelpers.TryInvokeMainWindowCommand(confirmed))
        {
            result = ActionExecutionResult.Success(
                $"Timeline confirmed command executed: {string.Join(", ", confirmed)}",
                ActionImplementationKind.Command);
            return true;
        }

        var fallback = TimelineCommandCatalog.GetFallbackCommands(actionId);
        if (fallback.Count > 0 && YmmInteropHelpers.TryInvokeMainWindowCommand(fallback))
        {
            result = ActionExecutionResult.Partial(
                $"Timeline fallback command executed: {string.Join(", ", fallback)}",
                ActionImplementationKind.Partial);
            return true;
        }

        result = ActionExecutionResult.Partial($"Timeline command unavailable: {actionId}", ActionImplementationKind.Partial);
        return false;
    }
}
