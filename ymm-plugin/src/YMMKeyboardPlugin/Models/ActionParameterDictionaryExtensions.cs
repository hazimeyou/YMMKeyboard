namespace YMMKeyboardPlugin.Models;

public static class ActionParameterDictionaryExtensions
{
    public static string GetString(this IReadOnlyDictionary<string, string> values, string key, string defaultValue = "")
        => values.TryGetValue(key, out var value) ? value : defaultValue;

    public static int GetInt(this IReadOnlyDictionary<string, string> values, string key, int defaultValue = 0)
        => int.TryParse(values.GetString(key), out var value) ? value : defaultValue;

    public static double GetDouble(this IReadOnlyDictionary<string, string> values, string key, double defaultValue = 0)
        => double.TryParse(values.GetString(key), out var value) ? value : defaultValue;

    public static bool GetBool(this IReadOnlyDictionary<string, string> values, string key, bool defaultValue = false)
    {
        var value = values.GetString(key);
        if (string.IsNullOrWhiteSpace(value))
            return defaultValue;

        return value.Equals("1", StringComparison.OrdinalIgnoreCase)
            || value.Equals("true", StringComparison.OrdinalIgnoreCase)
            || value.Equals("yes", StringComparison.OrdinalIgnoreCase)
            || value.Equals("on", StringComparison.OrdinalIgnoreCase);
    }
}
