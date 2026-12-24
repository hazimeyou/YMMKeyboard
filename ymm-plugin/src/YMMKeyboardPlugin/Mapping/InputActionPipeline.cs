using YMMKeyboardPlugin.Actions;
using YMMKeyboardPlugin.Diagnostics;
using YMMKeyboardPlugin.Key;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Mapping;

/// <summary>
/// The physical-input vertical path: normalized input, mapping, then action dispatch.
/// </summary>
internal sealed class InputActionPipeline
{
    private readonly MappingResolver resolver;
    private readonly Func<ActionRequest, ActionExecutionResult> dispatch;

    public static InputActionPipeline Default { get; } = new();

    public InputActionPipeline()
        : this(new MappingResolver(), DispatchOnUi)
    {
    }

    private static ActionExecutionResult DispatchOnUi(ActionRequest request)
        => DispatchOnUi(request, YmmInteropHelpers.IsHostProcessForeground);

    internal static ActionExecutionResult DispatchOnUi(ActionRequest request, Func<bool> isForeground)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher == null || dispatcher.HasShutdownStarted)
            return ActionExecutionResult.Skipped("UI unavailable");

        ActionExecutionResult Run()
        {
            if (dispatcher.HasShutdownStarted || !isForeground() || request.Input is not { } input ||
                input.Connection.IsCancellationRequested || input.TimelineGeneration != KeyboardAction.Generation ||
                Environment.TickCount64 - input.ReceivedTicks > 250)
                return ActionExecutionResult.Skipped("Input expired or target changed");
            return ActionExecutorRegistry.Execute(request);
        }

        // Normally already on the UI thread. Bound waits for non-UI callers.
        try
        {
            return dispatcher.CheckAccess() ? Run() : dispatcher.Invoke(Run,
                System.Windows.Threading.DispatcherPriority.Input, CancellationToken.None, TimeSpan.FromMilliseconds(250));
        }
        catch (Exception ex) when (ex is TimeoutException or OperationCanceledException)
        {
            return ActionExecutionResult.Skipped("UI busy or stopping");
        }
    }

    internal InputActionPipeline(
        MappingResolver resolver,
        Func<ActionRequest, ActionExecutionResult> dispatch)
    {
        this.resolver = resolver;
        this.dispatch = dispatch;
    }

    public ActionExecutionResult Process(KeyEvent input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var request = resolver.ResolveSingle(input);
        if (request is null)
        {
            InputDiagnostics.RecordInputFiltered(input, "MappingResolver", accepted: false, "release, unknown switch, or no action configured");
            return ActionExecutionResult.Skipped("no action mapping resolved");
        }

        return Dispatch(request, "device-switch");
    }

    internal ActionExecutionResult Dispatch(ActionRequest request, string mappingKind)
    {
        if (request.Input is not null)
            InputDiagnostics.RecordInputMapped(request.Input, request.ActionName, $"{mappingKind}:{request.SourceName}:{request.SwitchName}");

        var result = dispatch(request);
        if (result.Completion is { } completion)
            _ = RecordCompletionAsync(request, completion);
        else
            RecordResult(request, result);
        return result;
    }

    private static async Task RecordCompletionAsync(ActionRequest request, Task<ActionExecutionResult> completion)
        => RecordResult(request, await completion);

    private static void RecordResult(ActionRequest request, ActionExecutionResult result)
    {
        if (request.Input is { } input)
        {
            if (result.Succeeded)
                InputDiagnostics.RecordDispatchExecuted(input, "action", request.ActionId, request.SwitchName, result.Message);
            else if (result.Status == ActionExecutionStatus.Failed)
                InputDiagnostics.RecordDispatchFailed(input, "action", request.ActionId, request.SwitchName,
                    result.Message, result.Exception ?? new InvalidOperationException(result.Message));
            else
                InputDiagnostics.RecordDispatchSkipped(input, "action", request.ActionId, request.SwitchName, result.Message);
        }
    }
}
