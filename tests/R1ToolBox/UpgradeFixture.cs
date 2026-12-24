using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using YMMKeyboardPlugin.Settings;

internal static class UpgradeFixture
{
    // Compare complete maps, including empty slots, ToolBox IDs and opaque parameters.
    private static readonly string[] Fields =
    [
        "KnownDeviceUids", "RotarySensitivity", "UiButtonConfigs", "UiComboButtonConfigs",
        "DeviceButtonConfigs", "DeviceComboButtonConfigs"
    ];

    internal static void Run(string original)
    {
        var stage = "read";
        try
        {
            var bytes = File.ReadAllBytes(original);
            var temp = Directory.CreateTempSubdirectory("ymmk-upgrade-");
            var previous = YMMKeyboardSettings.SettingsDirectoryPathResolver;
            try
            {
                var path = Path.Combine(temp.FullName, "YMMKeyboardSettings.json");
                File.WriteAllBytes(path, bytes);
                var expected = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
                int sensitivity = expected["RotarySensitivity"]!.GetValue<int>();
                YMMKeyboardSettings.SettingsDirectoryPathResolver = () => temp.FullName;

                stage = "load";
                var settings = new YMMKeyboardSettings();
                Check(expected, Snapshot(settings));
                if (!File.ReadAllBytes(path).SequenceEqual(bytes))
                    throw new InvalidOperationException();

                // A no-op save could mask a broken writer. Prove a real change on the copy first.
                stage = "save";
                int changed = sensitivity == 1 ? 2 : 1;
                settings.UpdateRotarySensitivity(changed);
                if (JsonNode.Parse(File.ReadAllText(path))!["RotarySensitivity"]!.GetValue<int>() != changed)
                    throw new InvalidOperationException();
                settings.UpdateRotarySensitivity(sensitivity);
                Check(expected, JsonNode.Parse(File.ReadAllText(path))!.AsObject());

                stage = "reload";
                var restored = new YMMKeyboardSettings();
                Check(expected, Snapshot(restored));
                if (settings.NeedsMatrixReview != restored.NeedsMatrixReview)
                    throw new InvalidOperationException();
            }
            finally
            {
                YMMKeyboardSettings.SettingsDirectoryPathResolver = previous;
                // Remove only files in this freshly created directory, including migration backups.
                foreach (var file in temp.EnumerateFiles()) file.Delete();
                temp.Delete();
            }

            stage = "source integrity";
            if (!File.ReadAllBytes(original).SequenceEqual(bytes))
                throw new InvalidOperationException();
            Console.WriteLine("Upgrade: settings preserved through isolated load, save and reload. Source unchanged.");
        }
        catch (Exception ex)
        {
            // Do not forward paths, JSON fragments, keys, UIDs or parameters to console output.
            throw new InvalidOperationException($"Upgrade failed during {stage} ({ex.GetType().Name}).");
        }
    }

    private static JsonObject Snapshot(YMMKeyboardSettings settings) => JsonSerializer.SerializeToNode(new
    {
        settings.KnownDeviceUids,
        settings.RotarySensitivity,
        settings.UiButtonConfigs,
        settings.UiComboButtonConfigs,
        settings.DeviceButtonConfigs,
        settings.DeviceComboButtonConfigs
    })!.AsObject();

    private static void Check(JsonObject expected, JsonObject actual)
    {
        foreach (var field in Fields)
            if (expected[field] is null || !JsonNode.DeepEquals(expected[field], actual[field]))
                throw new InvalidDataException();
    }
}
