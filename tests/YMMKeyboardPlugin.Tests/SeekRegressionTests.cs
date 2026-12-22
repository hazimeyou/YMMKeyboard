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
        var result = KeyboardAction.ApplySeek(10, delta, () => position, value => { position = value; writes++; }, () => true);
        Assert.Equal(expected, position);
        Assert.Equal(before == expected ? 0 : 1, writes);
        Assert.Equal(ActionExecutionStatus.Succeeded, result.Status);
        Assert.Contains("preview=unverified", result.Message);
    }

    [Fact]
    public void One_frame_miss_fails_without_command_retry()
    {
        int writes = 0;
        var result = KeyboardAction.ApplySeek(100, 1, () => 10, _ => writes++, () => true);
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
        Assert.False(KeyboardAction.ApplySeek(20, 1, () => { active = false; return 0; },
            _ => calls++, () => active).Succeeded);
        Assert.Equal(0, calls);
        active = true;
        Assert.False(KeyboardAction.ApplySeek(20, 1, () => 0,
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
            Assert.True(KeyboardAction.ApplySeek(5000, step, () => position, value => position = value, () => true).Succeeded);
        }
        Assert.Equal(3342, position);
        KeyboardAction.ApplySeek(int.MaxValue, int.MaxValue, () => position, value => position = value, () => true);
        Assert.Equal(int.MaxValue - 1, position);
    }
}
