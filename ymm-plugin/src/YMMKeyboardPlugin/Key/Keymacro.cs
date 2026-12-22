using YMMKeyboardPlugin.Diagnostics;
using YMMKeyboardPlugin.Key;
using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Mapping;
using YMMKeyboardPlugin.Settings;

namespace YMMKeyboardPlugin;

/// <summary>
/// Coordinates connection events with input-state processing.
/// </summary>
public sealed class Keymacro : IDisposable
{
    private readonly KeyboardConnectionManager connections;
    private readonly KeyboardInputState inputState;
    private bool initialized;
    private volatile bool disposed;

    public Keymacro()
        : this(
            new KeyboardConnectionManager(),
            new KeyboardInputState(
                new MappingResolver(),
                InputActionPipeline.Default,
                () => YMMKeyboardSettings.Current.RotarySensitivity))
    {
    }

    internal Keymacro(
        KeyboardConnectionManager connections,
        KeyboardInputState inputState)
    {
        this.connections = connections;
        this.inputState = inputState;
        PluginLogger.Info(nameof(Keymacro), "Keyboard input coordinator constructed.");
    }

    public void Initialize()
    {
        if (initialized || disposed)
            return;

        initialized = true;
        InputDiagnostics.Initialize();
        connections.DeviceDetected += OnDeviceDetected;
        connections.KeyEventReceived += OnKeyEventReceived;
        connections.DeviceDisconnected += inputState.ClearDevice;
        connections.Start();
        PluginLogger.Info(nameof(Keymacro), "Keyboard input coordinator initialized.");
    }

    private void OnDeviceDetected(SerialKeyboardDevice device)
    {
        void Register()
        {
            if (!disposed) YMMKeyboardSettings.Current.RegisterKnownDeviceUid(device.Uid);
        }
        var ui = Application.Current?.Dispatcher;
        if (ui is null || ui.CheckAccess()) Register();
        else if (!ui.HasShutdownStarted) ui.InvokeAsync(Register);
    }

    private void OnKeyEventReceived(SerialKeyboardDevice device, KeyEvent input)
    {
        InputDiagnostics.RecordInputReceived(input);
        if (input.SwitchId <= 35 && YMMKeyboardSettings.Current.NeedsMatrixReview)
        {
            InputDiagnostics.RecordInputFiltered(input, "LayoutReview", false, "Review legacy matrix assignments");
            return;
        }
        var ui = Application.Current?.Dispatcher;
        if (ui is not null && !Actions.YmmInteropHelpers.IsHostProcessForeground())
        {
            inputState.ClearDevice(input.Uid);
            InputDiagnostics.RecordInputFiltered(input, "Foreground", false, "Host inactive");
            return;
        }
        inputState.Submit(input, ui);
    }

    public void Dispose()
    {
        if (disposed)
            return;

        disposed = true;
        PluginLogger.Info(nameof(Keymacro), "Keyboard input coordinator disposal started.");
        connections.DeviceDetected -= OnDeviceDetected;
        connections.KeyEventReceived -= OnKeyEventReceived;
        connections.DeviceDisconnected -= inputState.ClearDevice;
        inputState.Dispose();
        connections.Dispose();
        InputDiagnostics.Flush();
        PluginLogger.Info(nameof(Keymacro), "Keyboard input coordinator disposed.");
    }
}
