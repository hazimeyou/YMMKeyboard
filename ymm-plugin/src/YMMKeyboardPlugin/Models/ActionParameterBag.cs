using System.Text.Json;

namespace YMMKeyboardPlugin.Models;

public sealed class ActionParameterBag
{
    private static readonly JsonSerializerOptions jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly Dictionary<string, string> values = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, string> Values => values;

    public string this[string key]
    {
        get => values.TryGetValue(key, out var value) ? value : string.Empty;
        set => values[key] = value ?? string.Empty;
    }

    public bool Contains(string key) => values.ContainsKey(key);

    public static ActionParameterBag Parse(string? raw)
    {
        var bag = new ActionParameterBag();
        if (string.IsNullOrWhiteSpace(raw))
            return bag;

        var trimmed = raw.Trim();
        if (trimmed.StartsWith('{') && trimmed.EndsWith('}'))
        {
            try
            {
                var dict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(trimmed, jsonOptions);
                if (dict is not null)
                {
                    foreach (var pair in dict)
                        bag.values[pair.Key] = JsonElementToString(pair.Value);
                }
                return bag;
            }
            catch
            {
                // Fall back to the legacy key=value parser.
            }
        }

        foreach (var token in trimmed.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var kv = token.Split('=', 2, StringSplitOptions.TrimEntries);
            if (kv.Length != 2)
                continue;

            bag.values[kv[0]] = kv[1].Trim('"');
        }

        return bag;
    }

    public static ActionParameterBag FromDictionary(IEnumerable<KeyValuePair<string, string>> values)
    {
        var bag = new ActionParameterBag();
        foreach (var pair in values)
            bag.values[pair.Key] = pair.Value ?? string.Empty;
        return bag;
    }

    public string GetString(string key, string defaultValue = "")
        => values.TryGetValue(key, out var value) ? value : defaultValue;

    public int GetInt(string key, int defaultValue = 0)
        => int.TryParse(GetString(key), out var value) ? value : defaultValue;

    public double GetDouble(string key, double defaultValue = 0)
        => double.TryParse(GetString(key), out var value) ? value : defaultValue;

    public bool GetBool(string key, bool defaultValue = false)
    {
        var value = GetString(key);
        if (string.IsNullOrWhiteSpace(value))
            return defaultValue;

        return value.Equals("1", StringComparison.OrdinalIgnoreCase)
            || value.Equals("true", StringComparison.OrdinalIgnoreCase)
            || value.Equals("yes", StringComparison.OrdinalIgnoreCase)
            || value.Equals("on", StringComparison.OrdinalIgnoreCase);
    }

    public override string ToString()
    {
        if (values.Count == 0)
            return string.Empty;

        return string.Join(";", values.Select(pair => $"{pair.Key}={Escape(pair.Value)}"));
    }

    private static string Escape(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        return value.Contains(';', StringComparison.Ordinal) || value.Contains('=', StringComparison.Ordinal)
            ? $"\"{value.Replace("\"", "\\\"", StringComparison.Ordinal)}\""
            : value;
    }

    private static string JsonElementToString(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString() ?? string.Empty,
            JsonValueKind.Number => element.ToString(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Null => string.Empty,
            _ => element.ToString(),
        };
    }
}
