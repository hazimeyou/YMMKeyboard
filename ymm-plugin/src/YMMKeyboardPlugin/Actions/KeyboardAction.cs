using YMMKeyboardPlugin.Key;
using YMMKeyboardPlugin.Models;
using YukkuriMovieMaker.Project;

namespace YMMKeyboardPlugin.Actions;

public class KeyboardAction : ITimelineToolViewModel, INotifyPropertyChanged
{
    private static long generation;
    private static PreviewSeekQueue? queue;
    internal static long Generation => Interlocked.Read(ref generation);
    public static Timeline? TimelineInstance { get; private set; }
    public Timeline Timeline { get; set; } = null!;

    public void SetTimelineToolInfo(TimelineToolInfo info)
    {
        Timeline = info.Timeline;
        SyncTimelineToolInfo(info);
    }

    public static void SyncTimelineToolInfo(TimelineToolInfo info)
    {
        if (ReferenceEquals(TimelineInstance, info.Timeline)) return;
        TimelineInstance = info.Timeline;
        queue = null;
        Interlocked.Increment(ref generation);
    }

    public static void PlusSeekFrame(int frames) => SeekByFrames(frames);
    public static void MinusSeekFrame(int frames) => SeekByFrames(-frames);
    public static void PlusFrame(int frames) => PlusSeekFrame(frames);
    public static void MinusFrame(int frames) => MinusSeekFrame(frames);

    private static void SeekByFrames(int frames)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.HasShutdownStarted) return;
        var expected = Generation;
        void Run()
        {
            if (expected == Generation && TimelineInstance is { } timeline)
                SeekTimeline(timeline, frames);
        }
        if (dispatcher.CheckAccess()) Run();
        else dispatcher.InvokeAsync(Run);
    }

    internal static ActionExecutionResult SeekTimeline(Timeline timeline, int delta, KeyEvent? input = null)
    {
        if (Application.Current is not { } app || !app.Dispatcher.CheckAccess())
            return ActionExecutionResult.Skipped("No UI dispatcher");
        var expected = Generation;
        bool SameTarget() => expected == Generation && ReferenceEquals(timeline, TimelineInstance) &&
            !app.Dispatcher.HasShutdownStarted;
        bool Fresh() => SameTarget() && (input is null ||
            (input.TimelineGeneration == expected && !input.Connection.IsCancellationRequested &&
             Environment.TickCount64 - input.ReceivedTicks <= 250 &&
             (app is IPreviewSeekHost || YmmInteropHelpers.IsHostProcessForeground())));
        queue ??= new PreviewSeekQueue(() => timeline.CurrentFrame, () => timeline.Length,
            () => SameTarget() ? YmmPreviewSeek.Resolve(app, timeline) : null);
        return queue.Submit(delta, Fresh);
    }

#pragma warning disable CS0067
    public event PropertyChangedEventHandler? PropertyChanged;
#pragma warning restore CS0067
}
