using System.IO;
using System.Text;
using System.Windows.Threading;
using YMMKeyboardPlugin;
using YMMKeyboardPlugin.Hid;
using YMMKeyboardPlugin.Key;
using YMMKeyboardPlugin.Mapping;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Settings;
using YMMKeyboardPlugin.Actions;
using System.Reflection;
using System.Windows;
using ToolBox.Commons;
using ToolBox.Settings;
using YMMKeyboardPlugin.Integration.ToolBox;
using YukkuriMovieMaker.Project;
using YukkuriMovieMaker.Project.Items;
using YukkuriMovieMaker.UndoRedo;
using Session = YMMKeyboardPlugin.Integration.ToolBox.ToolBoxProbeSession;

class Program
{
    static void Check(bool condition, string test)
    {
        if (!condition) throw new InvalidOperationException(test);
        Console.WriteLine(test);
    }

    [STAThread]
    static void Main(string[] args)
    {
        var logs = Directory.CreateTempSubdirectory("r1-logs-");
        Environment.SetEnvironmentVariable("YMMK_DIAGNOSTICS_DIR", logs.FullName);
        Environment.SetEnvironmentVariable("YMMK_INPUT_DIAGNOSTICS_DIR", logs.FullName);
        var app = new FixtureApp { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        Check(ToolBoxBridge.ReadCatalog().Status == "Missing", "missing");
        if (args is ["--upgrade", var original])
        {
            UpgradeFixture.Run(original);
            return;
        }
        if (args is ["--missing"])
        {
            CheckMissingWindow();
            return;
        }
        if (args is ["--model", var media, var project])
        {
            SeekFixture.Run(media, project);
            return;
        }
        Assembly.Load("ToolBox");
        if (args is ["--service"])
        {
            var menu = ActionCatalog.GetDefinitions(ActionCategory.ToolBox).ToList();
            Check(menu.Any(x => x.Id == "v3:InsertIntoGroupItemCommand"), $"v3 menu ({menu.Count})");
            return;
        }
        if (args.Length == 0)
        {
            Check(ToolBoxBridge.ReadCatalog().Status == "Unsupported", "unsupported");
            CheckMissingWindow();
            return;
        }
        Check(ToolBoxBridge.ReadCatalog() is { Status: "Ready", Entries.Count: 51 }, "v4 catalog");
        Check(Task.Run(() => ToolBoxBridge.ReadCatalog().Status).Result == "WrongThread", "off-thread");
        Run(app, args[0]);
    }

    static void CheckMissingWindow()
    {
        var temp = Directory.CreateTempSubdirectory("r1-missing-");
        YMMKeyboardSettings.SettingsDirectoryPathResolver = () => temp.FullName;
        var settings = new YMMKeyboardSettings();
        settings.SetUiButtonConfig("SW01", new ButtonConfig
        {
            ActionCategory = "ToolBox", ActionName = "停止", ActionId = "Missing.Command", Parameter = "a=1"
        });
        var original = File.ReadAllBytes(settings.GetSettingsFilePath());
        var window = new YMMKeyboardPlugin.Views.KeyboardMappingWindow();
        var actions = (System.Windows.Controls.ComboBox)window.FindName("ActionComboBox");
        Check(actions.SelectedItem is ActionDefinition { Id: "Missing.Command", Category: ActionCategory.ToolBox },
            "missing provider keeps UI selection");
        window.Close();
        Check(original.SequenceEqual(File.ReadAllBytes(settings.GetSettingsFilePath())), "no implicit rewrite");
        using var link = new HidKeyboardLink(null, null, "", "");
        int seen = 0;
        link.KeyEventReceived += (_, input) =>
        {
            YMMKeyboardPlugin.Diagnostics.InputDiagnostics.RecordInputReceived(input);
            seen++;
        };
        var bytes = Encoding.ASCII.GetBytes("K_0_0:P");
        link.ParseReport("00112233", new SerialKeyboardDevice("00112233"), bytes, bytes.Length);
        Check(seen == 1, "input diagnostics independent of provider");
    }

    static void CheckMappingWindow()
    {
        var temp = Directory.CreateTempSubdirectory("r1-settings-");
        YMMKeyboardSettings.SettingsDirectoryPathResolver = () => temp.FullName;
        var settings = new YMMKeyboardSettings();
        var window = new YMMKeyboardPlugin.Views.KeyboardMappingWindow();
        var categories = (System.Windows.Controls.ComboBox)window.FindName("CategoryComboBox");
        var actions = (System.Windows.Controls.ComboBox)window.FindName("ActionComboBox");
        categories.SelectedItem = ActionCatalog.GetDisplayCategoryName(ActionCategory.ToolBox);
        Check(actions.Items.Count == 52 && !File.Exists(settings.GetSettingsFilePath()), "UI dynamic list without save");
        actions.SelectedItem = actions.Items.Cast<ActionDefinition>().Single(x => x.Id == Session.Ping);
        window.Close();
        var restored = new YMMKeyboardSettings().GetUiButtonConfig("SW01");
        Check(restored.ActionCategory == "ToolBox" && restored.ActionId == Session.Ping &&
            ActionExecutorRegistry.Execute(restored, "SW01", "UI").Status == ActionExecutionStatus.Unsupported,
            "UI assignment persisted, execution blocked");
    }

    static void TestInput(Dispatcher dispatcher, Session gate)
    {
        using var hid = new HidKeyboardLink(null, null, "", "");
        var device = new SerialKeyboardDevice("AABBCCDD");
        var resolver = new MappingResolver((uid, key) => uid == "aabbccdd" && key == "SW36"
            ? new ButtonConfig { ActionName = Session.Ping, ActionId = Session.Ping, ActionCategory = "ToolBox" }
            : null);
        var pipeline = new InputActionPipeline(resolver, request =>
        {
            dispatcher.VerifyAccess();
            if (request.Category != "ToolBox" || gate.Prepare(request.ActionId)?.Invoke() != Session.Result.Invoked)
                throw new InvalidOperationException("Ping rejected");
            return ActionExecutionResult.Success();
        });
        using var state = new KeyboardInputState(resolver, pipeline, () => 1);
        hid.KeyEventReceived += (_, input) => state.Submit(input, dispatcher);
        hid.InputReset += state.ClearDevice;
        void Feed(string payload)
        {
            var bytes = Encoding.ASCII.GetBytes(payload);
            hid.ParseReport(device.Uid, device, bytes, bytes.Length);
        }
        void Drain()
        {
            var frame = new DispatcherFrame();
            dispatcher.BeginInvoke(DispatcherPriority.Background, () => frame.Continue = false);
            Dispatcher.PushFrame(frame);
        }

        // Hold the STA until enqueue has finished. Stale and saturated batches must never reach Ping.
        Task.Run(() =>
        {
            Feed("SW36:P");
            Feed("YMMK_RESET");
            for (var i = 0; i < KeyboardInputState.QueueLimit; i++)
                Feed(i % 2 == 0 ? "SW36:P" : "SW36:R");
        }).GetAwaiter().GetResult();
        Drain();
        Task.Run(() => { Feed("SW36:P"); Feed("SW36:R"); }).GetAwaiter().GetResult();
        Drain();
    }

    static void Run(Application app, string addon)
    {
        string[] ids = ["SeekToNextFrame", "SeekToPreviousFrame", "SeekToNextSecond", "SeekToPreviousSecond", "SeekToStart", "SeekToEnd"];
        foreach (var id in ids)
        {
            var shortcut = ToolBox.Items.Shortcuts.ShortcutDefinitions.Allowed.Single(x => x.CommandType.ToString() == id);
            Console.WriteLine($"{id} CanExecute(no host)={shortcut.CanExecute(null)}");
        }
        Console.WriteLine(AddonLoader.AddonDirectory);
        if (!Path.GetFullPath(AddonLoader.AddonDirectory).StartsWith(AppContext.BaseDirectory, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Unsafe watcher path");
        var root = Directory.CreateTempSubdirectory("r1-");
        var active = root.CreateSubdirectory("active");
        var empty = root.CreateSubdirectory("empty");
        File.Copy(addon, Path.Combine(active.FullName, "R1Ping.dll"));
        var changes = 0;
        void Changed(object? sender, EventArgs e) => changes++;
        AddonLoader.AddonsChanged += Changed;
        try
        {
            AddonLoader.LoadAddons(active.FullName);
            Check(ToolBoxBridge.ReadCatalog().Entries.Single(e => e.Id == Session.Ping).DisplayName == Session.Ping, "registered");
            var addonHandle = AddonLoader.GetLoadedAddons().Single();
            var def = addonHandle.DraggableItems.Single().GetCommandDefinitions().Single();
            var context = new Empty();
            Session.Target? current = new(new object(), 1);
            int count = 0;
            bool enabled = true;
            Action callback = () => count++;
            using var gate = new Session(app.Dispatcher,
                () => AddonLoader.GetLoadedAddons().Contains(addonHandle) ? current : null,
                () => enabled && def.CanExecute(context, callback), () => def.Execute(context, callback));
            Func<Session.Result> Prepare() => gate.Prepare(def.Name)!;
            var ticket = Prepare();
            Check(ticket() == Session.Result.Invoked && ticket() == Session.Result.Rejected && count == 1, "single-use");
            Check(ActionCatalog.GetDefinitions(ActionCategory.ToolBox).Single(e => e.Id == Session.Ping)
                .ImplementationKind == ActionImplementationKind.Unsupported, "assignment only");
            CheckMappingWindow();
            int viaInput = 0;
            callback = () => viaInput++;
            TestInput(app.Dispatcher, gate);
            Check(viaInput == 1, "synthetic HID -> UID mapping -> UI dispatcher -> real addon");
            callback = () => count++;
            ticket = Prepare();
            current = current with { Generation = 2 };
            Check(ticket() == Session.Result.Rejected, "target generation");
            ticket = Prepare();
            current = new(new object(), 2);
            Check(ticket() == Session.Result.Rejected, "project change");
            ticket = Prepare();
            current = null;
            Check(ticket() == Session.Result.Rejected && Prepare() == null, "inactive");
            current = new(new object(), 3);
            enabled = false;
            Check(Prepare()() == Session.Result.Rejected, "disabled");
            enabled = true;
            ticket = Prepare();
            Check(Task.Run(ticket).Result == Session.Result.Rejected, "wrong dispatcher");
            Check(gate.Prepare("Delete") == null && count == 1, "no fallback");
            callback = () => { if (Prepare() != null) throw new InvalidOperationException(); count++; };
            for (int n = 0; n < 1000; n++)
                if (Prepare()() != Session.Result.Invoked) throw new InvalidOperationException();
            Check(count == 1001, "1000 pings with nested rejection");
            ticket = Prepare();
            AddonLoader.LoadAddons(empty.FullName);
            Check(ticket() == Session.Result.Rejected && Prepare() == null, "unloaded before dispatch");
            gate.Dispose();
            Check(gate.Prepare(Session.Ping) == null, "disposed");
        }
        finally
        {
            AddonLoader.AddonsChanged -= Changed;
            AddonLoader.LoadAddons(empty.FullName);
        }
        Check(changes == 2 && AddonLoader.GetLoadedAddons().Count == 0 &&
            ToolBoxBridge.ReadCatalog().Entries.Count == 51, "unregistered");
    }
}

sealed class Empty : IToolBoxContext
{
    public IReadOnlyList<IItem>? SelectedItems => null;
    public Timeline? Timeline => null;
    public Scenes? Scenes => null;
    public UndoRedoManager? UndoRedoManager => null;
    public T? FindItemSettings<T>() where T : ToolItemSettings => null;
}

// This host simulates preview dispatch only. It does not render video.
sealed class FixtureApp : Application, IPreviewSeekHost
{
    public Timeline? Active { get; set; }
    public int Calls { get; private set; }
    public Func<int, Task>? Resolve(Timeline timeline) =>
        ReferenceEquals(Active, timeline) ? frame =>
        {
            Calls++;
            timeline.CurrentFrame = frame;
            return Task.CompletedTask;
        } : null;
}
