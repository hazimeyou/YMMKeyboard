using System.Collections;
using System.Reflection;
using System.Windows.Input;
using YMMKeyboardPlugin.Logging;

namespace YMMKeyboardPlugin.Actions;

public sealed class YmmShortcutCommandExecutor : IShortcutCommandExecutor
{
    private static readonly object cacheLock = new();
    private static IReadOnlyList<ShortcutCommandInfo>? cachedCommands;
    private static Type? cachedCommandSettingsType;
    private static Type? cachedCommandTypeEnumType;
    private static object? cachedDefaultInstance;

    public bool TryExecuteShortcutTap(ShortcutKeyStroke gesture, out string message, out string resolvedCommandName)
    {
        var shortcutText = BuildShortcutText(gesture);
        var command = ResolveCommand(shortcutText);
        if (command is null)
        {
            message = $"No YMM shortcut command matched: {shortcutText}";
            resolvedCommandName = string.Empty;
            return false;
        }

        if (!TryExecuteCommand(command.CommandTypeName, out message))
        {
            resolvedCommandName = string.Empty;
            return false;
        }

        resolvedCommandName = command.CommandTypeName;
        message = $"Shortcut command executed: {command.DisplayName} ({command.TextWithShortcut})";
        return true;
    }

    public bool TryExecuteShortcutSequence(IEnumerable<ShortcutKeyStroke> gestures, out string message, out string resolvedCommandName)
    {
        var executed = 0;
        var resolvedNames = new List<string>();
        foreach (var gesture in gestures)
        {
            if (!TryExecuteShortcutTap(gesture, out var tapMessage, out var commandName))
            {
                message = executed == 0
                    ? tapMessage
                    : $"Shortcut command sequence partially executed: {executed}";
                resolvedCommandName = string.Join(", ", resolvedNames);
                return false;
            }

            executed++;
            if (!string.IsNullOrWhiteSpace(commandName))
                resolvedNames.Add(commandName);
        }

        message = executed == 0
            ? "No YMM shortcut command matched."
            : $"Shortcut command sequence executed: {string.Join(", ", resolvedNames)}";
        resolvedCommandName = string.Join(", ", resolvedNames);
        return executed > 0;
    }

    public IReadOnlyList<ShortcutCommandInfo> GetAvailableCommands()
    {
        lock (cacheLock)
        {
            if (cachedCommands is not null)
                return cachedCommands;
        }

        var result = new List<ShortcutCommandInfo>();
        var commandSettingsType = ResolveCommandSettingsType();
        var commandTypeEnumType = ResolveCommandTypeEnumType();
        var defaultInstance = ResolveDefaultInstance(commandSettingsType);
        if (commandSettingsType is null || commandTypeEnumType is null || defaultInstance is null)
            return result;

        try
        {
            var keyConfigsProp = FindStaticOrInstanceProperty(commandSettingsType, "KeyConfigs");
            var keyConfigs = keyConfigsProp?.GetValue(defaultInstance) as IEnumerable;
            if (keyConfigs is null)
                return result;

            var indexer = FindIndexer(commandSettingsType, commandTypeEnumType);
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

                var textProp = routedCommand.GetType().GetProperty("Text", BindingFlags.Public | BindingFlags.Instance);
                var textWithShortcutProp = routedCommand.GetType().GetProperty("TextWithShortcut", BindingFlags.Public | BindingFlags.Instance);
                var displayName = textProp?.GetValue(routedCommand) as string ?? commandTypeName;
                var textWithShortcut = textWithShortcutProp?.GetValue(routedCommand) as string ?? displayName;

                result.Add(new ShortcutCommandInfo(commandTypeName, displayName, textWithShortcut));
            }
        }
        catch (Exception ex)
        {
            PluginLogger.Warn("YmmShortcutCommandExecutor", $"Failed to enumerate commands: {ex.Message}");
        }

        var sorted = result.OrderBy(c => c.DisplayName, StringComparer.OrdinalIgnoreCase).ToList();
        lock (cacheLock)
        {
            cachedCommands = sorted;
        }

        return sorted;
    }

    private ShortcutCommandInfo? ResolveCommand(string shortcutText)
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

    private static bool TryExecuteCommand(string commandTypeName, out string message)
    {
        message = string.Empty;
        var commandSettingsType = ResolveCommandSettingsType();
        var commandTypeEnumType = ResolveCommandTypeEnumType();
        var defaultInstance = ResolveDefaultInstance(commandSettingsType);
        if (commandSettingsType is null || commandTypeEnumType is null || defaultInstance is null)
        {
            message = "YMM command settings unavailable.";
            return false;
        }

        try
        {
            if (!Enum.IsDefined(commandTypeEnumType, commandTypeName))
            {
                message = $"YMM command not found: {commandTypeName}";
                return false;
            }

            var commandTypeValue = Enum.Parse(commandTypeEnumType, commandTypeName);
            var indexer = FindIndexer(commandSettingsType, commandTypeEnumType);
            var routedCommand = indexer?.GetValue(defaultInstance, new[] { commandTypeValue }) as ICommand;
            if (routedCommand is null)
            {
                message = $"YMM command not resolved: {commandTypeName}";
                return false;
            }

            if (routedCommand is RoutedCommand routedCommandEx)
            {
                if (!routedCommandEx.CanExecute(null, null))
                {
                    message = $"YMM command cannot execute: {commandTypeName}";
                    return false;
                }

                routedCommandEx.Execute(null, null);
            }
            else
            {
                if (!routedCommand.CanExecute(null))
                {
                    message = $"YMM command cannot execute: {commandTypeName}";
                    return false;
                }

                routedCommand.Execute(null);
            }

            PluginLogger.Info("YmmShortcutCommandExecutor", $"Executed YMM shortcut command: {commandTypeName}");
            return true;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            PluginLogger.Warn("YmmShortcutCommandExecutor", $"Execute failed for {commandTypeName}: {ex.Message}");
            return false;
        }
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

    private static PropertyInfo? FindIndexer(Type type, Type indexParamType)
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

    private static string BuildShortcutText(ShortcutKeyStroke gesture)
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
        var keyText = key == System.Windows.Input.Key.None ? $"0x{gesture.VirtualKey:X2}" : key.ToString();
        parts.Add(keyText);
        return string.Join("+", parts);
    }

    private static string ExtractShortcutText(string textWithShortcut)
    {
        if (string.IsNullOrWhiteSpace(textWithShortcut))
            return string.Empty;

        foreach (var (open, close) in new[]
                 {
                     ('(', ')'),
                     ('（', '）'),
                     ('[', ']'),
                     ('［', '］'),
                     ('【', '】'),
                 })
        {
            var openIndex = textWithShortcut.LastIndexOf(open);
            var closeIndex = textWithShortcut.LastIndexOf(close);
            if (openIndex >= 0 && closeIndex > openIndex)
                return textWithShortcut[(openIndex + 1)..closeIndex].Trim();
        }

        return textWithShortcut.Trim();
    }

    private static string NormalizeShortcutText(string shortcutText)
    {
        if (string.IsNullOrWhiteSpace(shortcutText))
            return string.Empty;

        var parts = shortcutText
            .Replace(" ", string.Empty)
            .Replace("　", string.Empty)
            .Replace("＋", "+")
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

public sealed record ShortcutCommandInfo(string CommandTypeName, string DisplayName, string TextWithShortcut);
