using System.Globalization;
using System.Text;
using System.Text.Json;
using YMMKeyboardPlugin.Diagnostics;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Services;

public static class ActionTestResultStore
{
    private static readonly JsonSerializerOptions jsonOptions = new()
    {
        WriteIndented = true,
    };

    public static Func<string> ResultsDirectoryPathResolver { get; set; } = GetDefaultResultsDirectoryPath;

    public static string GetResultsDirectoryPath() => ResultsDirectoryPathResolver();

    public static string CreateSessionBaseName(DateTimeOffset startedAt)
        => $"ActionTest_{startedAt.LocalDateTime:yyyyMMdd_HHmmss}";

    public static string Save(ActionTestRun run)
    {
        Directory.CreateDirectory(GetResultsDirectoryPath());

        var baseName = CreateSessionBaseName(run.StartedAt);
        var jsonPath = Path.Combine(GetResultsDirectoryPath(), $"{baseName}.json");
        var mdPath = Path.Combine(GetResultsDirectoryPath(), $"{baseName}.md");

        run.FinishedAt = DateTimeOffset.Now;
        File.WriteAllText(jsonPath, JsonSerializer.Serialize(run, jsonOptions), Encoding.UTF8);
        File.WriteAllText(mdPath, BuildMarkdown(run), Encoding.UTF8);

        return jsonPath;
    }

    public static ActionTestRun CreateRun(string? pluginVersion = null, string? ymmVersion = null)
    {
        return new ActionTestRun
        {
            PluginVersion = pluginVersion ?? GetPluginVersion(),
            YmmVersion = ymmVersion ?? GetYmmVersion(),
            StartedAt = DateTimeOffset.Now,
        };
    }

    public static ActionTestRun? LoadLatest()
    {
        return LoadAll().FirstOrDefault();
    }

    public static IReadOnlyList<ActionTestRun> LoadAll()
    {
        var directory = GetResultsDirectoryPath();
        if (!Directory.Exists(directory))
            return Array.Empty<ActionTestRun>();

        return Directory.GetFiles(directory, "ActionTest_*.json")
            .Select(path => new FileInfo(path))
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .Select(file => TryLoad(file.FullName))
            .Where(run => run is not null)
            .Cast<ActionTestRun>()
            .ToList();
    }

    private static string BuildMarkdown(ActionTestRun run)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# YMMKeyboard Action Test Result");
        sb.AppendLine();
        sb.AppendLine($"- PluginVersion: {run.PluginVersion}");
        sb.AppendLine($"- YMMVersion: {run.YmmVersion}");
        sb.AppendLine($"- StartedAt: {run.StartedAt:O}");
        sb.AppendLine($"- FinishedAt: {run.FinishedAt:O}");
        sb.AppendLine();
        sb.AppendLine("| ScenarioId | ActionId | DisplayName | Category | ImplementationKind | CommandStatus | UserResult | ExecutionResult | ExecutionMessage | ExecutorName | RequestedCommandName | ResolvedCommandName | ResolvedDisplayName | ResolvedTextWithShortcut | CommandCandidates | NearCandidates | CanExecute | ExecuteResult | TargetWindowTitle | ErrorMessage | ResolvedPropertyName | BeforeValue | AfterValue | ExceptionMessage | LogFilePath | UserMemo | StartedAt | FinishedAt | ElapsedSeconds |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");

        foreach (var result in run.Results)
        {
            sb.AppendLine($"| {Escape(result.ScenarioId)} | {Escape(result.ActionId)} | {Escape(result.DisplayName)} | {Escape(result.Category)} | {Escape(result.ImplementationKind)} | {Escape(result.CommandStatus)} | {Escape(result.UserResult)} | {Escape(result.ExecutionResult)} | {Escape(result.ExecutionMessage)} | {Escape(result.ExecutorName)} | {Escape(result.RequestedCommandName)} | {Escape(result.ResolvedCommandName)} | {Escape(result.ResolvedDisplayName)} | {Escape(result.ResolvedTextWithShortcut)} | {Escape(result.CommandCandidates)} | {Escape(result.NearCandidates)} | {Escape(result.CanExecute?.ToString() ?? string.Empty)} | {Escape(result.ExecuteResult)} | {Escape(result.TargetWindowTitle)} | {Escape(result.ErrorMessage)} | {Escape(result.ResolvedPropertyName)} | {Escape(result.BeforeValue)} | {Escape(result.AfterValue)} | {Escape(result.ExceptionMessage)} | {Escape(result.LogFilePath)} | {Escape(result.UserMemo)} | {result.StartedAt:O} | {result.FinishedAt:O} | {result.ElapsedSeconds.ToString("0.###", CultureInfo.InvariantCulture)} |");
        }

        var manualFailures = run.Results
            .Where(result => string.Equals(result.Result, ActionTestResultOutcome.Failure.ToString(), StringComparison.OrdinalIgnoreCase))
            .ToList();

        var executionMismatchFailures = run.Results
            .Where(result =>
                string.Equals(result.ExecutionResult, "Succeeded", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(result.Result, ActionTestResultOutcome.Failure.ToString(), StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (executionMismatchFailures.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## 実行成功だが手動判定は失敗");
            sb.AppendLine();
            sb.AppendLine("| ScenarioId | ActionId | ExecutionResult | UserResult | UserMemo | ExecutionMessage |");
            sb.AppendLine("|---|---|---|---|---|---|");
            foreach (var result in executionMismatchFailures)
                sb.AppendLine($"| {Escape(result.ScenarioId)} | {Escape(result.ActionId)} | {Escape(result.ExecutionResult)} | {Escape(result.Result)} | {Escape(result.UserMemo)} | {Escape(result.ExecutionMessage)} |");
        }

        if (manualFailures.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## 失敗項目");
            sb.AppendLine();
            sb.AppendLine("| ScenarioId | ActionId | UserResult | ExecutionResult | Memo | ExecutionMessage |");
            sb.AppendLine("|---|---|---|---|---|---|");
            foreach (var result in manualFailures)
                sb.AppendLine($"| {Escape(result.ScenarioId)} | {Escape(result.ActionId)} | {Escape(result.Result)} | {Escape(result.ExecutionResult)} | {Escape(result.UserMemo)} | {Escape(result.ExecutionMessage)} |");
        }

        if (run.ExcludedSucceededScenarioIds.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## 成功済みのため今回除外した項目");
            sb.AppendLine();
            sb.AppendLine("| ScenarioId |");
            sb.AppendLine("|---|---|");
            foreach (var scenarioId in run.ExcludedSucceededScenarioIds.Distinct(StringComparer.OrdinalIgnoreCase))
                sb.AppendLine($"| {Escape(scenarioId)} |");
        }

        return sb.ToString();
    }

    private static string Escape(string value)
    {
        return value.Replace("|", "\\|", StringComparison.Ordinal)
            .Replace(Environment.NewLine, "<br/>", StringComparison.Ordinal);
    }

    private static ActionTestRun? TryLoad(string path)
    {
        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<ActionTestRun>(json, jsonOptions);
        }
        catch
        {
            return null;
        }
    }

    private static string GetPluginVersion()
    {
        var assembly = typeof(YMMKeyboardPlugin.Plugin.MyToolPlugin).Assembly;
        return assembly.GetName().Version?.ToString() ?? "0.0.0";
    }

    private static string GetYmmVersion()
    {
        var assembly = typeof(YukkuriMovieMaker.Plugin.IToolPlugin).Assembly;
        return assembly.GetName().Version?.ToString() ?? "unknown";
    }

    private static string GetDefaultResultsDirectoryPath()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localAppData, "YMMKeyboard", "TestResults");
    }
}
