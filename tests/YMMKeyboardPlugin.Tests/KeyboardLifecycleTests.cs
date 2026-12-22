using YMMKeyboardPlugin.Key;
using YMMKeyboardPlugin.Mapping;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Plugin;
using YMMKeyboardPlugin.Settings;
using Xunit;

namespace YMMKeyboardPlugin.Tests;

public sealed class KeyboardLifecycleTests
{
    [Fact]
    public void Current_yMM_plugin_contract_exposes_no_shutdown_callback()
    {
        var pluginTypes = new[]
        {
            typeof(YukkuriMovieMaker.Plugin.IPlugin),
            typeof(YukkuriMovieMaker.Plugin.IToolPlugin),
        };

        foreach (var pluginType in pluginTypes)
        {
            Assert.DoesNotContain(typeof(IDisposable), pluginType.GetInterfaces());
            Assert.DoesNotContain(pluginType.GetMethods(), method =>
                method.Name.Contains("Dispose", StringComparison.OrdinalIgnoreCase)
                || method.Name.Contains("Shutdown", StringComparison.OrdinalIgnoreCase)
                || method.Name.Contains("Close", StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void Connection_manager_owns_start_forwarding_unsubscribe_and_dispose()
    {
        var link = new FakeKeyboardLink("00112233");
        var receivedCount = 0;
        var detectedCount = 0;
        using var manager = new KeyboardConnectionManager([link]);
        manager.DeviceDetected += _ => detectedCount++;
        manager.KeyEventReceived += (_, _) => receivedCount++;

        manager.Start();
        manager.Start();
        link.RaiseDetected();
        link.RaiseKey(Input(pressed: true));

        Assert.Equal(1, link.StartCount);
        Assert.Equal(1, detectedCount);
        Assert.Equal(1, receivedCount);

        manager.Dispose();
        manager.Dispose();
        link.RaiseDetected();
        link.RaiseKey(Input(pressed: true));

        Assert.Equal(1, link.DisposeCount);
        Assert.Equal(1, detectedCount);
        Assert.Equal(1, receivedCount);
    }

    [Fact]
    public async Task Plugin_dispose_reaches_link_and_cancels_pending_input()
    {
        var link = new FakeKeyboardLink("00112233");
        var dispatchCount = 0;
        var resolver = new MappingResolver((_, _) => new ButtonConfig
        {
            ActionCategory = ActionCategory.Timeline.ToString(),
            ActionId = "timeline.play",
            ActionName = "再生",
        });
        var pipeline = new InputActionPipeline(resolver, _ =>
        {
            dispatchCount++;
            return ActionExecutionResult.Success("captured");
        });
        var state = new KeyboardInputState(resolver, pipeline, () => 2);
        var connections = new KeyboardConnectionManager([link]);
        var coordinator = new Keymacro(connections, state);
        var plugin = new MyToolPlugin(coordinator);

        link.RaiseKey(Input(pressed: true));
        plugin.Dispose();
        plugin.Dispose();
        await Task.Delay(KeyboardInputState.ComboDetectionWindowMilliseconds * 3);
        link.RaiseKey(Input(pressed: true));

        Assert.Equal(1, link.DisposeCount);
        Assert.Equal(0, dispatchCount);
    }

    private static KeyEvent Input(bool pressed) => new()
    {
        Uid = "00112233",
        SwitchId = 1,
        IsPressed = pressed,
        TransportType = "Synthetic",
        InputId = $"00112233:{(pressed ? "P" : "R")}:SW_01",
    };

    private sealed class FakeKeyboardLink(string uid) : IKeyboardLink
    {
        private readonly SerialKeyboardDevice device = new(uid);

        public event Action<SerialKeyboardDevice>? DeviceDetected;
        public event Action<SerialKeyboardDevice, KeyEvent>? KeyEventReceived;

        public IReadOnlyList<string> KnownUids => [uid];
        public int StartCount { get; private set; }
        public int DisposeCount { get; private set; }

        public void Start() => StartCount++;
        public void Dispose() => DisposeCount++;
        public void RaiseDetected() => DeviceDetected?.Invoke(device);
        public void RaiseKey(KeyEvent input) => KeyEventReceived?.Invoke(device, input);
    }
}
