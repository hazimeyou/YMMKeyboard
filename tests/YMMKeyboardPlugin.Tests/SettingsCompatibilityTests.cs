using System.Text.Json;
using System.IO;
using YMMKeyboardPlugin.Actions;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Settings;
using Xunit;

namespace YMMKeyboardPlugin.Tests;

// These cases replace the process-wide settings resolver and Current instance.
[CollectionDefinition("Settings file", DisableParallelization = true)]
public sealed class SettingsFileCollection { }

[Collection("Settings file")]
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
        _ = new YMMKeyboardSettings();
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

        var settings = new YMMKeyboardSettings();
        var filePath = Path.Combine(tempRoot, "YMMKeyboardSettings.json");
        using var before = JsonDocument.Parse(File.ReadAllText(filePath));
        Assert.Equal(1, before.RootElement.GetProperty("SettingsVersion").GetInt32());
        settings.UpdateRotarySensitivity(2);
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

    [Fact]
    public void Old_device_layout_waits_for_confirmation_and_preserves_original()
    {
        WriteSettingsFile("""
        {
          "SettingsVersion": 2, "RotarySensitivity": 3, "KnownDeviceUids": ["00112233", "aabbccdd"],
          "DeviceButtonConfigs": {
            "00112233": { "SW08": { "ActionCategory": "ToolBox", "ActionName": "再生", "ActionId": "Missing.Id", "Parameter": "x=5" }},
            "aabbccdd": { "SW08": { "ActionCategory": "Timeline", "ActionName": "停止", "ActionId": "timeline.stop" }}
          },
          "DeviceComboButtonConfigs": { "00112233": { "SW07+SW08": { "ActionCategory": "ToolBox", "ActionName": "停止", "ActionId": "" }}}
        }
        """);
        var path = Path.Combine(tempRoot, "YMMKeyboardSettings.json");
        var original = File.ReadAllBytes(path);
        var settings = new YMMKeyboardSettings();
        Assert.True(settings.NeedsMatrixReview);
        settings.RegisterKnownDeviceUid("aabbcc11");
        Assert.Equal(original, File.ReadAllBytes(path));
        settings.ConfirmMatrixLayout();
        Assert.Equal(original, File.ReadAllBytes(Assert.Single(Directory.GetFiles(tempRoot, "*.pre-r1.*"))));
        var restored = new YMMKeyboardSettings();
        Assert.False(restored.NeedsMatrixReview);
        Assert.Equal(3, restored.RotarySensitivity);
        var missing = restored.GetDeviceButtonConfig("00112233", "SW08");
        Assert.Equal("Missing.Id", missing.ActionId);
        Assert.Equal("x=5", missing.Parameter);
        Assert.Equal("timeline.stop", restored.GetDeviceButtonConfig("aabbccdd", "SW08").ActionId);
        var combo = restored.GetDeviceComboButtonConfig("00112233", "SW07+SW08");
        Assert.Equal("", combo.ActionId);
        foreach (var config in new[] { missing, combo })
        {
            Assert.Equal(ActionCategory.ToolBox, ActionCatalog.Resolve(config)!.Category);
            Assert.Equal(ActionExecutionStatus.Unsupported, ActionExecutorRegistry.Execute(config, "SW08", "device").Status);
        }
        Assert.Equal(40, ActionCatalog.Definitions.Count);
    }

    [Fact]
    public void Missing_toolbox_plugin_does_not_remove_saved_command_identity()
    {
        WriteSettingsFile("""
        {
          "SettingsVersion": 2,
          "UiButtonConfigs": {
            "SW01": {
              "ActionCategory": "ToolBox",
              "ActionId": "SavedToolBoxCommand",
              "ActionName": "保存済み ToolBox command",
              "Parameter": ""
            }
          }
        }
        """);

        var settings = new YMMKeyboardSettings();
        var config = settings.GetUiButtonConfig("SW01");

        Assert.Equal("ToolBox", config.ActionCategory);
        Assert.Equal("SavedToolBoxCommand", config.ActionId);
        Assert.Equal("保存済み ToolBox command", config.ActionName);
    }

    private void WriteSettingsFile(string json)
    {
        var filePath = Path.Combine(tempRoot, "YMMKeyboardSettings.json");
        File.WriteAllText(filePath, json.Trim());
    }
}
