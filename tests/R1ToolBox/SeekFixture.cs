using System.IO;
using System.Text;
using System.Windows.Threading;
using YMMKeyboardPlugin;
using YMMKeyboardPlugin.Hid;
using YMMKeyboardPlugin.Key;
using YMMKeyboardPlugin.Mapping;
using Newtonsoft.Json;
using YMMKeyboardPlugin.Actions;
using YMMKeyboardPlugin.Settings;
using YukkuriMovieMaker.Plugin;
using YukkuriMovieMaker.Project;
using YukkuriMovieMaker.Project.Items;

internal static class SeekFixture
{
    // Isolated STA only. No host window or preview renderer.
    internal static void Run(string media, string output)
    {
        if (!File.Exists(media)) throw new FileNotFoundException(media);
        var timeline = new Timeline();
        timeline.VideoInfo.Width = 1280;
        timeline.VideoInfo.Height = 720;
        timeline.VideoInfo.FPS = 30;
        timeline.Items = [new VideoItem { FilePath = Path.GetFullPath(media), Frame = 0, Layer = 0, Length = 300 }];
        timeline.RefreshTimelineLengthAndMaxLayer();
        var scenes = new Scenes(false);
        scenes.AddScene(timeline);
        var project = new Project(0, scenes, "", "", new());
        var settings = new JsonSerializerSettings
        {
            TypeNameHandling = TypeNameHandling.Auto,
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore
        };
        var json = JsonConvert.SerializeObject(project, settings);
        // Only round-trip the object we just created, never a supplied project.
        var restored = JsonConvert.DeserializeObject<Project>(json, settings)!.Timelines.Single();
        restored.RefreshTimelineLengthAndMaxLayer();
        var item = (VideoItem)restored.Items.Single();
        if (restored.Length != 300 || item.FilePath != Path.GetFullPath(media) || restored.VideoInfo.FPS != 30)
            throw new InvalidOperationException("Invalid fixture");
        restored.SelectedItems = [item];
        var active = new Scenes(false);
        active.AddScene(restored);
        var info = new TimelineToolInfo(restored, active, active.UndoRedoManager, active.AsyncAwaitStatus);
        new KeyboardAction().SetTimelineToolInfo(info);

        void Seek(string id, int expected)
        {
            var result = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = "Timeline", ActionId = "timeline." + id
            }, "SW36", "UI");
            if (!result.Succeeded || restored.CurrentFrame != expected || item.Frame != 0 ||
                item.Layer != 0 || item.Length != 300 || !ReferenceEquals(restored.SelectedItems.Single(), item))
                throw new InvalidOperationException($"{id} expected={expected} actual={restored.CurrentFrame} {result.Message}");
        }

        Seek("seek.plus-frame", 1);
        Seek("seek.minus-frame", 0);
        Seek("seek.minus-frame", 0);
        Seek("seek.plus-seconds", 30);
        Seek("seek.minus-seconds", 0);
        Seek("go-end", 299);
        Seek("seek.plus-frame", 299);
        Seek("go-start", 0);
        for (int i = 1; i <= 200; i++) Seek("seek.plus-frame", i);
        for (int i = 199; i >= 100; i--) Seek("seek.minus-frame", i);
        Console.WriteLine("Model: six seeks, boundaries, 300 consecutive steps, final=100, selection unchanged");
        Seek("go-start", 0);
        TestRotary(restored, item);
        using var file = new FileStream(output, FileMode.CreateNew);
        using var writer = new StreamWriter(file);
        writer.Write(json);
    }

    private static void TestRotary(Timeline timeline, VideoItem selected)
    {
        var app = System.Windows.Application.Current;
        var temp = Directory.CreateTempSubdirectory("r1-rotary-");
        YMMKeyboardSettings.SettingsDirectoryPathResolver = () => temp.FullName;
        var settings = new YMMKeyboardSettings();
        var device = new SerialKeyboardDevice("abcd0123");
        foreach (var key in new[] { "SW36", "SW37" })
        {
            var id = key == "SW36" ? "timeline.seek.plus-frame" : "timeline.seek.minus-frame";
            settings.SetDeviceButtonConfig(device.Uid, key, new ButtonConfig
            {
                ActionName = ActionCatalog.Find(YMMKeyboardPlugin.Models.ActionCategory.Timeline, id)!.DisplayName,
                ActionId = id, ActionCategory = "Timeline", Parameter = "Frames=1"
            });
        }
        var loaded = new YMMKeyboardSettings();
        var resolver = new MappingResolver();
        var enabled = false;
        int accepted = 0;
        var pipeline = new InputActionPipeline(resolver, request =>
        {
            var result = InputActionPipeline.DispatchOnUi(request, () => enabled);
            if (result.Succeeded) accepted++;
            return result;
        });
        using var input = new KeyboardInputState(resolver, pipeline, () => loaded.RotarySensitivity);
        using var hid = new HidKeyboardLink(null, null, "", "");
        hid.KeyEventReceived += (_, ev) =>
        {
            YMMKeyboardPlugin.Diagnostics.InputDiagnostics.RecordInputReceived(ev);
            input.Submit(ev, app.Dispatcher);
        };
        void Feed(int steps)
        {
            Task.Run(() =>
            {
                var key = steps > 0 ? "SW36" : "SW37";
                for (int n = 0; n < Math.Abs(steps); n++)
                foreach (var suffix in new[] { ":P", ":R" })
                {
                    var bytes = Encoding.ASCII.GetBytes(key + suffix);
                    hid.ParseReport(device.Uid, device, bytes, bytes.Length);
                }
            }).GetAwaiter().GetResult();
            var frame = new DispatcherFrame();
            app.Dispatcher.BeginInvoke(DispatcherPriority.Background, () => frame.Continue = false);
            Dispatcher.PushFrame(frame);
        }
        Feed(1);
        if (accepted != 0 || timeline.CurrentFrame != 0) throw new InvalidOperationException("Inactive seek");
        enabled = true;
        Feed(1);
        if (accepted != 1 || timeline.CurrentFrame != 1) throw new InvalidOperationException("Single step");
        Feed(-1);
        if (accepted != 2 || timeline.CurrentFrame != 0) throw new InvalidOperationException("Reverse step");
        var timer = System.Diagnostics.Stopwatch.StartNew();
        for (int batch = 0; batch < 12; batch++) Feed(batch < 8 ? 25 : -25);
        timer.Stop();
        YMMKeyboardPlugin.Diagnostics.InputDiagnostics.Flush();
        using var report = System.Text.Json.JsonDocument.Parse(File.ReadAllText(
            YMMKeyboardPlugin.Diagnostics.InputDiagnosticWriter.GetDefaultOutputPath()));
        if (report.RootElement.GetProperty("events").GetArrayLength() > 1024 ||
            report.RootElement.GetProperty("evictedEventCount").GetInt64() <= 0)
            throw new InvalidOperationException("Diagnostic window not bounded");
        if (accepted != 302 || timeline.CurrentFrame != 100 || selected.Frame != 0 ||
            selected.Length != 300 || !ReferenceEquals(timeline.SelectedItems.Single(), selected))
            throw new InvalidOperationException($"Rotary accepted={accepted} position={timeline.CurrentFrame}");
        Console.WriteLine($"HID model: 300 steps in {timer.ElapsedMilliseconds}ms, final=100, foreground simulated");
    }
}
