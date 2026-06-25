using System.Collections;
using System.Reflection;
using System.Windows.Input;
using WpfKey = System.Windows.Input.Key;
using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

public sealed class YmmShortcutCommandExecutor : IShortcutCommandExecutor
{
    private static readonly IReadOnlyDictionary<string, string[]> commandAliases = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        ["再生/一時停止"] = new[] { "再生/一時停止", "PlayPause" },
        ["コピー"] = new[] { "コピー", "Copy", "CopyItem", "TimelineCopy", "EditorCopy", "ClipboardCopy" },
        ["貼り付け"] = new[] { "貼り付け", "Paste", "PasteItem", "TimelinePaste", "EditorPaste", "ClipboardPaste" },
    };

    private static readonly object cacheLock = new();
    private static IReadOnlyList<ShortcutCommandInfo>? cachedCommands;
    private static Type? cachedCommandSettingsType;
    private static Type? cachedCommandTypeEnumType;
    private static object? cachedDefaultInstance;

    internal static Func<IReadOnlyList<ShortcutCommandInfo>> AvailableCommandsProvider { get; set; } = EnumerateAvailableCommands;
    internal static Func<IReadOnlyList<string>> MainWindowCommandNamesProvider { get; set; } = YmmInteropHelpers.GetMainWindowCommandNames;
    internal static TryInvokeMainWindowCommandDelegate MainWindowCommandInvoker { get; set; } =
        (IReadOnlyList<string> commandNames, out string resolvedCommandName) => YmmInteropHelpers.TryInvokeMainWindowCommand(commandNames, out resolvedCommandName);

    public ShortcutExecutionResult ExecuteCommand(ShortcutExecutionRequest request)
    {
        var result = new ShortcutExecutionResult
        {
            ScenarioId = request.ScenarioId,
            ActionId = request.ActionId,
            ShortcutMode = request.Mode,
            RequestedCommandName = request.RequestedCommandName,
            Route = "Command",
        };

        try
        {
            var requestedCommandName = request.RequestedCommandName?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(requestedCommandName))
            {
                return FailCommand(result, ActionExecutionStatus.Failed, "Requested command name is empty.", string.Empty, string.Empty, Array.Empty<string>(), null);
            }

            var requestedCandidates = BuildRequestedCommandCandidates(requestedCommandName);
            var command = ResolveCommandByName(requestedCandidates);
            if (command is null)
            {
                if (TryExecuteMainWindowCommand(requestedCandidates, out var resolvedMainWindowCommandName))
                {
                    return result with
                    {
                        RequestedCommandName = requestedCommandName,
                        ResolvedCommandName = resolvedMainWindowCommandName,
                        CommandCandidates = string.Join(", ", requestedCandidates),
                        CanExecute = true,
                        ExecuteResult = "Executed",
                        ExecutionResult = ActionExecutionStatus.Succeeded.ToString(),
                        ExecutionMessage = $"Shortcut command executed: {resolvedMainWindowCommandName}",
                        ErrorMessage = string.Empty,
                    };
                }

                var candidates = FindNearCandidates(requestedCommandName, requestedCandidates);
                var message = $"No YMM command matched: {requestedCommandName}";
                if (candidates.Length > 0)
                    message += $"; Near candidates: {string.Join(", ", candidates)}";

                return FailCommand(result, ActionExecutionStatus.Failed, message, requestedCommandName, string.Empty, candidates, false);
            }

            var commandCandidates = new[]
            {
                GetCommandCandidateText(command),
            };

            var execution = TryExecuteResolvedCommand(command, requestedCommandName);
            return result with
            {
                RequestedCommandName = requestedCommandName,
                ResolvedCommandName = command.CommandTypeName,
                CommandCandidates = string.Join(", ", commandCandidates),
                CanExecute = execution.CanExecute,
                ExecuteResult = execution.ExecuteResult,
                TargetWindowTitle = execution.TargetWindowTitle,
                ErrorMessage = execution.ErrorMessage,
                ExecutionResult = execution.ExecutionResult,
                ExecutionMessage = execution.ExecutionMessage,
                ExceptionType = execution.ExceptionType,
                ExceptionMessage = execution.ExceptionMessage,
                StackTrace = execution.StackTrace,
            };
        }
        catch (Exception ex)
        {
            return FailCommand(result, ActionExecutionStatus.Failed, ex.Message, requestedCommandName: request.RequestedCommandName, resolvedCommandName: string.Empty, candidates: Array.Empty<string>(), canExecute: null, ex);
        }
    }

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

        var execution = TryExecuteResolvedCommand(command, shortcutText);
        message = execution.ExecutionMessage;
        resolvedCommandName = execution.ResolvedCommandName;
        if (!string.Equals(execution.ExecutionResult, ActionExecutionStatus.Succeeded.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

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
        => AvailableCommandsProvider();

    private static IReadOnlyList<ShortcutCommandInfo> EnumerateAvailableCommands()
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

    private ShortcutCommandInfo? ResolveCommandByName(IReadOnlyList<string> requestedCommandNames)
    {
        foreach (var requestedCommandName in requestedCommandNames)
        {
            var normalizedRequested = NormalizeShortcutText(requestedCommandName);
            foreach (var command in AvailableCommandsProvider())
            {
                if (NameMatches(command, requestedCommandName, normalizedRequested))
                    return command;
            }
        }

        return null;
    }

    private static string[] BuildRequestedCommandCandidates(string requestedCommandName)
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

        return values.ToArray();
    }

    private static string[] FindNearCandidates(string requestedCommandName, IReadOnlyList<string> requestedCandidates)
    {
        var values = new List<string>();
        var hintTerms = BuildHintTerms(requestedCommandName, requestedCandidates);

        foreach (var command in AvailableCommandsProvider())
        {
            if (CommandLooksRelated(command, hintTerms))
                AddCandidate(values, GetCommandCandidateText(command));
        }

        foreach (var commandName in MainWindowCommandNamesProvider())
        {
            if (CommandLooksRelated(commandName, hintTerms))
                AddCandidate(values, commandName);
        }

        return values.ToArray();
    }

    private static bool TryExecuteMainWindowCommand(IReadOnlyList<string> requestedCandidates, out string resolvedCommandName)
    {
        return MainWindowCommandInvoker(requestedCandidates, out resolvedCommandName);
    }

    private static bool NameMatches(ShortcutCommandInfo command, string requestedCommandName, string normalizedRequested)
    {
        if (string.Equals(command.CommandTypeName, requestedCommandName, StringComparison.OrdinalIgnoreCase))
            return true;

        if (string.Equals(command.DisplayName, requestedCommandName, StringComparison.OrdinalIgnoreCase))
            return true;

        if (string.Equals(NormalizeShortcutText(command.TextWithShortcut), normalizedRequested, StringComparison.OrdinalIgnoreCase))
            return true;

        if (string.Equals(NormalizeShortcutText(ExtractShortcutText(command.TextWithShortcut)), normalizedRequested, StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }

    private static string GetCommandCandidateText(ShortcutCommandInfo command)
        => $"{command.DisplayName} ({command.CommandTypeName})";

    private static bool CommandLooksRelated(ShortcutCommandInfo command, IReadOnlyList<string> hintTerms)
    {
        return CommandLooksRelated(command.CommandTypeName, hintTerms)
            || CommandLooksRelated(command.DisplayName, hintTerms)
            || CommandLooksRelated(command.TextWithShortcut, hintTerms);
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
        {
            AddHint(values, candidate);
        }

        if (requestedCommandName.Contains("コピー", StringComparison.OrdinalIgnoreCase))
        {
            AddHint(values, "copy");
            AddHint(values, "clipboard");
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

    private static ShortcutExecutionResult FailCommand(
        ShortcutExecutionResult result,
        ActionExecutionStatus status,
        string message,
        string requestedCommandName,
        string resolvedCommandName,
        IReadOnlyList<string> candidates,
        bool? canExecute,
        Exception? exception = null)
    {
        return result with
        {
            ExecutionResult = status.ToString(),
            ExecutionMessage = message,
            RequestedCommandName = requestedCommandName,
            ResolvedCommandName = resolvedCommandName,
            CommandCandidates = string.Join(", ", candidates),
            CanExecute = canExecute,
            ExecuteResult = status == ActionExecutionStatus.Succeeded ? "Executed" : status.ToString(),
            ErrorMessage = message,
            ExceptionType = exception?.GetType().FullName ?? string.Empty,
            ExceptionMessage = exception?.Message ?? string.Empty,
            StackTrace = exception?.StackTrace ?? string.Empty,
        };
    }

    private static ShortcutExecutionResult TryExecuteResolvedCommand(ShortcutCommandInfo command, string requestedCommandName)
    {
        var result = new ShortcutExecutionResult
        {
            RequestedCommandName = requestedCommandName,
            ResolvedCommandName = command.CommandTypeName,
            CommandCandidates = GetCommandCandidateText(command),
            Route = "Command",
        };

        var commandSettingsType = ResolveCommandSettingsType();
        var commandTypeEnumType = ResolveCommandTypeEnumType();
        var defaultInstance = ResolveDefaultInstance(commandSettingsType);
        if (commandSettingsType is null || commandTypeEnumType is null || defaultInstance is null)
        {
            return FailCommand(result, ActionExecutionStatus.Failed, "YMM command settings unavailable.", requestedCommandName, command.CommandTypeName, new[] { GetCommandCandidateText(command) }, false);
        }

        try
        {
            if (!Enum.IsDefined(commandTypeEnumType, command.CommandTypeName))
            {
                return FailCommand(result, ActionExecutionStatus.Failed, $"YMM command not found: {command.CommandTypeName}", requestedCommandName, command.CommandTypeName, new[] { GetCommandCandidateText(command) }, false);
            }

            var commandTypeValue = Enum.Parse(commandTypeEnumType, command.CommandTypeName);
            var indexer = FindIndexer(commandSettingsType, commandTypeEnumType);
            var routedCommand = indexer?.GetValue(defaultInstance, new[] { commandTypeValue }) as ICommand;
            if (routedCommand is null)
            {
                return FailCommand(result, ActionExecutionStatus.Failed, $"YMM command not resolved: {command.CommandTypeName}", requestedCommandName, command.CommandTypeName, new[] { GetCommandCandidateText(command) }, false);
            }

            var canExecute = routedCommand is RoutedCommand routedCommandEx
                ? routedCommandEx.CanExecute(null, null)
                : routedCommand.CanExecute(null);

            if (!canExecute)
            {
                return FailCommand(result, ActionExecutionStatus.Partial, $"YMM command cannot execute: {command.CommandTypeName}", requestedCommandName, command.CommandTypeName, new[] { GetCommandCandidateText(command) }, false);
            }

            if (routedCommand is RoutedCommand routedCommandExec)
                routedCommandExec.Execute(null, null);
            else
                routedCommand.Execute(null);

            PluginLogger.Info("YmmShortcutCommandExecutor", $"Executed YMM shortcut command: {command.CommandTypeName}");
            return result with
            {
                ExecutionResult = ActionExecutionStatus.Succeeded.ToString(),
                ExecutionMessage = $"Shortcut command executed: {command.DisplayName}",
                ExecuteResult = "Executed",
                CanExecute = true,
                CommandCandidates = GetCommandCandidateText(command),
                ErrorMessage = string.Empty,
            };
        }
        catch (Exception ex)
        {
            PluginLogger.Warn("YmmShortcutCommandExecutor", $"Execute failed for {command.CommandTypeName}: {ex.Message}");
            return FailCommand(result, ActionExecutionStatus.Failed, ex.Message, requestedCommandName, command.CommandTypeName, new[] { GetCommandCandidateText(command) }, false, ex);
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
        var keyText = key == WpfKey.None ? $"0x{gesture.VirtualKey:X2}" : key.ToString();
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

internal delegate bool TryInvokeMainWindowCommandDelegate(IReadOnlyList<string> commandNames, out string resolvedCommandName);

public sealed record ShortcutCommandInfo(string CommandTypeName, string DisplayName, string TextWithShortcut);
