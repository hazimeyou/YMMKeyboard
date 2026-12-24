using YMMKeyboardPlugin.Actions;
using YMMKeyboardPlugin.Models;
using Xunit;

namespace YMMKeyboardPlugin.Tests;

public sealed class SeekRegressionTests
{
    [Theory]
    [InlineData("timeline.seek.plus-frame", 2, 4)]
    [InlineData("timeline.seek.minus-frame", 2, 0)]
    [InlineData("timeline.seek.plus-seconds", 2, 5)]
    [InlineData("timeline.seek.minus-seconds", 7, 4)]
    [InlineData("timeline.go-start", 5, 0)]
    [InlineData("timeline.go-end", 5, 9)]
    [InlineData("timeline.seek.plus-frame", 9, 9)]
    [InlineData("timeline.seek.minus-frame", 0, 0)]
    public void Six_actions_use_clamped_absolute_positions(string id, int before, int expected)
    {
        int position = before, writes = 0;
        int delta = TimelineActionExecutor.SeekDelta(id, 2, 0.1, 25)!.Value;
        var result = ApplySeek(10, delta, () => position, value => { position = value; writes++; }, () => true);
        Assert.Equal(expected, position);
        Assert.Equal(before == expected ? 0 : 1, writes);
        Assert.Equal(ActionExecutionStatus.Succeeded, result.Status);
        Assert.Contains("preview=unverified", result.Message);
    }

    [Fact]
    public void One_frame_miss_fails_without_command_retry()
    {
        int writes = 0;
        var result = ApplySeek(100, 1, () => 10, _ => writes++, () => true);
        Assert.Equal(1, writes);
        Assert.False(result.Succeeded);
        Assert.Null(TimelineActionExecutor.SeekDelta("timeline.seek.plus-seconds", 1, 1, double.NaN));
        Assert.Null(TimelineActionExecutor.SeekDelta("timeline.seek.plus-seconds", 1, 1, 0));
    }

    [Fact]
    public void Project_change_before_or_after_write_is_not_success()
    {
        int calls = 0;
        bool active = true;
        Assert.False(ApplySeek(20, 1, () => { active = false; return 0; },
            _ => calls++, () => active).Succeeded);
        Assert.Equal(0, calls);
        active = true;
        Assert.False(ApplySeek(20, 1, () => 0,
            _ => { active = false; calls++; }, () => active).Succeeded);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void Continuous_direction_changes_and_overflow()
    {
        int position = 10;
        for (int n = 0; n < 10000; n++)
        {
            int step = n % 3 == 0 ? -1 : 1;
            Assert.True(ApplySeek(5000, step, () => position, value => position = value, () => true).Succeeded);
        }
        Assert.Equal(3342, position);
        ApplySeek(int.MaxValue, int.MaxValue, () => position, value => position = value, () => true);
        Assert.Equal(int.MaxValue - 1, position);
    }
    private static ActionExecutionResult ApplySeek(int length, int delta, Func<int> read,
        Action<int> write, Func<bool> sameTarget) =>
        new PreviewSeekQueue(read, () => length, () => !sameTarget() ? null : target =>
        {
            write(target);
            return Task.CompletedTask;
        }).Submit(delta, sameTarget);

    [Fact]
    public void Ymm_reference_has_preview_and_active_timeline_contract() =>
        Assert.True(YmmPreviewSeek.IsCompatible);

    [Theory]
    [InlineData("plus-frame", "Frames=3", 3)]
    [InlineData("minus-frame", "7", -7)]
    [InlineData("plus-frame", "Frames=abc", null)]
    [InlineData("plus-frame", "0", null)]
    [InlineData("plus-seconds", "2", 60)]
    [InlineData("plus-seconds", "Seconds=1.5", 45)]
    [InlineData("minus-seconds", "{\"Seconds\":0.5}", -15)]
    [InlineData("minus-seconds", "", -30)]
    [InlineData("plus-seconds", "Seconds=abc", null)]
    [InlineData("plus-seconds", "1e300", null)]
    [InlineData("plus-seconds", "NaN", null)]
    public void Parse_numeric_and_named_seek_parameters(string action, string raw, int? expected)
    {
        Assert.Equal(expected, TimelineActionExecutor.ParseDelta("timeline.seek." + action, raw,
            ActionParameterBag.Parse(raw).Values, 30));
    }

    [Fact]
    public async Task Busy_preview_coalesces_300_steps_without_losing_clamped_reversals()
    {
        int position = 0;
        List<int> calls = [];
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var queue = new PreviewSeekQueue(() => position, () => 150, () => async target =>
        {
            calls.Add(target);
            await gate.Task;
            position = target;
        });
        var tasks = Enumerable.Range(0, 300).Select(i => queue.Submit(i < 200 ? 1 : -1, () => true).Completion!).ToArray();
        Assert.Equal([1], calls);
        gate.SetResult();
        var results = await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.All(results, r => Assert.True(r.Succeeded));
        Assert.Equal([1, 49], calls);
        Assert.Equal(49, position);
    }

    [Fact]
    public async Task Disconnect_discards_only_stale_deltas_and_never_replays_them()
    {
        int position = 0;
        bool attached = true;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var queue = new PreviewSeekQueue(() => position, () => 100, () => async target =>
        {
            await gate.Task;
            position = target;
        });
        var sent = queue.Submit(1, () => attached);
        var queued = queue.Submit(10, () => attached);
        attached = false;
        var keyboard = queue.Submit(1, () => true);
        gate.SetResult();
        Assert.True((await sent.Completion!).Succeeded);
        Assert.False((await queued.Completion!).Succeeded);
        Assert.True((await keyboard.Completion!).Succeeded);
        Assert.Equal(2, position);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Inflight_failure_or_project_change_cancels_backlog(bool fault)
    {
        int calls = 0;
        bool active = true;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var queue = new PreviewSeekQueue(() => 1, () => 10, () => !active ? null : target =>
        {
            calls++;
            return gate.Task;
        });
        var first = queue.Submit(1, () => true);
        var second = queue.Submit(2, () => true);
        if (fault) gate.SetException(new InvalidOperationException("render failed"));
        else { active = false; gate.SetResult(); }
        Assert.False((await first.Completion!).Succeeded);
        Assert.False((await second.Completion!).Succeeded);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void Reentrant_or_missing_preview_does_not_write_again()
    {
        int position = 0;
        PreviewSeekQueue? queue = null;
        queue = new PreviewSeekQueue(() => position, () => 10, () => target =>
        {
            Assert.False(queue!.Submit(1, () => true).Succeeded);
            position = target;
            return Task.CompletedTask;
        });
        Assert.True(queue.Submit(1, () => true).Succeeded);
        Assert.Equal(1, position);
        Assert.False(new PreviewSeekQueue(() => position, () => 10, () => null).Submit(1, () => true).Succeeded);
    }
}
