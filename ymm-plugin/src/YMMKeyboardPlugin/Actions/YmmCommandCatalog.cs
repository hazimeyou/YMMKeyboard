using System.Collections;
using System.Reflection;
using System.Windows.Input;
using WpfKey = System.Windows.Input.Key;
using YMMKeyboardPlugin.Logging;

namespace YMMKeyboardPlugin.Actions;

public sealed class YmmCommandCatalog : IYmmCommandCatalog
{
    private static readonly IReadOnlyDictionary<string, string[]> commandAliases = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        ["再生/一時停止"] = new[] { "再生/一時停止", "PlayPause" },
        ["コピー"] = new[] { "コピー", "Copy", "CopyItem", "TimelineCopy", "EditorCopy", "ClipboardCopy" },
        ["貼り付け"] = new[] { "貼り付け", "Paste", "PasteItem", "TimelinePaste", "EditorPaste", "ClipboardPaste" },
    };

    private static readonly object cacheLock = new();
    private static IReadOnlyList<YmmCommandInfo>? cachedCommands;
    private static Type? cachedCommandSettingsType;
    private static Type? cachedCommandTypeEnumType;
    private static object? cachedDefaultInstance;

    internal static Func<IReadOnlyList<YmmCommandInfo>> AvailableCommandsProvider { get; set; } = EnumerateAvailableCommands;

    public IReadOnlyList<YmmCommandInfo> GetAvailableCommands() => AvailableCommandsProvider();

    public YmmCommandInfo? ResolveByRequestedName(string requestedCommandName)
    {
        foreach (var candidate in GetRequestedCandidates(requestedCommandName))
        {
            var normalizedCandidate = NormalizeShortcutText(candidate);
            foreach (var command in GetAvailableCommands())
            {
                if (NameMatches(command, candidate, normalizedCandidate))
                    return command;
            }
        }

        return null;
    }

    public YmmCommandInfo? ResolveByShortcutText(string shortcutText)
    {
        var normalizedShortcut = NormalizeShortcutText(shortcutText);
        if (string.IsNullOrWhiteSpace(normalizedShortcut))
            return null;

        foreach (var command in GetAvailableCommands())
        {
            var candidate = NormalizeShortcutText(ExtractShortcutText(command.TextWithShortcut));
            if (string.Equals(candidate, normalizedShortcut, StringComparison.OrdinalIgnoreCase))
                return command;

            var displayCandidate = NormalizeShortcutText(command.TextWithShortcut);
            if (string.Equals(displayCandidate, normalizedShortcut, StringComparison.OrdinalIgnoreCase))
                return command;
        }

        return null;
    }

    public IReadOnlyList<string> GetRequestedCandidates(string requestedCommandName)
    {
        var values = new List<string>();
        AddCandidate(values, requestedCommandName);

        foreach (var pair in commandAliases)
        {
            if (!pair.Value.Any(alias => string.Equals(alias, requestedCommandName, StringComparison.OrdinalIgnoreCase)))
                continue;

            foreach (var alias in pair.Value)
                AddCandidate(values, alias);
        }

        return values;
    }

    public IReadOnlyList<string> FindNearCandidates(string requestedCommandName, IReadOnlyList<string> requestedCandidates)
    {
        var values = new List<string>();
        var hintTerms = BuildHintTerms(requestedCommandName, requestedCandidates);

        foreach (var command in GetAvailableCommands())
        {
            if (!CommandLooksRelated(command, hintTerms))
                continue;

            AddCandidate(values, FormatCandidate(command));
        }

        return values;
    }

    internal static bool TryGetCommandRuntime(out Type? commandSettingsType, out Type? commandTypeEnumType, out object? defaultInstance)
    {
        commandSettingsType = ResolveCommandSettingsType();
        commandTypeEnumType = ResolveCommandTypeEnumType();
        defaultInstance = ResolveDefaultInstance(commandSettingsType);
        return commandSettingsType is not null && commandTypeEnumType is not null && defaultInstance is not null;
    }

    internal static PropertyInfo? FindIndexer(Type type, Type indexParamType)
    {
        var current = type;
        while (current is not null)
        {
            foreach (var prop in current.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                var indexParams = prop.GetIndexParameters();
                if (indexParams.Length == 1 && indexParams[0].ParameterType == indexParamType)
                    return prop;
            }

            current = current.BaseType;
        }

        return null;
    }

    internal static string BuildShortcutText(ShortcutKeyStroke gesture)
    {
        var parts = new List<string>();
        if (gesture.Modifiers.HasFlag(ModifierKeys.Control))
            parts.Add("Ctrl");
        if (gesture.Modifiers.HasFlag(ModifierKeys.Shift))
            parts.Add("Shift");
        if (gesture.Modifiers.HasFlag(ModifierKeys.Alt))
            parts.Add("Alt");
        if (gesture.Modifiers.HasFlag(ModifierKeys.Windows))
            parts.Add("Win");

        var key = KeyInterop.KeyFromVirtualKey(gesture.VirtualKey);
        var keyText = key == WpfKey.None ? $"0x{gesture.VirtualKey:X2}" : key.ToString();
        parts.Add(keyText);
        return string.Join("+", parts);
    }

    internal static string FormatCandidate(YmmCommandInfo command)
        => $"{command.DisplayName} ({command.CommandTypeName})";

    private static IReadOnlyList<YmmCommandInfo> EnumerateAvailableCommands()
    {
        lock (cacheLock)
        {
            if (cachedCommands is not null)
                return cachedCommands;
        }

        var result = new List<YmmCommandInfo>();
        if (!TryGetCommandRuntime(out var commandSettingsType, out var commandTypeEnumType, out var defaultInstance))
            return result;

        try
        {
            var keyConfigsProp = FindStaticOrInstanceProperty(commandSettingsType!, "KeyConfigs");
            var keyConfigs = keyConfigsProp?.GetValue(defaultInstance) as IEnumerable;
            if (keyConfigs is null)
                return result;

            var indexer = FindIndexer(commandSettingsType!, commandTypeEnumType!);
            if (indexer is null)
                return result;

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var keyConfig in keyConfigs)
            {
                var commandTypeProp = keyConfig.GetType().GetProperty("CommandType", BindingFlags.Public | BindingFlags.Instance);
                var commandTypeValue = commandTypeProp?.GetValue(keyConfig);
                if (commandTypeValue is null)
                    continue;

                var commandTypeName = commandTypeValue.ToString();
                if (string.IsNullOrWhiteSpace(commandTypeName) || commandTypeName == "None" || !seen.Add(commandTypeName))
                    continue;

                var routedCommand = indexer.GetValue(defaultInstance, new[] { commandTypeValue });
                if (routedCommand is null)
                    continue;

                var routedCommandType = routedCommand.GetType();
                var textProp = routedCommandType.GetProperty("Text", BindingFlags.Public | BindingFlags.Instance);
                var textWithShortcutProp = routedCommandType.GetProperty("TextWithShortcut", BindingFlags.Public | BindingFlags.Instance);
                var nameProp = routedCommandType.GetProperty("Name", BindingFlags.Public | BindingFlags.Instance);
                var displayName = textProp?.GetValue(routedCommand) as string ?? commandTypeName;
                var textWithShortcut = textWithShortcutProp?.GetValue(routedCommand) as string ?? displayName;
                var routedCommandName = nameProp?.GetValue(routedCommand) as string ?? string.Empty;

                result.Add(new YmmCommandInfo
                {
                    CommandTypeName = commandTypeName,
                    DisplayName = displayName,
                    TextWithShortcut = textWithShortcut,
                    RoutedCommandName = routedCommandName,
                    RoutedCommandText = displayName,
                });
            }
        }
        catch (Exception ex)
        {
            PluginLogger.Warn("YmmCommandCatalog", $"Failed to enumerate commands: {ex.Message}");
        }

        var sorted = result.OrderBy(c => c.DisplayName, StringComparer.OrdinalIgnoreCase).ToList();
        lock (cacheLock)
        {
            cachedCommands = sorted;
        }

        return sorted;
    }

    private static bool NameMatches(YmmCommandInfo command, string requestedCommandName, string normalizedRequested)
    {
        if (string.Equals(command.CommandTypeName, requestedCommandName, StringComparison.OrdinalIgnoreCase))
            return true;

        if (string.Equals(command.DisplayName, requestedCommandName, StringComparison.OrdinalIgnoreCase))
            return true;

        if (string.Equals(command.RoutedCommandName, requestedCommandName, StringComparison.OrdinalIgnoreCase))
            return true;

        if (string.Equals(command.RoutedCommandText, requestedCommandName, StringComparison.OrdinalIgnoreCase))
            return true;

        if (string.Equals(NormalizeShortcutText(command.TextWithShortcut), normalizedRequested, StringComparison.OrdinalIgnoreCase))
            return true;

        if (string.Equals(NormalizeShortcutText(ExtractShortcutText(command.TextWithShortcut)), normalizedRequested, StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }

    private static bool CommandLooksRelated(YmmCommandInfo command, IReadOnlyList<string> hintTerms)
    {
        return CommandLooksRelated(command.CommandTypeName, hintTerms)
            || CommandLooksRelated(command.DisplayName, hintTerms)
            || CommandLooksRelated(command.TextWithShortcut, hintTerms)
            || CommandLooksRelated(command.RoutedCommandName, hintTerms)
            || CommandLooksRelated(command.RoutedCommandText, hintTerms);
    }

    private static bool CommandLooksRelated(string value, IReadOnlyList<string> hintTerms)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        return hintTerms.Any(term => value.Contains(term, StringComparison.OrdinalIgnoreCase));
    }

    private static string[] BuildHintTerms(string requestedCommandName, IReadOnlyList<string> requestedCandidates)
    {
        var values = new List<string>();
        foreach (var candidate in requestedCandidates)
            AddHint(values, candidate);

        if (requestedCommandName.Contains("コピー", StringComparison.OrdinalIgnoreCase))
        {
            AddHint(values, "copy");
            AddHint(values, "clipboard");
            AddHint(values, "cut");
        }
        else if (requestedCommandName.Contains("貼り付け", StringComparison.OrdinalIgnoreCase))
        {
            AddHint(values, "paste");
            AddHint(values, "clipboard");
        }

        return values.ToArray();
    }

    private static void AddHint(List<string> values, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return;

        if (!values.Contains(value, StringComparer.OrdinalIgnoreCase))
            values.Add(value);
    }

    private static void AddCandidate(List<string> values, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return;

        if (!values.Contains(value, StringComparer.OrdinalIgnoreCase))
            values.Add(value);
    }

    private static Type? ResolveCommandSettingsType()
    {
        lock (cacheLock)
        {
            if (cachedCommandSettingsType is not null)
                return cachedCommandSettingsType;
        }

        var directTypeNames = new[]
        {
            "YukkuriMovieMaker.Settings.CommandSettings, YukkuriMovieMaker.Settings",
            "YukkuriMovieMaker.Settings.CommandSettings, YukkuriMovieMaker.Plugin",
            "YukkuriMovieMaker.Settings.CommandSettings, YukkuriMovieMaker",
        };

        foreach (var typeName in directTypeNames)
        {
            var type = Type.GetType(typeName, throwOnError: false);
            if (type is null)
                continue;

            lock (cacheLock)
            {
                cachedCommandSettingsType = type;
            }

            return type;
        }

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types.Where(t => t is not null).Select(t => t!).ToArray();
            }
            catch
            {
                continue;
            }

            var type = types.FirstOrDefault(t => t.FullName == "YukkuriMovieMaker.Settings.CommandSettings");
            if (type is null)
                continue;

            lock (cacheLock)
            {
                cachedCommandSettingsType = type;
            }

            return type;
        }

        return null;
    }

    private static Type? ResolveCommandTypeEnumType()
    {
        lock (cacheLock)
        {
            if (cachedCommandTypeEnumType is not null)
                return cachedCommandTypeEnumType;
        }

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types.Where(t => t is not null).Select(t => t!).ToArray();
            }
            catch
            {
                continue;
            }

            var type = types.FirstOrDefault(t => t.FullName == "YukkuriMovieMaker.Settings.CommandType");
            if (type is null)
                continue;

            lock (cacheLock)
            {
                cachedCommandTypeEnumType = type;
            }

            return type;
        }

        return null;
    }

    private static object? ResolveDefaultInstance(Type? commandSettingsType)
    {
        if (commandSettingsType is null)
            return null;

        lock (cacheLock)
        {
            if (cachedDefaultInstance is not null)
                return cachedDefaultInstance;
        }

        var defaultProp = FindStaticProperty(commandSettingsType, "Default");
        var instance = defaultProp?.GetValue(null);
        if (instance is not null)
        {
            lock (cacheLock)
            {
                cachedDefaultInstance = instance;
            }
        }

        return instance;
    }

    private static PropertyInfo? FindStaticProperty(Type type, string name)
    {
        var current = type;
        while (current is not null)
        {
            var prop = current.GetProperty(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
            if (prop is not null)
                return prop;
            current = current.BaseType;
        }

        return null;
    }

    private static PropertyInfo? FindStaticOrInstanceProperty(Type type, string name)
    {
        var current = type;
        while (current is not null)
        {
            var prop = current.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
            if (prop is not null)
                return prop;
            current = current.BaseType;
        }

        return null;
    }

    internal static string ExtractShortcutText(string textWithShortcut)
    {
        if (string.IsNullOrWhiteSpace(textWithShortcut))
            return string.Empty;

        foreach (var (open, close) in new[]
                 {
                     ('(', ')'),
                     ('（', '）'),
                     ('[', ']'),
                     ('［', '］'),
                 })
        {
            var openIndex = textWithShortcut.LastIndexOf(open);
            var closeIndex = textWithShortcut.LastIndexOf(close);
            if (openIndex >= 0 && closeIndex > openIndex)
                return textWithShortcut[(openIndex + 1)..closeIndex].Trim();
        }

        return textWithShortcut.Trim();
    }

    internal static string NormalizeShortcutText(string shortcutText)
    {
        if (string.IsNullOrWhiteSpace(shortcutText))
            return string.Empty;

        var parts = shortcutText
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(NormalizeShortcutPart)
            .Where(part => !string.IsNullOrWhiteSpace(part))
            .ToArray();

        return string.Join("+", parts);
    }

    private static string NormalizeShortcutPart(string part)
    {
        var normalized = part.Trim();
        return normalized.ToLowerInvariant() switch
        {
            "control" => "ctrl",
            "windows" => "win",
            "spacebar" => "space",
            _ => normalized.ToUpperInvariant() switch
            {
                "CTRL" => "ctrl",
                "SHIFT" => "shift",
                "ALT" => "alt",
                "WIN" => "win",
                _ => normalized.Length == 1 ? normalized.ToUpperInvariant() : normalized,
            }
        };
    }
}
