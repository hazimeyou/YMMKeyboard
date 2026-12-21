using YMMKeyboardPlugin.Models;
using ToolBox.Items;
using ToolBox.Items.Macro.Settings;
using ToolBox.Settings;
using YukkuriMovieMaker.Project;
using YukkuriMovieMaker.Project.Items;
using YukkuriMovieMaker.UndoRedo;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.Json;
using ToolBox.Commons;

class Probe
{
    [STAThread]
    static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new("ja-JP");
        var path = Path.Combine(AppContext.BaseDirectory, "ToolBox.dll");
        if (!File.Exists(path)) { Console.WriteLine("Unavailable"); return; }
        var version = FileVersionInfo.GetVersionInfo(path).ProductVersion;
        Console.WriteLine(version);
        if (version != "4.0.0+e8ee27a444dd9bd47eb281937bec3655cdb42654")
        { Console.WriteLine("Unsupported"); return; }
        Inspect();
    }

    static void Inspect()
    {
        Console.WriteLine($"Service={typeof(CommandCatalog).Assembly.GetType("ToolBox.Commons.ToolBoxCommandService") != null}");
        var entries = CommandCatalog.GetEntries();
        Exercise();
        CheckMatrix();
        var all = ItemCatalog.GetDraggableItems().SelectMany(item =>
        {
            var definitions = item.GetCommandDefinitions();
            var settingsType = item.SettingsType;
            var settings = definitions.Count == 0 ? null : (ToolItemSettings)Activator.CreateInstance(settingsType)!;
            return definitions.Select(d => new
            {
                owner = item.GetType().Name,
                category = settings!.Category.ToString(),
                d.Name, d.DisplayName, d.RequiresItemParameter
            });
        }).ToArray();
        Console.WriteLine($"entries={entries.Count} definitions={all.Length}");
        if (entries.Count != 51 || all.Length != 58 || !entries.Select(e => e.CommandName).ToHashSet()
            .SetEquals(all.Where(d => !d.RequiresItemParameter).Select(d => d.Name)))
            throw new InvalidOperationException("Unexpected v4 catalog");
        var shortcuts = ToolBox.Items.Shortcuts.ShortcutDefinitions.Allowed
            .Select(d => new { id = d.CommandType.ToString(), d.DisplayName, d.Group }).ToArray();
        Console.WriteLine($"shortcuts={shortcuts.Length}");
        File.WriteAllText("catalog.json", JsonSerializer.Serialize(new { entries, all, shortcuts },
            new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
    }

    // Model the conversion between HidKeyboardLink and Keymacro at the R0 base.
    static void CheckMatrix()
    {
        int same = 0, different = 0, unknown = 0;
        for (int row = 0; row < 6; row++)
        for (int col = 0; col < 7; col++)
        {
            if (!SwitchLayout.TryGetMatrixSwitchName(row, col, out var name)) continue;
            int id = int.Parse(name.AsSpan(2), CultureInfo.InvariantCulture);
            if (!SwitchLayout.TryGetSwitchName(id, out var final)) unknown++;
            else if (name == final) same++;
            else different++;
        }
        Console.WriteLine($"matrix same={same} different={different} unknown={unknown}");
        if ((same, different, unknown) != (7, 20, 4))
            throw new InvalidOperationException("Recheck R0 matrix observations");
    }

    static void Exercise()
    {
        var ctx = new EmptyContext();
        var defs = ItemCatalog.GetDraggableItems().SelectMany(i => i.GetCommandDefinitions()).ToDictionary(d => d.Name);
        if (defs["BookmarkToggleCommand"].CanExecute(ctx, null)) throw new InvalidOperationException();
        var macro = defs["RunMacroItemCommand"];
        var settings = new MacroSettings();
        if (macro.CanExecute(ctx, settings) || macro.CanExecute(ctx, null)) throw new InvalidOperationException();
        settings.Steps.Add(new MacroStep { Kind = MacroStepKind.Wait, WaitMilliseconds = 150 });
        if (!macro.CanExecute(ctx, settings)) throw new InvalidOperationException();
        macro.Execute(ctx, settings);
        if (macro.CanExecute(ctx, settings) || !SpinWait.SpinUntil(() => macro.CanExecute(ctx, settings), 3000))
            throw new InvalidOperationException();
        Console.WriteLine("Bookmark blocked, wait macro busy then ready");
        IToolBoxAddon addon = new Counter();
        var step = addon.GetDraggableItems().Single().GetCommandDefinitions().Single();
        var timer = Stopwatch.StartNew();
        for (int n = 0; n < 10000; n++)
        {
            int delta = n % 3 == 0 ? -1 : 1;
            if (!step.CanExecute(ctx, delta)) throw new InvalidOperationException();
            step.Execute(ctx, delta);
        }
        Console.WriteLine($"counter={ctx.Position} elapsedMs={timer.Elapsed.TotalMilliseconds}");
        if (ctx.Position != 3332) throw new InvalidOperationException();
    }
}

sealed class EmptyContext : IToolBoxContext
{
    public int Position;
    public IReadOnlyList<IItem>? SelectedItems => null;
    public Timeline? Timeline => null;
    public Scenes? Scenes => null;
    public UndoRedoManager? UndoRedoManager => null;
    public T? FindItemSettings<T>() where T : ToolItemSettings => null;
}

sealed class Counter : DraggableItem, IToolBoxAddon
{
    public string Name => "R0";
    public string Description => "Synthetic counter only";
    public string Author => "R0";
    public string Version => "1";
    public string? RepositoryUrl => null;
    public IReadOnlyList<DraggableItem> GetDraggableItems() => [this];
    public IReadOnlyList<ToolItemSettings> GetSettings() => [];
    public override Type SettingsType => typeof(ToolItemSettings);
    public override Type ViewType => typeof(object);
    public override Type? ViewModelType => null;
    public override Type? SettingsViewType => null;
    public override Type? SettingsViewModelType => null;
    public override IReadOnlyList<ToolItemCommandDefinition> GetCommandDefinitions() =>
        [new("R0.Step", (c, p) => c is EmptyContext && p is 1 or -1,
            (c, p) => ((EmptyContext)c).Position += (int)p!, requiresItemParameter: true)];
}
