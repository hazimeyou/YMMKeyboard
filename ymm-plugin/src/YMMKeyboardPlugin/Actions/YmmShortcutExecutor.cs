using System.Windows.Input;
using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public sealed class YmmShortcutExecutor : IShortcutExecutor
{
    private const int SequenceDelayMilliseconds = ShortcutExecutionPlanner.SequenceDelayMilliseconds;

    public YmmShortcutExecutor()
        : this(new YmmWindowActivator(), new WindowsShortcutSender(), new YmmShortcutCommandExecutor())
    {
    }

    public YmmShortcutExecutor(IYmmWindowActivator windowActivator, IShortcutSender shortcutSender, IShortcutCommandExecutor commandExecutor)
    {
        WindowActivator = windowActivator;
        ShortcutSender = shortcutSender;
        CommandExecutor = commandExecutor;
    }

    public IYmmWindowActivator WindowActivator { get; }
    public IShortcutSender ShortcutSender { get; }
    public IShortcutCommandExecutor CommandExecutor { get; }

    public ShortcutExecutionResult ExecuteTap(ShortcutExecutionRequest request)
    {
        var stroke = request.Gestures.FirstOrDefault();
        var result = CreateBaseResult(request, stroke, "Tap");

        try
        {
            result = EnsureForeground(result, request.RequireForeground);
            if (request.RequireForeground && string.Equals(result.ExecutionResult, nameof(ActionExecutionStatus.Skipped), StringComparison.OrdinalIgnoreCase))
                return result;

            if (TryExecuteCommand(stroke, ref result))
                return result;

            var plan = ShortcutExecutionPlanner.BuildTapPlan(stroke);
            if (!SendTap(stroke))
                return Fail(result, ShortcutSender.LastFailureDetail ?? "Shortcut key send failed.");

            result = result with
            {
                Route = "SendInput",
                Steps = plan,
                SendInputRequestedCount = plan.Count,
                SendInputActualCount = plan.Count,
                ExecutionResult = nameof(ActionExecutionStatus.Succeeded),
                ExecutionMessage = BuildTapMessage(stroke),
            };
            Log(result);
            return result;
        }
        catch (Exception ex)
        {
            return Fail(result, ex);
        }
    }

    public ShortcutExecutionResult ExecuteCommand(ShortcutExecutionRequest request)
    {
        var result = CreateCommandBaseResult(request);
        try
        {
            result = EnsureForeground(result, request.RequireForeground);
            if (request.RequireForeground && string.Equals(result.ExecutionResult, nameof(ActionExecutionStatus.Skipped), StringComparison.OrdinalIgnoreCase))
                return result;

            if (string.IsNullOrWhiteSpace(request.RequestedCommandName))
                return Fail(result, "shortcut.command CommandName is empty.");

            var commandResult = CommandExecutor.ExecuteCommand(request);
            result = result with
            {
                Route = "Command",
                RequestedCommandName = commandResult.RequestedCommandName,
                ResolvedCommandName = commandResult.ResolvedCommandName,
                CommandCandidates = commandResult.CommandCandidates,
                CanExecute = commandResult.CanExecute,
                ExecuteResult = commandResult.ExecuteResult,
                ErrorMessage = commandResult.ErrorMessage,
                TargetWindowTitle = commandResult.TargetWindowTitle,
                TargetProcessName = commandResult.TargetProcessName,
                BeforeForegroundWindowTitle = commandResult.BeforeForegroundWindowTitle,
                AfterForegroundWindowTitle = commandResult.AfterForegroundWindowTitle,
                ActivateYmmResult = commandResult.ActivateYmmResult,
                ExecutionResult = commandResult.ExecutionResult,
                ExecutionMessage = commandResult.ExecutionMessage,
                ExceptionType = commandResult.ExceptionType,
                ExceptionMessage = commandResult.ExceptionMessage,
                StackTrace = commandResult.StackTrace,
            };
            Log(result);
            return result;
        }
        catch (Exception ex)
        {
            return Fail(result, ex);
        }
    }

    public ShortcutExecutionResult ExecuteSequence(ShortcutExecutionRequest request)
    {
        var result = CreateBaseResult(request, request.Gestures.FirstOrDefault(), "Sequence");
        try
        {
            result = EnsureForeground(result, request.RequireForeground);
            if (request.RequireForeground && string.Equals(result.ExecutionResult, nameof(ActionExecutionStatus.Skipped), StringComparison.OrdinalIgnoreCase))
                return result;

            var gestures = request.Gestures.Where(gesture => gesture.VirtualKey != 0).ToList();
            var steps = ShortcutExecutionPlanner.BuildSequencePlan(gestures);
            var commandNames = new List<string>();
            var requestedCount = 0;
            var actualCount = 0;

            for (var index = 0; index < gestures.Count; index++)
            {
                var stroke = gestures[index];
                if (TryExecuteCommand(stroke, ref result, commandNames))
                {
                    requestedCount += 0;
                    actualCount += 0;
                }
                else
                {
                    var tapPlan = ShortcutExecutionPlanner.BuildTapPlan(stroke);
                    requestedCount += tapPlan.Count;
                    if (!SendTap(stroke))
                        return Fail(result, ShortcutSender.LastFailureDetail ?? "Shortcut sequence failed.");

                    actualCount += tapPlan.Count;
                }

                if (index < gestures.Count - 1)
                    Thread.Sleep(SequenceDelayMilliseconds);
            }

            result = result with
            {
                Route = commandNames.Count > 0 ? "Command+SendInput" : "SendInput",
                Steps = steps,
                ResolvedCommandName = string.Join(", ", commandNames),
                SendInputRequestedCount = requestedCount,
                SendInputActualCount = actualCount,
                ExecutionResult = nameof(ActionExecutionStatus.Succeeded),
                ExecutionMessage = commandNames.Count > 0
                    ? $"Shortcut sequence executed via commands: {string.Join(", ", commandNames)}"
                    : "Shortcut sequence sent.",
            };
            Log(result);
            return result;
        }
        catch (Exception ex)
        {
            return Fail(result, ex);
        }
    }

    public ShortcutExecutionResult ExecuteKeyDown(ShortcutExecutionRequest request)
    {
        var stroke = request.Gestures.FirstOrDefault();
        var result = CreateBaseResult(request, stroke, "KeyDown");
        try
        {
            result = EnsureForeground(result, request.RequireForeground);
            if (request.RequireForeground && string.Equals(result.ExecutionResult, nameof(ActionExecutionStatus.Skipped), StringComparison.OrdinalIgnoreCase))
                return result;

            var plan = ShortcutExecutionPlanner.BuildKeyDownPlan(stroke);
            if (!ShortcutSender.SendKeyDown(stroke.VirtualKey))
                return Fail(result, ShortcutSender.LastFailureDetail ?? "Shortcut key down failed.");

            result = result with
            {
                Route = "SendInput",
                Steps = plan,
                SendInputRequestedCount = plan.Count,
                SendInputActualCount = plan.Count,
                ExecutionResult = nameof(ActionExecutionStatus.Succeeded),
                ExecutionMessage = "Shortcut key sent.",
            };
            Log(result);
            return result;
        }
        catch (Exception ex)
        {
            return Fail(result, ex);
        }
    }

    public ShortcutExecutionResult ExecuteKeyUp(ShortcutExecutionRequest request)
    {
        var stroke = request.Gestures.FirstOrDefault();
        var result = CreateBaseResult(request, stroke, "KeyUp");
        try
        {
            result = EnsureForeground(result, request.RequireForeground);
            if (request.RequireForeground && string.Equals(result.ExecutionResult, nameof(ActionExecutionStatus.Skipped), StringComparison.OrdinalIgnoreCase))
                return result;

            var plan = ShortcutExecutionPlanner.BuildKeyUpPlan(stroke);
            if (!ShortcutSender.SendKeyUp(stroke.VirtualKey))
                return Fail(result, ShortcutSender.LastFailureDetail ?? "Shortcut key up failed.");

            result = result with
            {
                Route = "SendInput",
                Steps = plan,
                SendInputRequestedCount = plan.Count,
                SendInputActualCount = plan.Count,
                ExecutionResult = nameof(ActionExecutionStatus.Succeeded),
                ExecutionMessage = "Shortcut key sent.",
            };
            Log(result);
            return result;
        }
        catch (Exception ex)
        {
            return Fail(result, ex);
        }
    }

    private bool TryExecuteCommand(ShortcutKeyStroke stroke, ref ShortcutExecutionResult result)
        => TryExecuteCommand(stroke, ref result, null);

    private bool TryExecuteCommand(ShortcutKeyStroke stroke, ref ShortcutExecutionResult result, List<string>? commandNames)
    {
        if (!CommandExecutor.TryExecuteShortcutTap(stroke, out var commandMessage, out var resolvedCommandName))
            return false;

        if (commandNames is not null && !string.IsNullOrWhiteSpace(resolvedCommandName))
            commandNames.Add(resolvedCommandName);

        result = result with
        {
            Route = "Command",
            ResolvedCommandName = string.IsNullOrWhiteSpace(resolvedCommandName) ? result.ResolvedCommandName : resolvedCommandName,
            SendInputRequestedCount = 0,
            SendInputActualCount = 0,
            ExecutionResult = nameof(ActionExecutionStatus.Succeeded),
            ExecutionMessage = commandMessage,
        };
        Log(result);
        return true;
    }

    private ShortcutExecutionResult EnsureForeground(ShortcutExecutionResult result, bool requireForeground)
    {
        if (!WindowActivator.TryEnsureForeground(out var activation))
            activation = activation with { Succeeded = false };

        var updated = result with
        {
            TargetWindowTitle = activation.TargetWindowTitle,
            TargetProcessName = activation.TargetProcessName,
            BeforeForegroundWindowTitle = activation.BeforeForegroundWindowTitle,
            AfterForegroundWindowTitle = activation.AfterForegroundWindowTitle,
            ActivateYmmResult = activation.Message,
        };

        if (requireForeground && !activation.Succeeded)
        {
            var skipped = updated with
            {
                ExecutionResult = nameof(ActionExecutionStatus.Skipped),
                ExecutionMessage = $"YMM4 is not foreground: {activation.Message}",
            };
            Log(skipped);
            return skipped;
        }

        return updated;
    }

    private bool SendTap(ShortcutKeyStroke stroke)
    {
        return stroke.HasModifiers
            ? ShortcutSender.SendShortcutTap(stroke)
            : ShortcutSender.SendKeyTap(stroke.VirtualKey);
    }

    private static string BuildTapMessage(ShortcutKeyStroke stroke)
    {
        return stroke.HasModifiers
            ? "Shortcut key sent."
            : $"Shortcut key sent: {KeyInterop.KeyFromVirtualKey(stroke.VirtualKey)}";
    }

    private static ShortcutExecutionResult CreateBaseResult(ShortcutExecutionRequest request, ShortcutKeyStroke stroke, string route)
    {
        return new ShortcutExecutionResult
        {
            ScenarioId = request.ScenarioId,
            ActionId = request.ActionId,
            ShortcutMode = request.Mode,
            RequestedCommandName = request.RequestedCommandName,
            Key = KeyInterop.KeyFromVirtualKey(stroke.VirtualKey).ToString(),
            Modifiers = stroke.Modifiers.ToString(),
            SequenceCount = request.Gestures.Count,
            Route = route,
            ExecutionMessage = string.Empty,
        };
    }

    private static ShortcutExecutionResult CreateCommandBaseResult(ShortcutExecutionRequest request)
    {
        return new ShortcutExecutionResult
        {
            ScenarioId = request.ScenarioId,
            ActionId = request.ActionId,
            ShortcutMode = request.Mode,
            RequestedCommandName = request.RequestedCommandName,
            SequenceCount = 0,
            Route = "Command",
            ExecutionMessage = string.Empty,
        };
    }

    private static ShortcutExecutionResult Fail(ShortcutExecutionResult result, string message)
    {
        var failed = result with
        {
            ExecutionResult = nameof(ActionExecutionStatus.Failed),
            ExecutionMessage = message,
        };

        Log(failed);
        return failed;
    }

    private static ShortcutExecutionResult Fail(ShortcutExecutionResult result, Exception ex)
    {
        var failed = result with
        {
            ExecutionResult = nameof(ActionExecutionStatus.Failed),
            ExecutionMessage = ex.Message,
            ExceptionType = ex.GetType().FullName ?? string.Empty,
            ExceptionMessage = ex.Message,
            StackTrace = ex.StackTrace ?? string.Empty,
        };

        Log(failed);
        return failed;
    }

    private static void Log(ShortcutExecutionResult result)
    {
        PluginLogger.Info("YmmShortcutExecutor", result.BuildLogMessage());
    }
}
