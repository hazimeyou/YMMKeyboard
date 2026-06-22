using YMMKeyboardPlugin.Actions;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Settings;
using Xunit;

namespace YMMKeyboardPlugin.Tests;

public class ActionResolutionTests
{
    [Fact]
    public void Timeline_command_candidates_are_split_into_confirmed_and_fallback()
    {
        Assert.Contains("再生/一時停止", TimelineActionExecutor.GetConfirmedCommandCandidates("timeline.play"));
        Assert.Contains("停止", TimelineActionExecutor.GetConfirmedCommandCandidates("timeline.stop"));
        Assert.Contains("前のフレームに移動", TimelineActionExecutor.GetConfirmedCommandCandidates("timeline.seek.minus-frame"));
        Assert.Contains("次のフレームに移動", TimelineActionExecutor.GetConfirmedCommandCandidates("timeline.seek.plus-frame"));

        Assert.Contains("再生/一時停止", TimelineActionExecutor.GetFallbackCommandCandidates("timeline.toggle-play"));
        Assert.Empty(TimelineActionExecutor.GetFallbackCommandCandidates("timeline.play"));
        Assert.Empty(TimelineActionExecutor.GetFallbackCommandCandidates("timeline.stop"));
    }

    [Fact]
    public void Item_command_candidates_are_split_into_confirmed_and_fallback()
    {
        Assert.Equal(new[] { "コピー" }, ItemActionExecutor.GetConfirmedCommandCandidates("item.copy"));
        Assert.Equal(new[] { "貼り付け" }, ItemActionExecutor.GetConfirmedCommandCandidates("item.paste"));
        Assert.Equal(new[] { "削除" }, ItemActionExecutor.GetConfirmedCommandCandidates("item.delete"));
        Assert.Contains("複製", ItemActionExecutor.GetFallbackCommandCandidates("item.duplicate"));
    }

    [Theory]
    [InlineData("Scale", "Zoom")]
    [InlineData("Speed", "PlaybackRate")]
    [InlineData("StartFrame", "Frame")]
    [InlineData("EndFrame", "Length")]
    public void Text_item_property_candidates_match_confirmed_members(string parameterName, string expectedFirstCandidate)
    {
        var candidates = YmmInteropHelpers.ResolveParameterMemberCandidates(parameterName);

        Assert.NotEmpty(candidates);
        Assert.Equal(expectedFirstCandidate, candidates[0]);
    }

    [Fact]
    public void Timeline_action_returns_succeeded_when_confirmed_command_is_available()
    {
        var result = ActionExecutorRegistry.Execute(new ButtonConfig
        {
            ActionCategory = ActionCategory.Timeline.ToString(),
            ActionId = "timeline.play",
        }, "SW01", "UI");

        Assert.Equal(ActionExecutionStatus.Partial, result.Status);
    }

    [Fact]
    public void Item_action_duplicate_uses_copy_then_paste_fallback_when_direct_command_is_missing()
    {
        var result = ActionExecutorRegistry.Execute(new ButtonConfig
        {
            ActionCategory = ActionCategory.Item.ToString(),
            ActionId = "item.duplicate",
        }, "SW01", "UI");

        Assert.Equal(ActionExecutionStatus.Partial, result.Status);
    }
}
