using YMMKeyboardPlugin.Key;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Settings;

namespace YMMKeyboardPlugin.Mapping;

/// <summary>
/// Resolves one normalized physical-key event to its persisted action mapping.
/// It does not execute actions or update settings.
/// </summary>
internal sealed class MappingResolver
{
    private readonly Func<string, string, ButtonConfig?> singleMappingProvider;
    private readonly Func<string, string, ButtonConfig?> comboMappingProvider;

    public MappingResolver()
        : this(FindDeviceMapping, FindDeviceComboMapping)
    {
    }

    internal MappingResolver(
        Func<string, string, ButtonConfig?> singleMappingProvider,
        Func<string, string, ButtonConfig?>? comboMappingProvider = null)
    {
        this.singleMappingProvider = singleMappingProvider;
        this.comboMappingProvider = comboMappingProvider ?? ((_, _) => null);
    }

    public ActionRequest? ResolveSingle(KeyEvent input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (!input.IsPressed || string.IsNullOrWhiteSpace(input.Uid))
            return null;

        if (!SwitchLayout.TryGetSwitchName(input.SwitchId, out var switchName))
            return null;

        var config = singleMappingProvider(input.Uid, switchName);
        return CreateRequest(config, switchName, input.Uid, input);
    }

    public ActionRequest? ResolveCombo(string uid, string combinationKey, KeyEvent input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (string.IsNullOrWhiteSpace(uid) || string.IsNullOrWhiteSpace(combinationKey))
            return null;

        var config = comboMappingProvider(uid, combinationKey);
        return CreateRequest(config, combinationKey, uid, input);
    }

    private static ActionRequest? CreateRequest(
        ButtonConfig? config,
        string switchName,
        string sourceName,
        KeyEvent input)
    {
        if (config is null
            || string.IsNullOrWhiteSpace(config.ActionName)
            || string.Equals(config.ActionName, MappingConverter.NoneActionName, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return ActionRequest.FromConfig(config, switchName, sourceName, input);
    }

    private static ButtonConfig? FindDeviceMapping(string uid, string switchName)
    {
        return YMMKeyboardSettings.Current.DeviceButtonConfigs.TryGetValue(uid, out var mappings)
            && mappings.TryGetValue(switchName, out var config)
                ? config
                : null;
    }

    private static ButtonConfig? FindDeviceComboMapping(string uid, string combinationKey)
    {
        return YMMKeyboardSettings.Current.DeviceComboButtonConfigs.TryGetValue(uid, out var mappings)
            && mappings.TryGetValue(combinationKey, out var config)
                ? config
                : null;
    }
}
