using YMMKeyboardPlugin.Diagnostics;
using YMMKeyboardPlugin.Mapping;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Logging;

namespace YMMKeyboardPlugin.Key;

/// <summary>
/// Owns per-UID key, combo, delayed-single, and rotary state.
/// </summary>
internal sealed class KeyboardInputState : IDisposable
{
    internal const int ComboDetectionWindowMilliseconds = 35;
    private static readonly bool verboseLatencyLog =
        string.Equals(Environment.GetEnvironmentVariable("YMMK_VERBOSE_LATENCY"), "1", StringComparison.Ordinal);

    private readonly MappingResolver mappingResolver;
    private readonly InputActionPipeline pipeline;
    private readonly Func<int> rotarySensitivityProvider;
    private readonly Dictionary<string, HashSet<string>> pressedSwitches = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, HashSet<string>> consumedSwitches = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Dictionary<string, Pending>> pendingSingles = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, RotaryState> rotaryStates = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, CancellationTokenSource> connections = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, long> targetVersions = new(StringComparer.OrdinalIgnoreCase);
    private readonly object stateLock = new();
    private volatile bool disposed;

    public KeyboardInputState(
        MappingResolver mappingResolver,
        InputActionPipeline pipeline,
        Func<int> rotarySensitivityProvider)
    {
        this.mappingResolver = mappingResolver;
        this.pipeline = pipeline;
        this.rotarySensitivityProvider = rotarySensitivityProvider;
    }

    private int queued;
    internal const int QueueLimit = 256; // Allow a 100-detent burst of press/release pairs.

    public void Handle(KeyEvent input) => Submit(input, null);

    internal void Submit(KeyEvent input, System.Windows.Threading.Dispatcher? ui)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (disposed)
            return;

        if (!SwitchLayout.TryGetSwitchName(input.SwitchId, out var switchName))
        {
            InputDiagnostics.RecordInputFiltered(input, "UnknownSwitchId", accepted: false, "unknown switch id");
            return;
        }

        lock (stateLock)
        {
            if (disposed || string.IsNullOrWhiteSpace(input.Uid)) return;
            input.TimelineGeneration = Actions.KeyboardAction.Generation;
            if (targetVersions.TryGetValue(input.Uid, out var previous) && previous != input.TimelineGeneration)
                ClearDevice(input.Uid);
            targetVersions[input.Uid] = input.TimelineGeneration;
            if (!connections.TryGetValue(input.Uid, out var connection))
                connections[input.Uid] = connection = new();
            input.Connection = connection.Token;
        }

        if (ui is null || ui.CheckAccess())
        {
            HandleCurrent(input, switchName);
            return;
        }

        if (Interlocked.Increment(ref queued) > QueueLimit || ui.HasShutdownStarted)
        {
            Interlocked.Decrement(ref queued);
            ClearDevice(input.Uid);
            InputDiagnostics.RecordInputFiltered(input, "Queue", false, "UI full or stopping");
            return;
        }

        // Read HID continuously. Reset invalidates queued reports before a reconnect.
        ui.InvokeAsync(() =>
        {
            try
            {
                if (input.Connection.IsCancellationRequested) return;
                if (input.TimelineGeneration != Actions.KeyboardAction.Generation ||
                    Environment.TickCount64 - input.ReceivedTicks > 250)
                {
                    ClearDevice(input.Uid);
                    InputDiagnostics.RecordInputFiltered(input, "Stale", false, "Expired or timeline changed");
                    return;
                }
                HandleCurrent(input, switchName);
            }
            catch (Exception ex)
            {
                ClearDevice(input.Uid);
                PluginLogger.Error(nameof(KeyboardInputState), "UI input failed.", ex);
            }
            finally { Interlocked.Decrement(ref queued); }
        }, System.Windows.Threading.DispatcherPriority.Input);
    }

    private void HandleCurrent(KeyEvent input, string switchName)
    {
        if (disposed || input.Connection.IsCancellationRequested) return;
        if (IsRotarySwitch(switchName))
        {
            HandleRotary(input, switchName);
            return;
        }

        if (input.IsPressed)
            HandlePressed(input, switchName);
        else
            HandleReleased(input, switchName);
    }

    public void ClearDevice(string uid)
    {
        lock (stateLock)
        {
            targetVersions.Remove(uid);
            if (connections.Remove(uid, out var connection))
            {
                connection.Cancel();
                connection.Dispose();
            }
            CancelPendingSingles(uid);
            pressedSwitches.Remove(uid);
            consumedSwitches.Remove(uid);
            rotaryStates.Remove(uid);
        }
    }

    private void HandlePressed(KeyEvent input, string switchName)
    {
        ActionRequest? comboRequest;
        string combinationKey;

        lock (stateLock)
        {
            if (disposed || input.Connection.IsCancellationRequested) return;

            var pressed = GetOrCreateSwitchSet(pressedSwitches, input.Uid);
            if (!pressed.Add(switchName)) return;
            if (pressed.Count == 1)
            {
                ScheduleSingle(input, switchName);
                return;
            }

            if (consumedSwitches.TryGetValue(input.Uid, out var used) && pressed.Overlaps(used))
                return;
            combinationKey = SwitchLayout.NormalizeCombination(pressed);
            comboRequest = mappingResolver.ResolveCombo(input.Uid, combinationKey, input);
            if (comboRequest is null)
            {
                InputDiagnostics.RecordInputFiltered(input, "NoExecutableAction", accepted: false, $"combo={combinationKey}");
                return;
            }

            CancelPendingSingles(input.Uid, pressed);
            var consumed = GetOrCreateSwitchSet(consumedSwitches, input.Uid);
            foreach (var pressedSwitch in pressed)
                consumed.Add(pressedSwitch);
        }

        LogLatency($"Combo action uid={input.Uid} combo={combinationKey}", input.ReceivedAtUtc);
        pipeline.Dispatch(comboRequest, "device-combo");
    }

    private void HandleReleased(KeyEvent input, string switchName)
    {
        string uid = input.Uid;
        KeyEvent? tap = null;
        lock (stateLock)
        {
            if (input.Connection.IsCancellationRequested) return;
            RemoveSwitch(pressedSwitches, uid, switchName);
            RemoveSwitch(consumedSwitches, uid, switchName);
            // A completed tap cannot join a later chord. Keep the original press and its target.
            if (pendingSingles.TryGetValue(uid, out var pending) && pending.TryGetValue(switchName, out var entry))
            {
                tap = entry.Press;
                CancelPendingSingles(uid, [switchName]);
            }
        }
        if (tap != null && !disposed && !tap.Connection.IsCancellationRequested &&
            mappingResolver.ResolveSingle(tap) is { } request)
            pipeline.Dispatch(request, "device-switch");
    }

    private sealed record Pending(KeyEvent Press, CancellationTokenSource Cancellation);

    private void ScheduleSingle(KeyEvent input, string switchName)
    {
        var pendingByUid = GetOrCreatePendingSingles(input.Uid);
        if (pendingByUid.Remove(switchName, out var existing))
            existing.Cancellation.Cancel();

        var cancellation = new CancellationTokenSource();
        pendingByUid[switchName] = new(input, cancellation);
        _ = DispatchSingleAfterComboWindowAsync(input, switchName, cancellation);
    }

    private async Task DispatchSingleAfterComboWindowAsync(
        KeyEvent input,
        string switchName,
        CancellationTokenSource cancellation)
    {
        try
        {
            await Task.Delay(ComboDetectionWindowMilliseconds, cancellation.Token);
            var request = mappingResolver.ResolveSingle(input);

            lock (stateLock)
            {
                if (disposed || cancellation.IsCancellationRequested)
                    return;

                if (consumedSwitches.TryGetValue(input.Uid, out var consumed) && consumed.Contains(switchName))
                    return;

                RemovePendingSingle(input.Uid, switchName);
                if (request is not null && pressedSwitches.TryGetValue(input.Uid, out var held) && held.Contains(switchName))
                    GetOrCreateSwitchSet(consumedSwitches, input.Uid).Add(switchName);
            }

            if (request is not null && !disposed)
            {
                LogLatency($"Single action uid={input.Uid} switch={switchName}", input.ReceivedAtUtc);
                pipeline.Dispatch(request, "device-switch");
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            PluginLogger.Error(nameof(KeyboardInputState), "Single input failed.", ex);
        }
        finally
        {
            cancellation.Dispose();
        }
    }

    private void HandleRotary(KeyEvent input, string switchName)
    {
        if (!input.IsPressed)
        {
            lock (stateLock)
            {
                if (!input.Connection.IsCancellationRequested && rotaryStates.TryGetValue(input.Uid, out var active))
                    active.Pressed.Remove(switchName);
            }
            InputDiagnostics.RecordRotaryIgnoredRelease(input, switchName, GetRotaryDirectionName(switchName));
            return;
        }

        var threshold = Math.Max(1, rotarySensitivityProvider());
        var shouldDispatch = false;
        var accumulator = 0;
        lock (stateLock)
        {
            if (disposed || input.Connection.IsCancellationRequested) return;

            var state = GetOrCreateRotaryState(input.Uid);
            if (!state.Pressed.Add(switchName)) return;
            if (!string.Equals(state.LastSwitchName, switchName, StringComparison.OrdinalIgnoreCase))
            {
                state.LastSwitchName = switchName;
                state.Accumulator = 0;
            }

            state.Accumulator++;
            accumulator = state.Accumulator;
            InputDiagnostics.RecordRotaryAccumulated(input, switchName, GetRotaryDirectionName(switchName), accumulator, threshold);
            if (state.Accumulator >= threshold)
            {
                state.Accumulator = 0;
                shouldDispatch = true;
            }
        }

        if (!shouldDispatch)
        {
            InputDiagnostics.RecordRotaryFiltered(input, switchName, GetRotaryDirectionName(switchName), accumulator, threshold, "below-threshold");
            return;
        }

        InputDiagnostics.RecordRotaryDispatched(input, switchName, GetRotaryDirectionName(switchName), threshold, threshold, $"switch={switchName}; threshold={threshold}");
        var request = mappingResolver.ResolveSingle(input);
        if (request is not null && !disposed)
        {
            LogLatency($"Rotary step uid={input.Uid} switch={switchName}", input.ReceivedAtUtc);
            pipeline.Dispatch(request, "device-rotary");
        }
    }

    private Dictionary<string, Pending> GetOrCreatePendingSingles(string uid)
    {
        if (!pendingSingles.TryGetValue(uid, out var pendingByUid))
        {
            pendingByUid = new Dictionary<string, Pending>(StringComparer.OrdinalIgnoreCase);
            pendingSingles[uid] = pendingByUid;
        }

        return pendingByUid;
    }

    private void CancelPendingSingles(string uid, IEnumerable<string>? switchNames = null)
    {
        if (!pendingSingles.TryGetValue(uid, out var pendingByUid))
            return;

        var targets = switchNames?.ToArray() ?? pendingByUid.Keys.ToArray();
        foreach (var switchName in targets)
        {
            if (!pendingByUid.Remove(switchName, out var pending))
                continue;

            pending.Cancellation.Cancel();
        }

        if (pendingByUid.Count == 0)
            pendingSingles.Remove(uid);
    }

    private void RemovePendingSingle(string uid, string switchName)
    {
        if (!pendingSingles.TryGetValue(uid, out var pendingByUid))
            return;

        pendingByUid.Remove(switchName);
        if (pendingByUid.Count == 0)
            pendingSingles.Remove(uid);
    }

    private static HashSet<string> GetOrCreateSwitchSet(
        Dictionary<string, HashSet<string>> store,
        string uid)
    {
        if (!store.TryGetValue(uid, out var set))
        {
            set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            store[uid] = set;
        }

        return set;
    }

    private static void RemoveSwitch(
        Dictionary<string, HashSet<string>> store,
        string uid,
        string switchName)
    {
        if (!store.TryGetValue(uid, out var switches))
            return;

        switches.Remove(switchName);
        if (switches.Count == 0)
            store.Remove(uid);
    }

    private RotaryState GetOrCreateRotaryState(string uid)
    {
        if (!rotaryStates.TryGetValue(uid, out var state))
        {
            state = new RotaryState();
            rotaryStates[uid] = state;
        }

        return state;
    }

    private static bool IsRotarySwitch(string switchName) =>
        string.Equals(switchName, "SW36", StringComparison.OrdinalIgnoreCase)
        || string.Equals(switchName, "SW37", StringComparison.OrdinalIgnoreCase);

    private static string GetRotaryDirectionName(string switchName) =>
        string.Equals(switchName, "SW36", StringComparison.OrdinalIgnoreCase) ? "CW" : "CCW";

    private static void LogLatency(string message, DateTime receivedAtUtc)
    {
        if (!verboseLatencyLog)
            return;

        var elapsed = DateTime.UtcNow - receivedAtUtc;
        var latencyMilliseconds = elapsed <= TimeSpan.Zero ? 0 : (int)elapsed.TotalMilliseconds;
        PluginLogger.Info(nameof(KeyboardInputState), $"{message} latencyMs={latencyMilliseconds}");
    }

    public void Dispose()
    {
        lock (stateLock)
        {
            if (disposed)
                return;

            disposed = true;
            foreach (var uid in pendingSingles.Keys.ToArray())
                CancelPendingSingles(uid);

            foreach (var connection in connections.Values)
            {
                connection.Cancel();
                connection.Dispose();
            }
            connections.Clear();
            targetVersions.Clear();
            pendingSingles.Clear();
            pressedSwitches.Clear();
            consumedSwitches.Clear();
            rotaryStates.Clear();
            PluginLogger.Info(nameof(KeyboardInputState), "Keyboard input state disposed; pending work cancelled.");
        }
    }

    private sealed class RotaryState
    {
        public HashSet<string> Pressed { get; } = new();
        public string LastSwitchName { get; set; } = string.Empty;
        public int Accumulator { get; set; }
    }
}
