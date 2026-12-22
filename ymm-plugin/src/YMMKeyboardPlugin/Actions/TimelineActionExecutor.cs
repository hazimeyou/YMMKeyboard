using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Models;
using System.Windows;

namespace YMMKeyboardPlugin.Actions;

public sealed class TimelineActionExecutor : IActionExecutor
{
    public static IReadOnlyList<string> GetConfirmedCommandCandidates(string actionId) => TimelineCommandCatalog.GetConfirmedCommands(actionId);

    public static IReadOnlyList<string> GetFallbackCommandCandidates(string actionId) => TimelineCommandCatalog.GetFallbackCommands(actionId);

    public static IReadOnlyList<string> GetCommandCandidates(string actionId) => TimelineCommandCatalog.GetAllCommands(actionId);

    public ActionExecutionResult Execute(ActionExecutionContext context)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null)
            return context.Input is null ? ExecuteOnUiThread(context) : ActionExecutionResult.Skipped("UI unavailable");
        if (dispatcher.HasShutdownStarted) return ActionExecutionResult.Skipped("UI stopping");
        var expected = KeyboardAction.Generation;
        ActionExecutionResult Run() => expected == KeyboardAction.Generation
            ? ExecuteOnUiThread(context)
            : ActionExecutionResult.Skipped("Timeline changed");
        return dispatcher.CheckAccess() ? Run() : dispatcher.Invoke(Run);
    }

    private static ActionExecutionResult ExecuteOnUiThread(ActionExecutionContext context)
    {
        var id = context.Definition.Id;
        if (id is not ("timeline.seek.plus-frame" or "timeline.seek.minus-frame"
            or "timeline.seek.plus-seconds" or "timeline.seek.minus-seconds"
            or "timeline.go-start" or "timeline.go-end"))
            return ExecuteCommandBased(id);

        if (Application.Current?.Dispatcher.CheckAccess() != true)
            return ActionExecutionResult.Skipped("No UI dispatcher for seek");
        var timeline = KeyboardAction.TimelineInstance;
        if (timeline is null || timeline.Length <= 0)
            return ActionExecutionResult.Skipped("No active timeline");
        var raw = context.Config.Parameter;
        int.TryParse(raw, out var legacyFrames);
        var frames = context.Parameters.GetInt("Frames", Math.Max(1, legacyFrames));
        var seconds = context.Parameters.GetDouble("Seconds", 1);
        var delta = SeekDelta(id, frames, seconds, timeline.VideoInfo.FPS);
        if (delta is null)
            return ActionExecutionResult.Skipped("Invalid seek parameter");
        return KeyboardAction.SeekTimeline(timeline, delta.Value);
    }

    internal static int? SeekDelta(string id, int frames, double seconds, double fps)
    {
        var scaled = Math.Round(seconds * fps, MidpointRounding.AwayFromZero);
        int? span = seconds >= 0.1 && fps > 0 && double.IsFinite(scaled) && scaled <= int.MaxValue
            ? Math.Max(1, (int)scaled) : null;
        return id switch
        {
            "timeline.go-start" => int.MinValue,
            "timeline.go-end" => int.MaxValue,
            "timeline.seek.plus-frame" when frames > 0 => frames,
            "timeline.seek.minus-frame" when frames > 0 => -frames,
            "timeline.seek.plus-seconds" => span,
            "timeline.seek.minus-seconds" => -span,
            _ => null,
        };
    }

    private static ActionExecutionResult ExecuteCommandBased(string actionId)
    {
        if (TryExecuteCommand(actionId, out var result))
            return result;

        var unavailable = ActionExecutionResult.Partial($"Timeline command unavailable: {actionId}", ActionImplementationKind.Partial);
        unavailable.ExecutorName = nameof(TimelineActionExecutor);
        unavailable.ExecutionResult = unavailable.Status.ToString();
        unavailable.ExecutionMessage = unavailable.Message;
        unavailable.ResolvedCommandName = string.Join(", ", TimelineCommandCatalog.GetAllCommands(actionId));
        return unavailable;
    }

    private static bool TryExecuteCommand(string actionId, out ActionExecutionResult result)
    {
        var confirmed = TimelineCommandCatalog.GetConfirmedCommands(actionId);
        if (confirmed.Count > 0 && YmmInteropHelpers.TryInvokeMainWindowCommand(confirmed))
        {
            result = ActionExecutionResult.Success(
                $"Timeline confirmed command executed: {string.Join(", ", confirmed)}",
                ActionImplementationKind.Command);
            result.ExecutorName = nameof(TimelineActionExecutor);
            result.ExecutionResult = result.Status.ToString();
            result.ExecutionMessage = result.Message;
            result.ResolvedCommandName = string.Join(", ", confirmed);
            return true;
        }

        var fallback = TimelineCommandCatalog.GetFallbackCommands(actionId);
        if (fallback.Count > 0 && YmmInteropHelpers.TryInvokeMainWindowCommand(fallback))
        {
            result = ActionExecutionResult.Partial(
                $"Timeline fallback command executed: {string.Join(", ", fallback)}",
                ActionImplementationKind.Partial);
            result.ExecutorName = nameof(TimelineActionExecutor);
            result.ExecutionResult = result.Status.ToString();
            result.ExecutionMessage = result.Message;
            result.ResolvedCommandName = string.Join(", ", fallback);
            return true;
        }

        result = ActionExecutionResult.Partial($"Timeline command unavailable: {actionId}", ActionImplementationKind.Partial);
        result.ExecutorName = nameof(TimelineActionExecutor);
        result.ExecutionResult = result.Status.ToString();
        result.ExecutionMessage = result.Message;
        result.ResolvedCommandName = string.Join(", ", TimelineCommandCatalog.GetAllCommands(actionId));
        return false;
    }
}
