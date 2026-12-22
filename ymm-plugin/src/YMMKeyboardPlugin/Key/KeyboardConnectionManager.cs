using YMMKeyboardPlugin.Diagnostics;
using YMMKeyboardPlugin.Hid;
using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Settings;

namespace YMMKeyboardPlugin.Key;

/// <summary>
/// Owns keyboard links and their settings-driven connection lifecycle.
/// </summary>
internal sealed class KeyboardConnectionManager : IDisposable
{
    private const string HidLinkKey = "__hid__";
    private readonly Dictionary<string, IKeyboardLink> links = new(StringComparer.OrdinalIgnoreCase);
    private readonly IReadOnlyList<IKeyboardLink>? suppliedLinks;
    private bool started;
    private bool disposed;

    public KeyboardConnectionManager()
    {
    }

    internal KeyboardConnectionManager(IEnumerable<IKeyboardLink> suppliedLinks)
    {
        this.suppliedLinks = suppliedLinks.ToArray();
    }

    public event Action<SerialKeyboardDevice>? DeviceDetected;
    public event Action<SerialKeyboardDevice, KeyEvent>? KeyEventReceived;
    public event Action<string>? DeviceDisconnected;

    public void Start()
    {
        if (started || disposed)
            return;

        started = true;
        PluginLogger.Info(nameof(KeyboardConnectionManager), "Keyboard connection manager start requested.");
        if (suppliedLinks is not null)
        {
            var index = 0;
            foreach (var link in suppliedLinks)
                StartLink($"supplied-{index++}", link);
            return;
        }

        YMMKeyboardSettings.ConnectionRequested += OnConnectionRequested;
        YMMKeyboardSettings.DisconnectionRequested += OnDisconnectionRequested;
        YMMKeyboardSettings.SettingsLoaded += OnSettingsLoaded;
        StartConfiguredLinks("initialize");
    }

    private void OnSettingsLoaded() => StartConfiguredLinks("settings-loaded");

    private void StartConfiguredLinks(string phase)
    {
        YMMKeyboardLogger.DeviceSearchStarted($"transport=HID; phase={phase}");
        YMMKeyboardLogger.DeviceSearchStarted($"transport=Serial; phase={phase}");
        StartHidIfConfigured();
        ConnectStartupPorts();
        WriteConnectionDiagnostics(phase);
    }

    private void StartHidIfConfigured()
    {
        var settings = YMMKeyboardSettings.Current;
        if (settings.ConnectionMode == ConnectionMode.Com || links.ContainsKey(HidLinkKey))
            return;

        try
        {
            StartLink(HidLinkKey, new HidKeyboardLink(
                settings.GetHidVendorId(),
                settings.GetHidProductId(),
                settings.HidProductNameFilter,
                settings.HidManufacturerFilter));
            PluginLogger.Info(nameof(KeyboardConnectionManager), "HID primary link started.");
        }
        catch (Exception ex)
        {
            PluginLogger.Error(nameof(KeyboardConnectionManager), "Failed to start HID primary link.", ex);
            YMMKeyboardLogger.Error("Exception", "Failed to start HID primary link.", ex);
            WriteConnectionDiagnostics("hid-start-failed");
        }
    }

    private void ConnectStartupPorts()
    {
        var settings = YMMKeyboardSettings.Current;
        var ports = new HashSet<string>(settings.GetStartupPortNames(), StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(settings.PortName))
            ports.Add(settings.PortName);

        foreach (var portName in ports)
            ConnectPort(portName);
    }

    private void OnConnectionRequested(string portName)
    {
        YMMKeyboardLogger.DeviceSearchStarted($"transport=Serial; phase=manual-request; port={portName}");
        WriteConnectionDiagnostics($"connection-request:{SanitizeScanModePort(portName)}");
        ConnectPort(portName);
    }

    private void OnDisconnectionRequested(string portName) => DisconnectLink(portName);

    private void ConnectPort(string? portName)
    {
        if (string.IsNullOrWhiteSpace(portName) || links.ContainsKey(portName))
            return;

        if (YMMKeyboardSettings.Current.ConnectionMode == ConnectionMode.Hid)
        {
            PluginLogger.Info(nameof(KeyboardConnectionManager), "Legacy serial connect request ignored because mode is HID primary.");
            return;
        }

        try
        {
            StartLink(portName, new SerialKeyboardLink(portName));
            YMMKeyboardLogger.DeviceConnected($"transport=Serial; source={nameof(KeyboardConnectionManager)}; port={portName}");
        }
        catch (Exception ex)
        {
            PluginLogger.Error(nameof(KeyboardConnectionManager), $"Failed to connect legacy serial port: {portName}", ex);
            YMMKeyboardLogger.Error("Exception", $"Failed to connect legacy serial port. port={portName}", ex);
            MessageBox.Show($"Legacy COMポート {portName} に接続できませんでした。\n{ex.Message}");
            WriteConnectionDiagnostics($"connect-failed:{SanitizeScanModePort(portName)}");
        }
    }

    private void StartLink(string key, IKeyboardLink link)
    {
        if (link is IInputResetSource source) source.InputReset += OnInputReset;
        link.DeviceDetected += OnDeviceDetected;
        link.KeyEventReceived += OnKeyEventReceived;
        try
        {
            link.Start();
            links.Add(key, link);
        }
        catch
        {
            link.DeviceDetected -= OnDeviceDetected;
            link.KeyEventReceived -= OnKeyEventReceived;
            if (link is IInputResetSource failed) failed.InputReset -= OnInputReset;
            link.Dispose();
            throw;
        }
    }

    private void OnInputReset(string uid) => DeviceDisconnected?.Invoke(uid);

    private void OnDeviceDetected(SerialKeyboardDevice device) => DeviceDetected?.Invoke(device);

    private void OnKeyEventReceived(SerialKeyboardDevice device, KeyEvent input) => KeyEventReceived?.Invoke(device, input);

    private void DisconnectLink(string key)
    {
        if (!links.Remove(key, out var link))
            return;

        if (link is IInputResetSource source) source.InputReset -= OnInputReset;
        var knownUids = link.KnownUids.ToArray();
        link.DeviceDetected -= OnDeviceDetected;
        link.KeyEventReceived -= OnKeyEventReceived;
        link.Dispose();
        foreach (var uid in knownUids)
            DeviceDisconnected?.Invoke(uid);
    }

    private static string SanitizeScanModePort(string? portName)
    {
        if (string.IsNullOrWhiteSpace(portName))
            return "empty";

        return new string(portName.Where(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '-').ToArray());
    }

    private static void WriteConnectionDiagnostics(string scanMode)
    {
        try
        {
            var report = PluginConnectionDiagnosticCollector.Capture(scanMode);
            PluginConnectionDiagnosticWriter.Write(report);
        }
        catch (Exception ex)
        {
            PluginLogger.Warn(nameof(KeyboardConnectionManager), $"Connection diagnostics failed: {ex.Message}");
            YMMKeyboardLogger.Error("Exception", $"Connection diagnostics failed. scanMode={scanMode}", ex);
        }
    }

    public void Dispose()
    {
        if (disposed)
            return;

        disposed = true;
        PluginLogger.Info(nameof(KeyboardConnectionManager), $"Keyboard connection manager disposal started. activeLinks={links.Count}");
        YMMKeyboardSettings.ConnectionRequested -= OnConnectionRequested;
        YMMKeyboardSettings.DisconnectionRequested -= OnDisconnectionRequested;
        YMMKeyboardSettings.SettingsLoaded -= OnSettingsLoaded;

        foreach (var key in links.Keys.ToArray())
            DisconnectLink(key);

        DeviceDetected = null;
        KeyEventReceived = null;
        DeviceDisconnected = null;
        PluginLogger.Info(nameof(KeyboardConnectionManager), "Keyboard connection manager disposal completed.");
    }
}
