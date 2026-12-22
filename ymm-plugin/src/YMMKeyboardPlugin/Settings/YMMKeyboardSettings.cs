using System.Reflection;
using System.Runtime.Serialization;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.Json;
using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Actions;
using YMMKeyboardPlugin.Mapping;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Key;
using YMMKeyboardPlugin.Views;
using YukkuriMovieMaker.Plugin;

namespace YMMKeyboardPlugin.Settings
{
    [DataContract]
    public class ButtonConfig
    {
        [DataMember] public string ActionName { get; set; } = MappingConverter.NoneActionName;
        [DataMember] public string ActionCategory { get; set; } = string.Empty;
        [DataMember] public string ActionId { get; set; } = string.Empty;
        [DataMember] public string Parameter { get; set; } = string.Empty;
    }

    [DataContract]
    public class YMMKeyboardSettings : SettingsBase<YMMKeyboardSettings>
    {
        private static readonly Regex uidPattern = new("^[0-9a-fA-F]{8,64}$", RegexOptions.Compiled);
        private const string FormalHidVendorIdHex = "2E8A";
        private const string FormalHidProductIdHex = "4020";
        private const string FormalHidProductNameFilter = "";
        private const string LegacyFormalHidProductNameFilter = "YMMKeyboard RP2040";
        private const string FormalHidManufacturerFilter = "YMMKeyboard";
        private const int DefaultRotarySensitivity = 1;
        private const string SettingsDirectoryName = "settings";
        private const string SettingsFileName = "YMMKeyboardSettings.json";
        private const int CurrentSettingsVersion = 2;
        private static readonly object saveLock = new();
        private static readonly JsonSerializerOptions jsonSerializerOptions = new()
        {
            WriteIndented = true,
        };
        public static Func<string> SettingsDirectoryPathResolver { get; set; } = ResolveSettingsDirectoryPath;
        private bool loadFailed;
        private bool preserveOriginal;
        public bool NeedsMatrixReview { get; private set; }

        public void ConfirmMatrixLayout()
        {
            if (!NeedsMatrixReview || loadFailed) return;
            NeedsMatrixReview = false;
            if (!SaveToPluginDirectory()) NeedsMatrixReview = true;
        }

        private static bool HasAssignments(Dictionary<string, Dictionary<string, ButtonConfig>> configs)
            => configs.Values.Any(map => map.Values.Any(config =>
                !string.IsNullOrWhiteSpace(config.ActionId) ||
                (!string.IsNullOrWhiteSpace(config.ActionName) && config.ActionName != MappingConverter.NoneActionName)));

        private static bool hasShownLoadError;
        private static bool hasShownSaveError;
        private static bool runtimeLoggingEnabledCache;

        public static YMMKeyboardSettings Current { get; private set; } = new();
        public static bool IsRuntimeLoggingEnabled => runtimeLoggingEnabledCache;
        public static event Action<string>? ConnectionRequested;
        public static event Action<string>? DisconnectionRequested;
        public static event Action? SettingsLoaded;

        public override SettingsCategory Category => SettingsCategory.None;
        public override string Name => "キーボードプラグイン";
        public override bool HasSettingView => true;
        public override object? SettingView => new YMMKeyboardSettingsPanel(this);

        [DataMember] public string PortName { get; set; } = string.Empty;
        [DataMember] public ConnectionMode ConnectionMode { get; set; } = ConnectionMode.Hid;
        [DataMember] public string HidVendorIdHex { get; set; } = FormalHidVendorIdHex;
        [DataMember] public string HidProductIdHex { get; set; } = FormalHidProductIdHex;
        [DataMember] public string HidProductNameFilter { get; set; } = FormalHidProductNameFilter;
        [DataMember] public string HidManufacturerFilter { get; set; } = FormalHidManufacturerFilter;
        [DataMember] public List<string> StartupPortNames { get; set; } = new();
        [DataMember] public List<string> KnownDeviceUids { get; set; } = new();
        [DataMember] public int RotarySensitivity { get; set; } = DefaultRotarySensitivity;
        [DataMember] public bool RuntimeLoggingEnabled { get; set; }
        [DataMember] public Dictionary<string, ButtonConfig> UiButtonConfigs { get; set; } = new();
        [DataMember] public Dictionary<string, ButtonConfig> UiComboButtonConfigs { get; set; } = new();
        [DataMember] public Dictionary<string, Dictionary<string, ButtonConfig>> DeviceButtonConfigs { get; set; } = new();
        [DataMember] public Dictionary<string, Dictionary<string, ButtonConfig>> DeviceComboButtonConfigs { get; set; } = new();

        public YMMKeyboardSettings()
        {
            Current = this;
            LoadFromPluginDirectory();
            runtimeLoggingEnabledCache = RuntimeLoggingEnabled;
        }

        public override void Initialize()
        {
            Current = this;
            LoadFromPluginDirectory();
            NormalizeSettings();
            runtimeLoggingEnabledCache = RuntimeLoggingEnabled;
            SettingsLoaded?.Invoke();
        }

        public IReadOnlyList<string> GetKnownDeviceUids()
        {
            NormalizeSettings();
            return KnownDeviceUids.ToArray();
        }

        public IReadOnlyList<string> GetStartupPortNames()
        {
            NormalizeSettings();
            return StartupPortNames.ToArray();
        }

        public string GetSettingsFilePath()
        {
            return Path.Combine(GetSettingsDirectoryPath(), SettingsFileName);
        }

        public void RegisterKnownDeviceUid(string uid)
        {
            if (!IsValidUid(uid))
                return;

            uid = uid.Trim().ToLowerInvariant();

            var added = false;
            if (!KnownDeviceUids.Contains(uid, StringComparer.OrdinalIgnoreCase))
            {
                KnownDeviceUids.Add(uid);
                added = true;
            }

            EnsureDeviceDefaults(uid);
            EnsureDeviceComboStore(uid);

            if (added && !NeedsMatrixReview && !preserveOriginal)
                SaveToPluginDirectory();
        }

        public ButtonConfig GetUiButtonConfig(string switchName)
        {
            NormalizeSettings();
            EnsureUiDefault(switchName);
            return UiButtonConfigs[switchName];
        }

        public void SetUiButtonConfig(string switchName, ButtonConfig config)
        {
            EnsureUiDefault(switchName);
            UiButtonConfigs[switchName] = config;
            SaveToPluginDirectory();
        }

        public ButtonConfig GetUiComboButtonConfig(string combinationKey)
        {
            NormalizeSettings();
            return UiComboButtonConfigs.TryGetValue(combinationKey, out var config)
                ? config
                : new ButtonConfig();
        }

        public void SetUiComboButtonConfig(string combinationKey, ButtonConfig config)
        {
            if (string.IsNullOrWhiteSpace(combinationKey))
                return;

            UiComboButtonConfigs[combinationKey] = config;
            SaveToPluginDirectory();
        }

        public ButtonConfig GetDeviceButtonConfig(string uid, string switchName)
        {
            RegisterKnownDeviceUid(uid);
            EnsureDeviceDefaults(uid);
            return DeviceButtonConfigs[uid][switchName];
        }

        public void SetDeviceButtonConfig(string uid, string switchName, ButtonConfig config)
        {
            RegisterKnownDeviceUid(uid);
            DeviceButtonConfigs[uid][switchName] = config;
            SaveToPluginDirectory();
        }

        public ButtonConfig GetDeviceComboButtonConfig(string uid, string combinationKey)
        {
            RegisterKnownDeviceUid(uid);
            EnsureDeviceComboStore(uid);
            return DeviceComboButtonConfigs[uid].TryGetValue(combinationKey, out var config)
                ? config
                : new ButtonConfig();
        }

        public void SetDeviceComboButtonConfig(string uid, string combinationKey, ButtonConfig config)
        {
            if (string.IsNullOrWhiteSpace(combinationKey))
                return;

            RegisterKnownDeviceUid(uid);
            EnsureDeviceComboStore(uid);
            DeviceComboButtonConfigs[uid][combinationKey] = config;
            SaveToPluginDirectory();
        }

        public void UpdatePortName(string portName)
        {
            PortName = portName;
            SaveToPluginDirectory();
        }

        public void UpdateConnectionMode(ConnectionMode mode)
        {
            ConnectionMode = mode;
            SaveToPluginDirectory();
        }

        public void UpdateRotarySensitivity(int sensitivity)
        {
            RotarySensitivity = ClampRotarySensitivity(sensitivity);
            SaveToPluginDirectory();
        }

        public void UpdateRuntimeLoggingEnabled(bool enabled)
        {
            RuntimeLoggingEnabled = enabled;
            runtimeLoggingEnabledCache = enabled;
            SaveToPluginDirectory();
        }

        public void UpdateHidFilter(string vendorIdHex, string productIdHex, string productNameFilter, string manufacturerFilter)
        {
            HidVendorIdHex = NormalizeHex(vendorIdHex);
            HidProductIdHex = NormalizeHex(productIdHex);
            HidProductNameFilter = (productNameFilter ?? string.Empty).Trim();
            HidManufacturerFilter = (manufacturerFilter ?? string.Empty).Trim();
            SaveToPluginDirectory();
        }

        public int? GetHidVendorId() => TryParseHex16(HidVendorIdHex);

        public int? GetHidProductId() => TryParseHex16(HidProductIdHex);

        public void AddStartupPort(string portName)
        {
            if (string.IsNullOrWhiteSpace(portName))
                return;

            if (!StartupPortNames.Contains(portName, StringComparer.OrdinalIgnoreCase))
            {
                StartupPortNames.Add(portName);
                SaveToPluginDirectory();
            }
        }

        public void RemoveStartupPort(string portName)
        {
            var existing = StartupPortNames.FirstOrDefault(name => string.Equals(name, portName, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                StartupPortNames.Remove(existing);
                SaveToPluginDirectory();
            }
        }

        public void RequestConnection()
        {
            if (!string.IsNullOrWhiteSpace(PortName))
                ConnectionRequested?.Invoke(PortName);
        }

        public void RequestDisconnection()
        {
            if (!string.IsNullOrWhiteSpace(PortName))
                DisconnectionRequested?.Invoke(PortName);
        }

        private void LoadFromPluginDirectory()
        {
            try
            {
                var path = GetSettingsFilePath();
                if (!File.Exists(path))
                {
                    NormalizeSettings();
                    return;
                }

                var json = File.ReadAllText(path);
                var data = JsonSerializer.Deserialize<PersistedSettings>(json);
                if (data is null || data.SettingsVersion > CurrentSettingsVersion)
                    throw new InvalidDataException("Unsupported settings file. Saving disabled.");

                if (data.SettingsVersion <= 0)
                    data.SettingsVersion = 1;

                PortName = data.PortName ?? string.Empty;
                ConnectionMode = data.ConnectionMode;
                HidVendorIdHex = data.HidVendorIdHex ?? string.Empty;
                HidProductIdHex = data.HidProductIdHex ?? string.Empty;
                HidProductNameFilter = data.HidProductNameFilter ?? string.Empty;
                HidManufacturerFilter = data.HidManufacturerFilter ?? string.Empty;
                StartupPortNames = data.StartupPortNames ?? new();
                KnownDeviceUids = data.KnownDeviceUids ?? new();
                RotarySensitivity = data.RotarySensitivity;
                RuntimeLoggingEnabled = data.RuntimeLoggingEnabled;
                UiButtonConfigs = data.UiButtonConfigs ?? new();
                UiComboButtonConfigs = data.UiComboButtonConfigs ?? new();
                DeviceButtonConfigs = data.DeviceButtonConfigs ?? new();
                DeviceComboButtonConfigs = data.DeviceComboButtonConfigs ?? new();
                NeedsMatrixReview = !data.MatrixLayoutConfirmed &&
                    (HasAssignments(DeviceButtonConfigs) || HasAssignments(DeviceComboButtonConfigs));
                preserveOriginal = !data.MatrixLayoutConfirmed;
                MigrateSettings(data.SettingsVersion);
                loadFailed = false;
                NormalizeSettings();
                runtimeLoggingEnabledCache = RuntimeLoggingEnabled;
            }
            catch (Exception ex)
            {
                loadFailed = true;
                Debug.WriteLine($"[YMMKeyboardSettings] Load failed: {ex}");
                PluginLogger.Error("YMMKeyboardSettings", "Load failed.", ex);
                YMMKeyboardLogger.Exception("SettingsLoadFailed", ex);
                if (!hasShownLoadError)
                {
                    hasShownLoadError = true;
                    MessageBox.Show($"設定の読み込みに失敗しました。\n{ex.Message}", "キーボード設定");
                }
            }
        }

        private bool SaveToPluginDirectory()
        {
            if (loadFailed) return false;
            string? tempFilePath = null;
            string? backupFilePath = null;

            try
            {
                NormalizeSettings();
                PersistedSettings data;
                string settingsFilePath;

                lock (saveLock)
                {
                    var directory = GetSettingsDirectoryPath();
                    Directory.CreateDirectory(directory);
                    settingsFilePath = GetSettingsFilePath();
                    tempFilePath = settingsFilePath + $".tmp.{Guid.NewGuid():N}";

                    data = new PersistedSettings
                    {
                        SettingsVersion = CurrentSettingsVersion,
                        MatrixLayoutConfirmed = !NeedsMatrixReview,
                        PortName = PortName,
                        ConnectionMode = ConnectionMode,
                        HidVendorIdHex = HidVendorIdHex,
                        HidProductIdHex = HidProductIdHex,
                        HidProductNameFilter = HidProductNameFilter,
                        HidManufacturerFilter = HidManufacturerFilter,
                        StartupPortNames = StartupPortNames.ToList(),
                        KnownDeviceUids = KnownDeviceUids.ToList(),
                        RotarySensitivity = RotarySensitivity,
                        RuntimeLoggingEnabled = RuntimeLoggingEnabled,
                        UiButtonConfigs = CloneConfigs(UiButtonConfigs),
                        UiComboButtonConfigs = CloneConfigs(UiComboButtonConfigs),
                        DeviceButtonConfigs = CloneNestedConfigs(DeviceButtonConfigs),
                        DeviceComboButtonConfigs = CloneNestedConfigs(DeviceComboButtonConfigs),
                    };

                    var json = JsonSerializer.Serialize(data, jsonSerializerOptions);
                    using (var stream = new FileStream(tempFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
                    using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
                    {
                        writer.Write(json);
                        writer.Flush();
                        stream.Flush(flushToDisk: true);
                    }

                    if (File.Exists(settingsFilePath))
                    {
                        if (preserveOriginal)
                        {
                            File.Copy(settingsFilePath, settingsFilePath + $".pre-r1.{Guid.NewGuid():N}");
                            preserveOriginal = false;
                        }
                        backupFilePath = settingsFilePath + $".bak.{Guid.NewGuid():N}";

                        File.Replace(tempFilePath, settingsFilePath, backupFilePath, ignoreMetadataErrors: true);
                    }
                    else
                    {
                        File.Move(tempFilePath, settingsFilePath);
                    }

                    if (!string.IsNullOrWhiteSpace(backupFilePath) && File.Exists(backupFilePath))
                        File.Delete(backupFilePath);
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[YMMKeyboardSettings] Save failed: {ex}");
                PluginLogger.Error("YMMKeyboardSettings", "Save failed.", ex);
                YMMKeyboardLogger.Exception("SettingsSaveFailed", ex);
                if (!hasShownSaveError)
                {
                    hasShownSaveError = true;
                    MessageBox.Show($"設定の保存に失敗しました。\n{ex.Message}", "キーボード設定");
                }
                return false;
            }
            finally
            {
                try
                {
                    if (!string.IsNullOrWhiteSpace(tempFilePath) && File.Exists(tempFilePath))
                        File.Delete(tempFilePath);
                }
                catch
                {
                    // Best-effort cleanup only.
                }

                try
                {
                    if (!string.IsNullOrWhiteSpace(backupFilePath) && File.Exists(backupFilePath))
                        File.Delete(backupFilePath);
                }
                catch
                {
                    // Best-effort cleanup only.
                }
            }
        }

        private string GetSettingsDirectoryPath()
        {
            return SettingsDirectoryPathResolver();
        }

        private static string ResolveSettingsDirectoryPath()
        {
            var assemblyDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)
                ?? AppContext.BaseDirectory;
            return Path.Combine(assemblyDirectory, SettingsDirectoryName);
        }

        private void NormalizeSettings()
        {
            HidVendorIdHex = NormalizeHex(HidVendorIdHex);
            if (string.IsNullOrWhiteSpace(HidVendorIdHex))
                HidVendorIdHex = FormalHidVendorIdHex;
            HidProductIdHex = NormalizeHex(HidProductIdHex);
            if (string.IsNullOrWhiteSpace(HidProductIdHex))
                HidProductIdHex = FormalHidProductIdHex;
            HidProductNameFilter = (HidProductNameFilter ?? string.Empty).Trim();
            HidManufacturerFilter = (HidManufacturerFilter ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(HidManufacturerFilter))
                HidManufacturerFilter = FormalHidManufacturerFilter;

            if (string.Equals(HidVendorIdHex, FormalHidVendorIdHex, StringComparison.OrdinalIgnoreCase)
                && string.Equals(HidProductIdHex, FormalHidProductIdHex, StringComparison.OrdinalIgnoreCase)
                && string.Equals(HidManufacturerFilter, FormalHidManufacturerFilter, StringComparison.OrdinalIgnoreCase)
                && string.Equals(HidProductNameFilter, LegacyFormalHidProductNameFilter, StringComparison.OrdinalIgnoreCase))
            {
                HidProductNameFilter = FormalHidProductNameFilter;
            }

            RotarySensitivity = ClampRotarySensitivity(RotarySensitivity);

            StartupPortNames = StartupPortNames
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            KnownDeviceUids = KnownDeviceUids
                .Where(IsValidUid)
                .Select(uid => uid.Trim().ToLowerInvariant())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            DeviceButtonConfigs = DeviceButtonConfigs
                .Where(pair => IsValidUid(pair.Key))
                .ToDictionary(pair => pair.Key.Trim().ToLowerInvariant(), pair => pair.Value, StringComparer.OrdinalIgnoreCase);

            DeviceComboButtonConfigs = DeviceComboButtonConfigs
                .Where(pair => IsValidUid(pair.Key))
                .ToDictionary(pair => pair.Key.Trim().ToLowerInvariant(), pair => pair.Value, StringComparer.OrdinalIgnoreCase);

            UiComboButtonConfigs = UiComboButtonConfigs
                .Where(pair => !string.IsNullOrWhiteSpace(pair.Key))
                .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase);

            NormalizeActionConfigs(UiButtonConfigs);
            NormalizeActionConfigs(UiComboButtonConfigs);

            foreach (var item in SwitchLayout.All)
                EnsureUiDefault(item.SwitchName);

            foreach (var uid in KnownDeviceUids)
            {
                EnsureDeviceDefaults(uid);
                EnsureDeviceComboStore(uid);
                NormalizeActionConfigs(DeviceButtonConfigs[uid]);
                NormalizeActionConfigs(DeviceComboButtonConfigs[uid]);
            }

            runtimeLoggingEnabledCache = RuntimeLoggingEnabled;
        }

        private static void NormalizeActionConfigs(Dictionary<string, ButtonConfig> configs)
        {
            foreach (var pair in configs)
            {
                NormalizeButtonConfig(pair.Value);
            }
        }

        private static void NormalizeButtonConfig(ButtonConfig config)
        {
            if (ActionCatalog.ParseCategory(config.ActionCategory) == ActionCategory.ToolBox)
                return;
            config.ActionName = MappingConverter.NormalizeActionName(config.ActionName);

            if (string.Equals(config.ActionName, MappingConverter.NoneActionName, StringComparison.OrdinalIgnoreCase))
            {
                config.ActionCategory = string.Empty;
                config.ActionId = string.Empty;
                return;
            }

            var definition = ActionCatalog.Resolve(config) ?? ActionCatalog.FindByLegacyName(config.ActionName);
            if (definition is null)
                return;

            config.ActionCategory = definition.Category.ToString();
            config.ActionId = definition.Id;
            config.ActionName = definition.DisplayName;
        }

        private static bool IsValidUid(string? uid)
        {
            var normalized = uid?.Trim();
            return !string.IsNullOrWhiteSpace(normalized) && uidPattern.IsMatch(normalized);
        }

        private static int? TryParseHex16(string? hex)
        {
            if (string.IsNullOrWhiteSpace(hex))
                return null;

            var s = NormalizeHex(hex);
            return int.TryParse(s, System.Globalization.NumberStyles.HexNumber, null, out var value) ? value : null;
        }

        private static string NormalizeHex(string? hex)
        {
            if (string.IsNullOrWhiteSpace(hex))
                return string.Empty;

            var s = hex.Trim();
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                s = s[2..];
            return s.ToUpperInvariant();
        }

        private static int ClampRotarySensitivity(int sensitivity)
        {
            return sensitivity switch
            {
                <= 1 => 1,
                2 => 2,
                3 => 3,
                >= 4 => 4,
            };
        }

        private void EnsureUiDefault(string switchName)
        {
            if (!UiButtonConfigs.ContainsKey(switchName))
                UiButtonConfigs[switchName] = new ButtonConfig();
        }

        private void EnsureDeviceDefaults(string uid)
        {
            if (!DeviceButtonConfigs.TryGetValue(uid, out var configs))
            {
                configs = new Dictionary<string, ButtonConfig>(StringComparer.OrdinalIgnoreCase);
                DeviceButtonConfigs[uid] = configs;
            }

            foreach (var item in SwitchLayout.All)
            {
                if (!configs.ContainsKey(item.SwitchName))
                    configs[item.SwitchName] = new ButtonConfig();
            }
        }

        private void EnsureDeviceComboStore(string uid)
        {
            if (!DeviceComboButtonConfigs.ContainsKey(uid))
                DeviceComboButtonConfigs[uid] = new Dictionary<string, ButtonConfig>(StringComparer.OrdinalIgnoreCase);
        }

        private static Dictionary<string, ButtonConfig> CloneConfigs(Dictionary<string, ButtonConfig> source)
        {
            return source.ToDictionary(
                pair => pair.Key,
                pair => new ButtonConfig
                {
                    ActionName = pair.Value.ActionName,
                    ActionCategory = pair.Value.ActionCategory,
                    ActionId = pair.Value.ActionId,
                    Parameter = pair.Value.Parameter,
                },
                StringComparer.OrdinalIgnoreCase);
        }

        private static Dictionary<string, Dictionary<string, ButtonConfig>> CloneNestedConfigs(
            Dictionary<string, Dictionary<string, ButtonConfig>> source)
        {
            return source.ToDictionary(
                pair => pair.Key,
                pair => CloneConfigs(pair.Value),
                StringComparer.OrdinalIgnoreCase);
        }

        private class PersistedSettings
        {
            public int SettingsVersion { get; set; } = CurrentSettingsVersion;
            public string? PortName { get; set; }
            public ConnectionMode ConnectionMode { get; set; } = ConnectionMode.Com;
            public string? HidVendorIdHex { get; set; }
            public string? HidProductIdHex { get; set; }
            public string? HidProductNameFilter { get; set; }
            public string? HidManufacturerFilter { get; set; }
            public List<string>? StartupPortNames { get; set; }
            public List<string>? KnownDeviceUids { get; set; }
            public bool MatrixLayoutConfirmed { get; set; }
            public int RotarySensitivity { get; set; } = 2; // missing field in older files
            public bool RuntimeLoggingEnabled { get; set; }
            public Dictionary<string, ButtonConfig>? UiButtonConfigs { get; set; }
            public Dictionary<string, ButtonConfig>? UiComboButtonConfigs { get; set; }
            public Dictionary<string, Dictionary<string, ButtonConfig>>? DeviceButtonConfigs { get; set; }
            public Dictionary<string, Dictionary<string, ButtonConfig>>? DeviceComboButtonConfigs { get; set; }
        }

        private void MigrateSettings(int settingsVersion)
        {
            if (settingsVersion >= CurrentSettingsVersion)
                return;

            PluginLogger.Info("YMMKeyboardSettings", $"Migrating settings from v{settingsVersion} to v{CurrentSettingsVersion}.");
            // Persist the upgraded schema only on an explicit save.
        }
    }
}




