using System.Collections.Concurrent;
using YMMKeyboardPlugin.Actions;
using YMMKeyboardPlugin.Key;
using YMMKeyboardPlugin.Mapping;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Settings;
using Xunit;

namespace YMMKeyboardPlugin.Tests;

public sealed class KeyboardPhysicalPathAcceptanceTests
{
    private const string UidA = "00112233";
    private const string UidB = "44556677";

    [Fact]
    public async Task Fake_link_single_traverses_production_path_once()
    {
        using var harness = new PhysicalPathHarness(single: (_, _) => Config("timeline.play"));

        harness.Link.Raise(Input(UidA, 1, pressed: true));
        await harness.WaitForExecutionsAsync(1);
        harness.Link.Raise(Input(UidA, 1, pressed: false));

        var context = Assert.Single(harness.Executions);
        Assert.Equal("timeline.play", context.Definition.Id);
        Assert.Equal("SW01", context.SwitchName);
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    public async Task Fake_link_combo_is_order_independent_and_cancels_singles(int first, int second)
    {
        using var harness = new PhysicalPathHarness(
            single: (_, switchName) => Config(switchName == "SW01" ? "timeline.play" : "timeline.pause"),
            combo: (_, key) => key == "SW01+SW02" ? Config("timeline.stop") : null);

        harness.Link.Raise(Input(UidA, first, pressed: true));
        harness.Link.Raise(Input(UidA, second, pressed: true));
        await harness.WaitForExecutionsAsync(1);
        await Task.Delay(KeyboardInputState.ComboDetectionWindowMilliseconds * 2);

        var context = Assert.Single(harness.Executions);
        Assert.Equal("timeline.stop", context.Definition.Id);
        Assert.Equal("SW01+SW02", context.SwitchName);
    }

    [Fact]
    public async Task Fake_link_repeat_restarts_window_without_duplicate()
    {
        using var harness = new PhysicalPathHarness(single: (_, _) => Config("timeline.play"));

        harness.Link.Raise(Input(UidA, 1, pressed: true));
        await Task.Delay(10);
        harness.Link.Raise(Input(UidA, 1, pressed: true));
        await harness.WaitForExecutionsAsync(1);
        await Task.Delay(KeyboardInputState.ComboDetectionWindowMilliseconds * 2);

        Assert.Single(harness.Executions);
    }

    [Fact]
    public async Task Fake_link_rapid_alternating_input_has_no_duplicate_or_cross_uid_combo()
    {
        using var harness = new PhysicalPathHarness(
            single: (uid, switchName) => Config(uid == UidA && switchName == "SW01" ? "timeline.play" : "timeline.stop"),
            combo: (_, _) => Config("timeline.stop"));

        harness.Link.Raise(Input(UidA, 1, pressed: true));
        harness.Link.Raise(Input(UidB, 2, pressed: true));
        harness.Link.Raise(Input(UidA, 1, pressed: false));
        harness.Link.Raise(Input(UidB, 2, pressed: false));
        await harness.WaitForExecutionsAsync(2);

        Assert.Equal(2, harness.Executions.Count);
        Assert.DoesNotContain(harness.Executions, context => context.SwitchName.Contains('+'));
    }

    [Fact]
    public void Fake_link_rotary_reaches_registry_at_threshold_in_both_directions()
    {
        using var harness = new PhysicalPathHarness(
            single: (_, switchName) => Config(switchName == "SW37" ? "timeline.play" : "timeline.stop"),
            rotarySensitivity: 2);

        harness.Link.Raise(Input(UidA, 37, pressed: true));
        harness.Link.Raise(Input(UidA, 37, pressed: false));
        harness.Link.Raise(Input(UidA, 37, pressed: true));
        harness.Link.Raise(Input(UidA, 36, pressed: true));
        harness.Link.Raise(Input(UidA, 36, pressed: false));
        harness.Link.Raise(Input(UidA, 36, pressed: true));

        Assert.Collection(harness.Executions,
            context => Assert.Equal("timeline.play", context.Definition.Id),
            context => Assert.Equal("timeline.stop", context.Definition.Id));
    }

    [Fact]
    public async Task Disposing_coordinator_cancels_pending_and_disposes_link_once()
    {
        var harness = new PhysicalPathHarness(single: (_, _) => Config("timeline.play"));
        harness.Link.Raise(Input(UidA, 1, pressed: true));

        harness.Dispose();
        harness.Dispose();
        harness.Link.Raise(Input(UidA, 1, pressed: true));
        await Task.Delay(KeyboardInputState.ComboDetectionWindowMilliseconds * 3);

        Assert.Empty(harness.Executions);
        Assert.Equal(1, harness.Link.DisposeCount);
    }

    private static ButtonConfig Config(string actionId) => new()
    {
        ActionCategory = ActionCategory.Timeline.ToString(),
        ActionId = actionId,
        ActionName = actionId,
    };

    private static KeyEvent Input(string uid, int switchId, bool pressed) => new()
    {
        Uid = uid,
        SwitchId = switchId,
        IsPressed = pressed,
        TransportType = "Synthetic",
        InputId = $"{uid}:{(pressed ? "P" : "R")}:SW_{switchId:00}",
        ReceivedAtUtc = DateTime.UtcNow,
    };

    private sealed class PhysicalPathHarness : IDisposable
    {
        private readonly Keymacro coordinator;
        private bool disposed;

        public PhysicalPathHarness(
            Func<string, string, ButtonConfig?> single,
            Func<string, string, ButtonConfig?>? combo = null,
            int rotarySensitivity = 2)
        {
            Link = new FakeKeyboardLink();
            var resolver = new MappingResolver(single, combo);
            var executor = new CapturingExecutor(Executions);
            var registry = new Dictionary<ActionCategory, IActionExecutor>
            {
                [ActionCategory.Timeline] = executor,
            };
            var pipeline = new InputActionPipeline(resolver, request => ActionExecutorRegistry.Execute(request, registry));
            var state = new KeyboardInputState(resolver, pipeline, () => rotarySensitivity);
            var connections = new KeyboardConnectionManager([Link]);
            coordinator = new Keymacro(connections, state);
            coordinator.Initialize();
        }

        public FakeKeyboardLink Link { get; }
        public ConcurrentQueue<ActionExecutionContext> Executions { get; } = new();

        public async Task WaitForExecutionsAsync(int expected)
        {
            var deadline = DateTime.UtcNow.AddSeconds(2);
            while (Executions.Count < expected && DateTime.UtcNow < deadline)
                await Task.Delay(5);

            Assert.Equal(expected, Executions.Count);
        }

        public void Dispose()
        {
            if (disposed)
                return;
            disposed = true;
            coordinator.Dispose();
        }
    }

    private sealed class FakeKeyboardLink : IKeyboardLink
    {
        private readonly SerialKeyboardDevice device = new(UidA);
        private bool disposed;

        public event Action<SerialKeyboardDevice>? DeviceDetected;
        public event Action<SerialKeyboardDevice, KeyEvent>? KeyEventReceived;
        public IReadOnlyList<string> KnownUids => [UidA, UidB];
        public int DisposeCount { get; private set; }

        public void Start() => DeviceDetected?.Invoke(device);

        public void Raise(KeyEvent input)
        {
            if (!disposed)
                KeyEventReceived?.Invoke(new SerialKeyboardDevice(input.Uid), input);
        }

        public void Dispose()
        {
            if (disposed)
                return;
            disposed = true;
            DisposeCount++;
        }
    }

    private sealed class CapturingExecutor(ConcurrentQueue<ActionExecutionContext> executions) : IActionExecutor
    {
        public ActionExecutionResult Execute(ActionExecutionContext context)
        {
            executions.Enqueue(context);
            return ActionExecutionResult.Success("captured");
        }
    }
}
