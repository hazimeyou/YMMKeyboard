using System.IO;
using System.Text.RegularExpressions;
using YMMKeyboardPlugin.Actions;
using YMMKeyboardPlugin.Mapping;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Settings;
using Xunit;

namespace YMMKeyboardPlugin.Tests;

public class ActionCatalogTests
{
    private static readonly HashSet<string> DocsExcludedActionIds = new(StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void Definitions_include_expected_categories_and_actions()
    {
        Assert.Contains(ActionCatalog.Definitions, d => d.Id == "timeline.play" && d.ImplementationKind == ActionImplementationKind.Command);
        Assert.Contains(ActionCatalog.Definitions, d => d.Id == "timeline.stop" && d.ImplementationKind == ActionImplementationKind.Command);
        Assert.Contains(ActionCatalog.Definitions, d => d.Id == "timeline.seek.plus-frame" && d.ImplementationKind == ActionImplementationKind.Command);
        Assert.Contains(ActionCatalog.Definitions, d => d.Id == "timeline.seek.minus-frame" && d.ImplementationKind == ActionImplementationKind.Command);
        Assert.Contains(ActionCatalog.Definitions, d => d.Id == "timeline.go-start" && d.ImplementationKind == ActionImplementationKind.Command);
        Assert.Contains(ActionCatalog.Definitions, d => d.Id == "timeline.go-end" && d.ImplementationKind == ActionImplementationKind.Command);
        Assert.Contains(ActionCatalog.Definitions, d => d.Id == "timeline.zoom-in" && d.ImplementationKind == ActionImplementationKind.Command);
        Assert.Contains(ActionCatalog.Definitions, d => d.Id == "timeline.zoom-out" && d.ImplementationKind == ActionImplementationKind.Command);
        Assert.Contains(ActionCatalog.Definitions, d => d.Id == "item.copy" && d.ImplementationKind == ActionImplementationKind.Command);
        Assert.Contains(ActionCatalog.Definitions, d => d.Id == "item.paste" && d.ImplementationKind == ActionImplementationKind.Command);
        Assert.Contains(ActionCatalog.Definitions, d => d.Id == "item.delete" && d.ImplementationKind == ActionImplementationKind.Command);
        Assert.Contains(ActionCatalog.Definitions, d => d.Id == "item.duplicate" && d.ImplementationKind == ActionImplementationKind.Partial);
        Assert.Contains(ActionCatalog.Definitions, d => d.Id == "item.parameter.adjust" && d.ImplementationKind == ActionImplementationKind.Partial);
        Assert.Contains(ActionCatalog.Definitions, d => d.Id == "shortcut.command" && d.ImplementationKind == ActionImplementationKind.Command);
        Assert.Contains(ActionCatalog.Definitions, d => d.Id == "diagnostics.command-list" && d.ImplementationKind == ActionImplementationKind.DirectApi);
        Assert.Contains(ActionCatalog.Definitions, d => d.Id == "other.run-full-action-test" && d.ImplementationKind == ActionImplementationKind.DirectApi);
        Assert.Contains(ActionCatalog.Definitions, d => d.Category == ActionCategory.Diagnostics);
        Assert.DoesNotContain(ActionCatalog.Definitions, d => d.Id == "shortcut.send");
        Assert.DoesNotContain(ActionCatalog.Definitions, d => d.Id == "other.key-a");
        Assert.DoesNotContain(ActionCatalog.Definitions, d => d.Id == "other.space");
    }

    [Fact]
    public void Docs_action_list_matches_catalog_for_major_actions()
    {
        var docsPath = FindDocsPath("action-list.md");
        var rows = ParseActionListRows(File.ReadAllLines(docsPath));

        var expectedDefinitions = ActionCatalog.Definitions
            .Where(def => !DocsExcludedActionIds.Contains(def.Id))
            .ToList();

        foreach (var definition in expectedDefinitions)
        {
            Assert.True(rows.TryGetValue(definition.Id, out var row), $"Missing docs row for {definition.Id}");
            Assert.Equal(definition.ImplementationKind.ToString(), row.ImplementationKind);
        }
    }

    [Fact]
    public void Resolve_uses_category_and_id()
    {
        var config = new ButtonConfig
        {
            ActionCategory = ActionCategory.Shortcut.ToString(),
            ActionId = "shortcut.command",
            ActionName = "unused",
            Parameter = "CommandName=再生/一時停止",
        };

        var definition = ActionCatalog.Resolve(config);

        Assert.NotNull(definition);
        Assert.Equal("shortcut.command", definition!.Id);
        Assert.Equal(ActionCategory.Shortcut, definition.Category);
    }

    [Fact]
    public void Removed_actions_are_detected_without_returning_catalog_definitions()
    {
        Assert.True(ActionCatalog.IsRemovedAction("shortcut.send", "ショートカットキーを送信"));
        Assert.True(ActionCatalog.IsRemovedAction("other.key-a", "A"));
        Assert.True(ActionCatalog.IsRemovedAction("other.space", "Space"));
        Assert.False(ActionCatalog.IsRemovedAction("shortcut.command", "YMM command を実行"));
    }

    [Fact]
    public void Resolve_uses_legacy_action_name()
    {
        var config = new ButtonConfig
        {
            ActionName = MappingConverter.PlusSeekFrameActionName,
            Parameter = "3",
        };

        var definition = ActionCatalog.Resolve(config);

        Assert.NotNull(definition);
        Assert.Equal("timeline.seek.plus-frame", definition!.Id);
        Assert.Equal(ActionCategory.Timeline, definition.Category);
        Assert.Equal(ActionImplementationKind.Command, definition.ImplementationKind);
        Assert.Equal("確認済み command", definition.SupportStatusDisplayName);
    }

    private static string FindDocsPath(string fileName)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "docs", fileName);
            if (File.Exists(candidate))
                return candidate;

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Could not find docs/{fileName} from {AppContext.BaseDirectory}");
    }

    private static IReadOnlyDictionary<string, ActionListRow> ParseActionListRows(IEnumerable<string> lines)
    {
        var rows = new Dictionary<string, ActionListRow>(StringComparer.OrdinalIgnoreCase);

        foreach (var line in lines)
        {
            if (!line.StartsWith("|", StringComparison.Ordinal))
                continue;

            var backtickedValues = Regex.Matches(line, @"`([^`]+)`")
                .Select(match => match.Groups[1].Value)
                .ToArray();

            if (backtickedValues.Length < 3)
                continue;

            var actionId = backtickedValues[0];
            rows[actionId] = new ActionListRow(
                actionId,
                backtickedValues[1],
                backtickedValues[2]);
        }

        return rows;
    }

    private sealed record ActionListRow(string ActionId, string ImplementationKind, string CommandStatus);
}
