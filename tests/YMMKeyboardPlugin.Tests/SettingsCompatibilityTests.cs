using System.Text.Json;
using System.IO;
using YMMKeyboardPlugin.Actions;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Settings;
using Xunit;

namespace YMMKeyboardPlugin.Tests;

public class SettingsCompatibilityTests : IDisposable
{
    private readonly string tempRoot;
    private readonly Func<string> previousResolver;

    public SettingsCompatibilityTests()
    {
        tempRoot = Path.Combine(Path.GetTempPath(), "YMMKeyboardPlugin.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        previousResolver = YMMKeyboardSettings.SettingsDirectoryPathResolver;
        YMMKeyboardSettings.SettingsDirectoryPathResolver = () => tempRoot;
    }

    public void Dispose()
    {
        YMMKeyboardSettings.SettingsDirectoryPathResolver = previousResolver;
        try
        {
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, recursive: true);
        }
        catch
        {
        }
    }

    [Fact]
    public void Old_action_name_and_parameter_loads()
    {
        WriteSettingsFile("""
        {
          "PortName": "",
          "ConnectionMode": 0,
          "HidVendorIdHex": "2E8A",
          "HidProductIdHex": "4020",
          "HidProductNameFilter": "",
          "HidManufacturerFilter": "YMMKeyboard",
          "StartupPortNames": [],
          "KnownDeviceUids": [],
          "RotarySensitivity": 2,
          "RuntimeLoggingEnabled": false,
          "UiButtonConfigs": {
            "SW01": {
              "ActionName": "シークバーを進める",
              "Parameter": "3"
            }
          },
          "UiComboButtonConfigs": {},
          "DeviceButtonConfigs": {},
          "DeviceComboButtonConfigs": {}
        }
        """);

        var settings = new YMMKeyboardSettings();
        var config = settings.GetUiButtonConfig("SW01");

        Assert.Equal("1フレーム進む", config.ActionName);
        Assert.Equal("Timeline", config.ActionCategory);
        Assert.Equal("timeline.seek.plus-frame", config.ActionId);
        Assert.Equal("3", config.Parameter);
    }

    [Fact]
    public void Version1_settings_are_migrated_to_version2()
    {
        WriteSettingsFile("""
        {
          "SettingsVersion": 1,
          "PortName": "",
          "ConnectionMode": 0,
          "HidVendorIdHex": "2E8A",
          "HidProductIdHex": "4020",
          "HidProductNameFilter": "",
          "HidManufacturerFilter": "YMMKeyboard",
          "StartupPortNames": [],
          "KnownDeviceUids": [],
          "RotarySensitivity": 2,
          "RuntimeLoggingEnabled": false,
          "UiButtonConfigs": {},
          "UiComboButtonConfigs": {},
          "DeviceButtonConfigs": {},
          "DeviceComboButtonConfigs": {}
        }
        """);

        _ = new YMMKeyboardSettings();

        var filePath = Path.Combine(tempRoot, "YMMKeyboardSettings.json");
        var json = File.ReadAllText(filePath);
        using var doc = JsonDocument.Parse(json);

        Assert.Equal(2, doc.RootElement.GetProperty("SettingsVersion").GetInt32());
    }

    [Fact]
    public void Removed_shortcut_send_setting_loads_without_crashing_and_execution_returns_unsupported()
    {
        WriteSettingsFile("""
        {
          "PortName": "",
          "ConnectionMode": 0,
          "HidVendorIdHex": "2E8A",
          "HidProductIdHex": "4020",
          "HidProductNameFilter": "",
          "HidManufacturerFilter": "YMMKeyboard",
          "StartupPortNames": [],
          "KnownDeviceUids": [],
          "RotarySensitivity": 2,
          "RuntimeLoggingEnabled": false,
          "UiButtonConfigs": {
            "SW01": {
              "ActionCategory": "Shortcut",
              "ActionId": "shortcut.send",
              "ActionName": "ショートカットキーを送信",
              "Parameter": "Gesture=Ctrl+S;Mode=Tap"
            }
          },
          "UiComboButtonConfigs": {},
          "DeviceButtonConfigs": {},
          "DeviceComboButtonConfigs": {}
        }
        """);

        var settings = new YMMKeyboardSettings();
        var config = settings.GetUiButtonConfig("SW01");
        var result = ActionExecutorRegistry.Execute(config, "SW01", "UI");

        Assert.Equal("shortcut.send", config.ActionId);
        Assert.Equal(ActionExecutionStatus.Unsupported, result.Status);
        Assert.Contains("shortcut.send was removed", result.Message);
    }

    private void WriteSettingsFile(string json)
    {
        var filePath = Path.Combine(tempRoot, "YMMKeyboardSettings.json");
        File.WriteAllText(filePath, json.Trim());
    }
}
