using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using YMMKeyboardPlugin.Logging;

namespace YMMKeyboardPlugin.Actions;

public static class YmmInteropHelpers
{
    private static readonly string[] selectionPropertyNames =
    {
        "SelectedItems",
        "SelectedItem",
        "ActiveItem",
        "CurrentItem",
        "Items",
    };

    public static bool TryInvokeMainWindowCommand(IEnumerable<string> commandNames, params object?[] args)
    {
        return TryInvokeMainWindowCommand(commandNames, out _, args);
    }

    public static bool TryInvokeMainWindowCommand(IEnumerable<string> commandNames, out string resolvedCommandName, params object?[] args)
    {
        resolvedCommandName = string.Empty;
        var window = Application.Current?.MainWindow;
        if (window is null)
            return false;

        foreach (CommandBinding binding in window.CommandBindings)
        {
            var cmd = binding.Command;
            var name = GetCommandName(cmd);
            if (!MatchesAny(name, commandNames))
                continue;

            try
            {
                var invokeArgs = args.Length == 0 ? new object?[] { null } : args;
                foreach (var arg in ExpandArgs(invokeArgs))
                {
                    if (!cmd.CanExecute(arg))
                        continue;

                    cmd.Execute(arg);
                    resolvedCommandName = name;
                    PluginLogger.Info("YmmInteropHelpers", $"Executed window command: {name}");
                    return true;
                }
            }
            catch (Exception ex)
            {
                PluginLogger.Warn("YmmInteropHelpers", $"Failed window command: {name}; {ex.Message}");
            }
        }

        return false;
    }

    internal static bool IsHostProcessForeground()
    {
        var window = GetForegroundWindow();
        return window != IntPtr.Zero && GetWindowThreadProcessId(window, out var pid) != 0
            && pid == Environment.ProcessId;
    }

    public static bool IsYmmForeground(out string detail)
    {
        detail = string.Empty;
        try
        {
            var hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero)
            {
                detail = "foreground window unavailable";
                return false;
            }

            _ = GetWindowThreadProcessId(hwnd, out var pid);
            if (pid == 0)
            {
                detail = "foreground process unavailable";
                return false;
            }

            var process = Process.GetProcessById((int)pid);
            var processName = process.ProcessName;
            var title = process.MainWindowTitle ?? string.Empty;
            var matched = processName.Contains("YukkuriMovieMaker", StringComparison.OrdinalIgnoreCase)
                || processName.Contains("YMM", StringComparison.OrdinalIgnoreCase)
                || title.Contains("YukkuriMovieMaker", StringComparison.OrdinalIgnoreCase)
                || title.Contains("YMM", StringComparison.OrdinalIgnoreCase);
            detail = $"{processName} | {title}";
            return matched;
        }
        catch (Exception ex)
        {
            detail = ex.Message;
            return false;
        }
    }

    public static bool TryActivateMainWindow(out string detail)
    {
        detail = string.Empty;
        try
        {
            var window = Application.Current?.MainWindow;
            if (window is null)
            {
                detail = "main window unavailable";
                return false;
            }

            if (window.WindowState == WindowState.Minimized)
                window.WindowState = WindowState.Normal;

            window.Activate();
            window.Focus();
            detail = $"{window.GetType().Name} / {window.Title}";
            return true;
        }
        catch (Exception ex)
        {
            detail = ex.Message;
            return false;
        }
    }

    public static bool TryEnsureYmmForeground(out string detail)
    {
        if (IsYmmForeground(out detail))
            return true;

        if (!TryActivateMainWindow(out var activateDetail))
        {
            detail = $"foreground unavailable; activation failed: {activateDetail}";
            return false;
        }

        detail = $"foreground activated: {activateDetail}";
        return true;
    }

    public static IReadOnlyList<string> GetMainWindowCommandNames()
    {
        var names = new List<string>();
        var window = Application.Current?.MainWindow;
        if (window is null)
            return names;

        foreach (CommandBinding binding in window.CommandBindings)
        {
            var name = GetCommandName(binding.Command);
            if (!string.IsNullOrWhiteSpace(name))
                names.Add(name);
        }

        return names
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static IReadOnlyList<object> GetTargetItems(string target)
    {
        var items = new List<object>();
        var timeline = YMMKeyboardPlugin.Actions.KeyboardAction.TimelineInstance;
        if (timeline is null)
            return items;

        if (string.Equals(target, "ActiveItem", StringComparison.OrdinalIgnoreCase))
        {
            var active = TryGetFirstMatchingValue(timeline, selectionPropertyNames);
            if (active is not null)
                items.Add(active);
            return items;
        }

        foreach (var value in EnumerateSelectionValues(timeline))
        {
            if (value is not null)
                items.Add(value);
        }

        return items;
    }

    public static string DescribeSelectedItemTypes(string target = "SelectedItems")
    {
        var items = GetTargetItems(target);
        if (items.Count == 0)
            return "no selected items";

        return string.Join(", ", items.Select(item => item.GetType().FullName ?? item.GetType().Name).Distinct(StringComparer.OrdinalIgnoreCase));
    }

    public static string DescribeSelectedItemPublicProperties(string target = "SelectedItems")
    {
        var items = GetTargetItems(target);
        if (items.Count == 0)
            return "no selected items";

        var properties = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            foreach (var prop in item.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
                properties.Add($"{item.GetType().Name}.{prop.Name}:{prop.PropertyType.Name}");
        }

        return string.Join(", ", properties.OrderBy(name => name, StringComparer.OrdinalIgnoreCase));
    }

    public static string DescribeTimelinePosition()
    {
        var timeline = YMMKeyboardPlugin.Actions.KeyboardAction.TimelineInstance;
        if (timeline is null)
            return "timeline unavailable";

        var currentFrame = TryGetNumericProperty(timeline, new[] { "CurrentFrame", "Frame", "PositionFrame" }, out var frame)
            ? frame
            : 0;

        var description = $"CurrentFrame={currentFrame:0}";
        if (TryGetNumericProperty(timeline, new[] { "StartFrame", "SelectionStart", "SelectionStartFrame" }, out var startFrame))
            description += $", StartFrame={startFrame:0}";
        if (TryGetNumericProperty(timeline, new[] { "EndFrame", "SelectionEnd", "SelectionEndFrame" }, out var endFrame))
            description += $", EndFrame={endFrame:0}";

        return description;
    }

    public static string DescribeForegroundState()
    {
        return IsYmmForeground(out var detail)
            ? $"YMM foreground: {detail}"
            : $"YMM not foreground: {detail}";
    }

    public static bool TryGetTimelineFrameRate(out double fps)
    {
        fps = 0;
        var timeline = YMMKeyboardPlugin.Actions.KeyboardAction.TimelineInstance;
        if (timeline is null)
            return false;

        var candidateNames = new[]
        {
            "FramesPerSecond",
            "FrameRate",
            "Fps",
        };

        if (TryGetNumericProperty(timeline, candidateNames, out fps))
            return true;

        fps = 60;
        return false;
    }

    public static IReadOnlyList<string> ResolveParameterMemberCandidates(string parameterName)
    {
        return GetCandidateMemberNames(parameterName).ToArray();
    }

    public static bool TryAdjustSelectedItemParameter(string target, string parameterName, string operation, double value, out string message)
    {
        return TryAdjustSelectedItemParameter(GetTargetItems(target), parameterName, operation, value, out message);
    }

    public static bool TryAdjustSelectedItemParameter(IEnumerable<object> items, string parameterName, string operation, double value, out string message)
    {
        message = string.Empty;
        var list = items?.Where(item => item is not null).ToList() ?? new List<object>();
        if (list.Count == 0)
        {
            message = "No selected items.";
            return false;
        }

        var updated = 0;
        var failureMessages = new List<string>();
        foreach (var item in list)
        {
            if (TryAdjustNumericMember(item, parameterName, operation, value, out var itemMessage))
            {
                updated++;
                continue;
            }

            failureMessages.Add($"{item.GetType().Name}: {itemMessage}");
            PluginLogger.Warn("YmmInteropHelpers", $"Parameter update skipped: {item.GetType().FullName} / {parameterName} / {itemMessage}");
        }

        message = updated > 0
            ? $"updated={updated}/{list.Count}"
            : $"No property matched: {parameterName}{(failureMessages.Count > 0 ? $" ({string.Join("; ", failureMessages)})" : string.Empty)}";
        return updated > 0;
    }

    public static bool TryGetNumericProperty(object target, IEnumerable<string> candidateNames, out double value)
    {
        foreach (var candidateName in candidateNames)
        {
            if (TryGetNumericMember(target, candidateName, out value))
                return true;
        }

        value = 0;
        return false;
    }

    private static IEnumerable<object?> EnumerateSelectionValues(object target)
    {
        foreach (var name in selectionPropertyNames)
        {
            var value = TryGetMemberValue(target, name);
            if (value is null)
                continue;

            if (value is IEnumerable enumerable && value is not string)
            {
                foreach (var item in enumerable)
                    yield return item;
                yield break;
            }

            yield return value;
            yield break;
        }
    }

    private static object? TryGetFirstMatchingValue(object target, IEnumerable<string> propertyNames)
    {
        foreach (var name in propertyNames)
        {
            var value = TryGetMemberValue(target, name);
            if (value is not null)
                return value;
        }

        return null;
    }

    private static bool TryAdjustNumericMember(object target, string parameterName, string operation, double delta, out string message)
    {
        message = string.Empty;
        string? matchedCandidate = null;
        string? matchedTypeName = null;
        string? matchedFailure = null;

        foreach (var candidateName in GetCandidateMemberNames(parameterName))
        {
            if (TryAdjustMemberByName(target, candidateName, operation, delta, out message, out var matchedMember, out var candidateTypeName))
                return true;

            if (matchedMember && matchedCandidate is null)
            {
                matchedCandidate = candidateName;
                matchedTypeName = candidateTypeName;
                matchedFailure = message;
            }
        }

        if (matchedCandidate is not null)
        {
            message = $"Property found but update failed: {matchedCandidate} ({matchedTypeName ?? "unknown"}) - {matchedFailure}";
            return false;
        }

        message = $"No property matched: {parameterName}";
        return false;
    }

    private static IEnumerable<string> GetCandidateMemberNames(string parameterName)
    {
        var normalized = Normalize(parameterName);
        return normalized switch
        {
            "x" => new[] { "X", "PosX", "PositionX", "OffsetX" },
            "y" => new[] { "Y", "PosY", "PositionY", "OffsetY" },
            "scale" or "zoom" => new[] { "Zoom", "Scale", "Magnification", "ScaleX" },
            "opacity" or "alpha" => new[] { "Opacity", "Alpha", "Transparence" },
            "rotation" or "angle" => new[] { "Rotation", "Angle", "Rotate" },
            "volume" => new[] { "Volume", "Gain" },
            "speed" or "playbackrate" or "rate" => new[] { "PlaybackRate", "Speed", "Rate" },
            "layer" => new[] { "Layer", "LayerIndex", "LayerNo" },
            "startframe" or "start" => new[] { "Frame", "StartFrame", "FrameStart", "Start" },
            "endframe" or "end" => new[] { "Length", "EndFrame", "FrameEnd", "End" },
            "length" or "duration" => new[] { "Length", "FrameLength", "Duration" },
            _ => new[] { parameterName },
        };
    }

    private static bool TryAdjustMemberByName(object target, string memberName, string operation, double delta, out string message, out bool matchedMember, out string matchedMemberTypeName)
    {
        message = string.Empty;
        matchedMember = false;
        matchedMemberTypeName = string.Empty;

        var type = target.GetType();
        var bindingFlags = BindingFlags.Public | BindingFlags.Instance;

        var prop = type.GetProperty(memberName, bindingFlags | BindingFlags.IgnoreCase);
        if (prop is not null)
        {
            matchedMember = true;
            matchedMemberTypeName = prop.PropertyType.Name;
            if (TryAdjustProperty(target, prop, operation, delta, out message))
                return true;
        }

        var field = type.GetField(memberName, bindingFlags | BindingFlags.IgnoreCase);
        if (field is not null)
        {
            matchedMember = true;
            matchedMemberTypeName = field.FieldType.Name;
            if (TryAdjustField(target, field, operation, delta, out message))
                return true;
        }

        if (!matchedMember)
            message = "property not found";

        return false;
    }

    private static bool TryAdjustProperty(object target, PropertyInfo prop, string operation, double delta, out string message)
    {
        message = string.Empty;
        if (!prop.CanRead)
        {
            message = "property unreadable";
            return false;
        }

        var current = prop.GetValue(target);
        if (IsAnimationType(prop.PropertyType) && current is not null && TryAdjustAnimationValue(current, operation, delta, out message))
            return true;

        if (TryConvertAndApply(current, prop.PropertyType, operation, delta, out var newValue))
        {
            if (!prop.CanWrite)
            {
                message = "property not writable";
                return false;
            }

            prop.SetValue(target, newValue);
            return true;
        }

        if (current is not null && TryAdjustNestedValueProperty(current, operation, delta, out var nestedMessage))
        {
            if (!prop.CanWrite && prop.PropertyType.IsValueType)
            {
                message = "nested value updated but property not writable";
                return false;
            }

            if (prop.CanWrite)
                prop.SetValue(target, current);
            return true;
        }

        if (current is not null && TryAdjustAnyNumericMember(current, operation, delta, out var genericMessage))
        {
            if (prop.CanWrite)
                prop.SetValue(target, current);

            message = genericMessage;
            return true;
        }

        message = prop.PropertyType.Name is "Animation"
            ? "animation update unavailable"
            : "not numeric";
        return false;
    }

    private static bool TryAdjustAnimationValue(object animation, string operation, double delta, out string message)
    {
        message = string.Empty;
        var type = animation.GetType();
        var addMethod = type.GetMethod("AddToEachValues", BindingFlags.Public | BindingFlags.Instance, [typeof(double)]);
        if (addMethod is null)
        {
            message = "animation update unavailable";
            return false;
        }

        var signedDelta = operation.Trim().ToLowerInvariant() switch
        {
            "subtract" or "sub" or "remove" => -delta,
            "set" => delta,
            _ => delta,
        };

        try
        {
            addMethod.Invoke(animation, [signedDelta]);
            message = $"animation values adjusted by {signedDelta}";
            return true;
        }
        catch (Exception ex)
        {
            var effectiveException = ex is TargetInvocationException { InnerException: Exception innerException }
                ? innerException
                : ex;
            message = effectiveException.Message;
            return false;
        }
    }

    private static bool IsAnimationType(Type type)
    {
        return string.Equals(type.FullName, "YukkuriMovieMaker.Commons.Animation", StringComparison.Ordinal)
            || string.Equals(type.Name, "Animation", StringComparison.Ordinal);
    }

    private static bool TryAdjustField(object target, FieldInfo field, string operation, double delta, out string message)
    {
        message = string.Empty;
        var current = field.GetValue(target);
        if (!TryConvertAndApply(current, field.FieldType, operation, delta, out var newValue))
        {
            message = "not numeric";
            return false;
        }

        field.SetValue(target, newValue);
        return true;
    }

    private static bool TryAdjustNestedValueProperty(object target, string operation, double delta, out string message)
    {
        message = string.Empty;
        foreach (var memberName in new[] { "Value", "CurrentValue", "InitialValue", "FixedValue", "BaseValue", "RawValue" })
        {
            if (TryAdjustMemberByName(target, memberName, operation, delta, out message, out _, out _))
                return true;
        }

        message = "nested value not found";
        return false;
    }

    private static bool TryAdjustAnyNumericMember(object target, string operation, double delta, out string message)
    {
        message = string.Empty;

        var bindingFlags = BindingFlags.Public | BindingFlags.Instance;
        foreach (var prop in target.GetType().GetProperties(bindingFlags))
        {
            if (!prop.CanRead || prop.GetIndexParameters().Length > 0)
                continue;

            var current = prop.GetValue(target);
            if (!TryConvertAndApply(current, prop.PropertyType, operation, delta, out var newValue))
                continue;

            if (!prop.CanWrite)
                continue;

            prop.SetValue(target, newValue);
            message = $"{prop.Name} updated";
            return true;
        }

        foreach (var field in target.GetType().GetFields(bindingFlags))
        {
            var current = field.GetValue(target);
            if (!TryConvertAndApply(current, field.FieldType, operation, delta, out var newValue))
                continue;

            field.SetValue(target, newValue);
            message = $"{field.Name} updated";
            return true;
        }

        message = "no numeric member found";
        return false;
    }

    private static bool TryConvertAndApply(object? current, Type targetType, string operation, double delta, out object? newValue)
    {
        newValue = null;
        if (current is null)
            return false;

        var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;
        double currentValue;
        try
        {
            currentValue = Convert.ToDouble(current);
        }
        catch
        {
            return false;
        }

        var nextValue = operation.Trim().ToLowerInvariant() switch
        {
            "add" => currentValue + delta,
            "subtract" or "sub" or "remove" => currentValue - delta,
            "set" => delta,
            _ => currentValue + delta,
        };

        newValue = ConvertToType(nextValue, underlyingType);
        return newValue is not null;
    }

    private static object? ConvertToType(double value, Type type)
    {
        if (type == typeof(double))
            return value;
        if (type == typeof(float))
            return (float)value;
        if (type == typeof(int))
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        if (type == typeof(long))
            return (long)Math.Round(value, MidpointRounding.AwayFromZero);
        if (type == typeof(short))
            return (short)Math.Round(value, MidpointRounding.AwayFromZero);
        if (type == typeof(decimal))
            return (decimal)value;
        if (type == typeof(uint))
            return (uint)Math.Max(0, Math.Round(value, MidpointRounding.AwayFromZero));
        if (type == typeof(ulong))
            return (ulong)Math.Max(0, Math.Round(value, MidpointRounding.AwayFromZero));
        if (type == typeof(ushort))
            return (ushort)Math.Max(0, Math.Round(value, MidpointRounding.AwayFromZero));

        return null;
    }

    private static object? TryGetMemberValue(object target, string memberName)
    {
        var type = target.GetType();
        var prop = type.GetProperty(memberName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        if (prop is not null && prop.CanRead)
            return prop.GetValue(target);

        var field = type.GetField(memberName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        if (field is not null)
            return field.GetValue(target);

        return null;
    }

    private static bool MatchesAny(string? value, IEnumerable<string> candidates)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        return candidates.Any(candidate =>
            string.Equals(value, candidate, StringComparison.OrdinalIgnoreCase) ||
            value.Contains(candidate, StringComparison.OrdinalIgnoreCase));
    }

    private static bool TryGetNumericMember(object target, string memberName, out double value)
    {
        var current = TryGetMemberValue(target, memberName);
        if (current is null)
        {
            value = 0;
            return false;
        }

        try
        {
            value = Convert.ToDouble(current);
            return true;
        }
        catch
        {
            value = 0;
            return false;
        }
    }

    private static IEnumerable<object?> ExpandArgs(IEnumerable<object?> args)
    {
        foreach (var arg in args)
            yield return arg;
    }

    private static string GetCommandName(ICommand command)
    {
        if (command is RoutedUICommand rui && !string.IsNullOrWhiteSpace(rui.Name))
            return rui.Name;
        if (command is RoutedCommand rc && !string.IsNullOrWhiteSpace(rc.Name))
            return rc.Name;
        return command.GetType().FullName ?? command.GetType().Name;
    }

    private static string Normalize(string value)
    {
        var chars = value.Where(char.IsLetterOrDigit).ToArray();
        return new string(chars).ToLowerInvariant();
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
}
