using System.Windows.Input;
using WpfKey = System.Windows.Input.Key;
using YMMKeyboardPlugin.Actions;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Settings;
using Xunit;

namespace YMMKeyboardPlugin.Tests;

public class ExecutorTests
{
    [Fact]
    public void Unknown_action_does_not_crash()
    {
        var result = ActionExecutorRegistry.Execute(new ButtonConfig
        {
            ActionCategory = "Timeline",
            ActionId = "not.a.real.action",
            ActionName = "not a real action",
        }, "SW01", "UIキーボード");

        Assert.Equal(ActionExecutionStatus.Unsupported, result.Status);
    }

    [Fact]
    public void ItemParameter_executor_returns_partial_when_reflection_fails()
    {
        var previous = ItemParameterActionExecutor.TargetResolver;
        try
        {
            ItemParameterActionExecutor.TargetResolver = _ => new object[]
            {
                new DummyItem { X = "not-a-number" }
            };

            var result = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.ItemParameter.ToString(),
                ActionId = "item.parameter.adjust",
                Parameter = "Target=SelectedItems;ParameterName=X;Operation=Add;Value=10",
            }, "SW01", "UIキーボード");

            Assert.Equal(ActionExecutionStatus.Partial, result.Status);
            Assert.True(result.Succeeded);
        }
        finally
        {
            ItemParameterActionExecutor.TargetResolver = previous;
        }
    }

    [Fact]
    public void ItemParameter_executor_does_not_crash_for_animation_like_property()
    {
        var previous = ItemParameterActionExecutor.TargetResolver;
        try
        {
            ItemParameterActionExecutor.TargetResolver = _ => new object[]
            {
                new DummyAnimationItem(),
            };

            var result = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.ItemParameter.ToString(),
                ActionId = "item.parameter.adjust",
                Parameter = "Target=SelectedItems;ParameterName=Scale;Operation=Add;Value=10",
            }, "SW01", "UI");

            Assert.Equal(ActionExecutionStatus.Partial, result.Status);
            Assert.True(result.Succeeded);
        }
        finally
        {
            ItemParameterActionExecutor.TargetResolver = previous;
        }
    }

    [Fact]
    public void EndFrame_adjustment_targets_length()
    {
        var previous = ItemParameterActionExecutor.TargetResolver;
        try
        {
            var item = new DummyLengthItem { Frame = 20, Length = 5 };
            ItemParameterActionExecutor.TargetResolver = _ => new object[] { item };

            var result = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.ItemParameter.ToString(),
                ActionId = "item.parameter.adjust",
                Parameter = "Target=SelectedItems;ParameterName=EndFrame;Operation=Add;Value=10",
            }, "SW01", "UI");

            Assert.Equal(ActionExecutionStatus.Succeeded, result.Status);
            Assert.Equal(15, item.Length);
        }
        finally
        {
            ItemParameterActionExecutor.TargetResolver = previous;
        }
    }

    [Fact]
    public void Shortcut_executor_uses_injected_sender()
    {
        var previous = ShortcutActionExecutor.ShortcutSender;
        var fake = new FakeShortcutSender();
        try
        {
            ShortcutActionExecutor.ShortcutSender = fake;

            var result = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.Shortcut.ToString(),
                ActionId = "shortcut.send",
                Parameter = "Gesture=Ctrl+S;Mode=Tap",
            }, "SW01", "UIキーボード");

            Assert.Equal(ActionExecutionStatus.Succeeded, result.Status);
            Assert.Single(fake.Taps);
            Assert.Equal(WpfKey.S, fake.Taps[0].Key);
            Assert.Equal(ModifierKeys.Control, fake.Taps[0].Modifiers);
        }
        finally
        {
            ShortcutActionExecutor.ShortcutSender = previous;
        }
    }

    [Fact]
    public void Shortcut_executor_supports_single_key_tap_without_modifiers()
    {
        var previous = ShortcutActionExecutor.ShortcutSender;
        var fake = new FakeShortcutSender();
        try
        {
            ShortcutActionExecutor.ShortcutSender = fake;

            var result = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.Shortcut.ToString(),
                ActionId = "shortcut.send",
                Parameter = "Gesture=A;Mode=Tap",
            }, "SW01", "UI");

            Assert.Equal(ActionExecutionStatus.Succeeded, result.Status);
            Assert.Single(fake.KeyTaps);
            Assert.Equal(0x41, fake.KeyTaps[0]);
        }
        finally
        {
            ShortcutActionExecutor.ShortcutSender = previous;
        }
    }

    private sealed class DummyItem
    {
        public string X { get; set; } = string.Empty;
    }

    private sealed class DummyAnimationItem
    {
        public DummyAnimation X { get; set; } = new();
    }

    private sealed class DummyAnimation
    {
        public string Label { get; set; } = "no numeric value";
    }

    private sealed class DummyLengthItem
    {
        public int Frame { get; set; }
        public int Length { get; set; }
    }

    private sealed class FakeShortcutSender : IShortcutSender
    {
        public string? LastFailureDetail => null;
        public List<KeyGesture> Taps { get; } = new();
        public List<ushort> KeyTaps { get; } = new();

        public bool SendKeyTap(ushort virtualKey)
        {
            KeyTaps.Add(virtualKey);
            return true;
        }

        public bool SendKeyDown(ushort virtualKey)
        {
            return true;
        }

        public bool SendKeyUp(ushort virtualKey)
        {
            return true;
        }

        public bool SendShortcutTap(KeyGesture gesture)
        {
            Taps.Add(gesture);
            return true;
        }

        public bool SendShortcutSequence(IEnumerable<KeyGesture> gestures)
        {
            Taps.AddRange(gestures);
            return true;
        }
    }
}
