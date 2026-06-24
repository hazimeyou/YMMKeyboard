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
        }, "SW01", "UI");

        Assert.Equal(ActionExecutionStatus.Unsupported, result.Status);
    }

    [Theory]
    [InlineData("Y", "Y", 1, 11)]
    [InlineData("Scale", "Zoom", 2, 12)]
    [InlineData("Opacity", "Opacity", 3, 13)]
    [InlineData("Rotation", "Rotation", 4, 14)]
    [InlineData("Speed", "PlaybackRate", 5, 15)]
    [InlineData("StartFrame", "Frame", 20, 30)]
    [InlineData("EndFrame", "Length", 7, 17)]
    public void ItemParameter_executor_updates_expected_property_names(string parameterName, string targetProperty, double initialValue, double expectedValue)
    {
        var item = new DummyParameterItem
        {
            Y = 0,
            Zoom = 0,
            Opacity = 0,
            Rotation = 0,
            PlaybackRate = 0,
            Frame = 0,
            Length = 0,
        };

        switch (targetProperty)
        {
            case "Y":
                item.Y = initialValue;
                break;
            case "Zoom":
                item.Zoom = initialValue;
                break;
            case "Opacity":
                item.Opacity = initialValue;
                break;
            case "Rotation":
                item.Rotation = initialValue;
                break;
            case "PlaybackRate":
                item.PlaybackRate = initialValue;
                break;
            case "Frame":
                item.Frame = (int)initialValue;
                break;
            case "Length":
                item.Length = (int)initialValue;
                break;
        }

        var previous = ItemParameterActionExecutor.TargetResolver;
        try
        {
            ItemParameterActionExecutor.TargetResolver = _ => new object[] { item };

            var result = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.ItemParameter.ToString(),
                ActionId = "item.parameter.adjust",
                Parameter = $"Target=SelectedItems;ParameterName={parameterName};Operation=Add;Value=10",
            }, "SW01", "UI");

            Assert.Equal(ActionExecutionStatus.Succeeded, result.Status);

            var actual = targetProperty switch
            {
                "Y" => item.Y,
                "Zoom" => item.Zoom,
                "Opacity" => item.Opacity,
                "Rotation" => item.Rotation,
                "PlaybackRate" => item.PlaybackRate,
                "Frame" => item.Frame,
                "Length" => item.Length,
                _ => throw new InvalidOperationException()
            };

            Assert.Equal(expectedValue, actual);
        }
        finally
        {
            ItemParameterActionExecutor.TargetResolver = previous;
        }
    }

    [Fact]
    public void ItemParameter_executor_reports_missing_volume_without_crashing()
    {
        var previous = ItemParameterActionExecutor.TargetResolver;
        try
        {
            ItemParameterActionExecutor.TargetResolver = _ => new object[]
            {
                new DummyParameterItem(),
            };

            var result = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.ItemParameter.ToString(),
                ActionId = "item.parameter.adjust",
                Parameter = "Target=SelectedItems;ParameterName=Volume;Operation=Add;Value=10",
            }, "SW01", "UI");

            Assert.Equal(ActionExecutionStatus.Partial, result.Status);
            Assert.Contains("No property matched: Volume", result.Message);
        }
        finally
        {
            ItemParameterActionExecutor.TargetResolver = previous;
        }
    }

    [Fact]
    public void ItemParameter_executor_updates_animation_value_properties()
    {
        var previous = ItemParameterActionExecutor.TargetResolver;
        try
        {
            var item = new DummyAnimationItem
            {
                Y = new Animation { Value = 11 },
                Zoom = new Animation { Value = 12 },
                Opacity = new Animation { Value = 13 },
                Rotation = new Animation { Value = 14 },
            };

            ItemParameterActionExecutor.TargetResolver = _ => new object[]
            {
                item,
            };

            var yResult = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.ItemParameter.ToString(),
                ActionId = "item.parameter.adjust",
                Parameter = "Target=SelectedItems;ParameterName=Y;Operation=Add;Value=10",
            }, "SW01", "UI");

            var scaleResult = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.ItemParameter.ToString(),
                ActionId = "item.parameter.adjust",
                Parameter = "Target=SelectedItems;ParameterName=Scale;Operation=Add;Value=10",
            }, "SW01", "UI");

            var opacityResult = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.ItemParameter.ToString(),
                ActionId = "item.parameter.adjust",
                Parameter = "Target=SelectedItems;ParameterName=Opacity;Operation=Add;Value=10",
            }, "SW01", "UI");

            var rotationResult = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.ItemParameter.ToString(),
                ActionId = "item.parameter.adjust",
                Parameter = "Target=SelectedItems;ParameterName=Rotation;Operation=Add;Value=10",
            }, "SW01", "UI");

            Assert.Equal(ActionExecutionStatus.Succeeded, yResult.Status);
            Assert.Equal(ActionExecutionStatus.Succeeded, scaleResult.Status);
            Assert.Equal(ActionExecutionStatus.Succeeded, opacityResult.Status);
            Assert.Equal(ActionExecutionStatus.Succeeded, rotationResult.Status);

            Assert.Equal(21, item.Y?.Value);
            Assert.Equal(22, item.Zoom?.Value);
            Assert.Equal(23, item.Opacity?.Value);
            Assert.Equal(24, item.Rotation?.Value);
        }
        finally
        {
            ItemParameterActionExecutor.TargetResolver = previous;
        }
    }

    [Fact]
    public void ItemParameter_executor_reports_animation_update_failure_without_crashing()
    {
        var previous = ItemParameterActionExecutor.TargetResolver;
        try
        {
            ItemParameterActionExecutor.TargetResolver = _ => new object[]
            {
                new DummyAnimationItem { Y = null },
            };

            var result = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.ItemParameter.ToString(),
                ActionId = "item.parameter.adjust",
                Parameter = "Target=SelectedItems;ParameterName=Y;Operation=Add;Value=10",
            }, "SW01", "UI");

            Assert.Equal(ActionExecutionStatus.Partial, result.Status);
            Assert.Contains("animation update unavailable", result.Message, StringComparison.OrdinalIgnoreCase);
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

    [Theory]
    [InlineData("Gesture=Ctrl+S;Mode=Tap", 1, 0, 0, 0)]
    [InlineData("Gesture=Shift+S;Mode=Tap", 1, 0, 0, 0)]
    [InlineData("Gesture=A;Mode=Tap", 0, 1, 0, 0)]
    [InlineData("Gesture=A,Space;Mode=Sequence", 0, 2, 0, 0)]
    [InlineData("Gesture=A;Mode=Down", 0, 0, 0, 1)]
    [InlineData("Gesture=A;Mode=Up", 0, 0, 0, 0, 1)]
    public void Shortcut_executor_uses_injected_sender(string parameter, int expectedShortcutCount, int expectedKeyTapCount, int expectedSequenceCount, int expectedKeyDownCount, int expectedKeyUpCount = 0)
    {
        var previous = ShortcutActionExecutor.ShortcutSender;
        var previousCommandExecutor = ShortcutActionExecutor.ShortcutCommandExecutor;
        var fake = new FakeShortcutSender();
        try
        {
            ShortcutActionExecutor.ShortcutSender = fake;
            ShortcutActionExecutor.ShortcutCommandExecutor = new FakeShortcutCommandExecutor();

            var result = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.Shortcut.ToString(),
                ActionId = "shortcut.send",
                Parameter = parameter,
            }, "SW01", "UI");

            Assert.Equal(ActionExecutionStatus.Succeeded, result.Status);
            Assert.Equal(expectedShortcutCount, fake.Shortcuts.Count);
            Assert.Equal(expectedKeyTapCount, fake.KeyTaps.Count);
            Assert.Equal(expectedSequenceCount, fake.SequenceCount);
            Assert.Equal(expectedKeyDownCount, fake.KeyDowns.Count);
            Assert.Equal(expectedKeyUpCount, fake.KeyUps.Count);
        }
        finally
        {
            ShortcutActionExecutor.ShortcutSender = previous;
            ShortcutActionExecutor.ShortcutCommandExecutor = previousCommandExecutor;
        }
    }

    [Fact]
    public void Shortcut_executor_supports_single_key_tap_without_modifiers()
    {
        var previous = ShortcutActionExecutor.ShortcutSender;
        var previousCommandExecutor = ShortcutActionExecutor.ShortcutCommandExecutor;
        var fake = new FakeShortcutSender();
        try
        {
            ShortcutActionExecutor.ShortcutSender = fake;
            ShortcutActionExecutor.ShortcutCommandExecutor = new FakeShortcutCommandExecutor();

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
            ShortcutActionExecutor.ShortcutCommandExecutor = previousCommandExecutor;
        }
    }

    [Fact]
    public void Shortcut_executor_uses_command_executor_when_available()
    {
        var previous = ShortcutActionExecutor.ShortcutSender;
        var previousCommandExecutor = ShortcutActionExecutor.ShortcutCommandExecutor;
        var fakeSender = new FakeShortcutSender();
        var fakeCommandExecutor = new FakeShortcutCommandExecutor
        {
            TapHandler = gesture =>
            {
                if (gesture.VirtualKey == 0x53)
                    return (true, "Shortcut command executed: Save", "SaveProject");

                return (false, string.Empty, string.Empty);
            }
        };

        try
        {
            ShortcutActionExecutor.ShortcutSender = fakeSender;
            ShortcutActionExecutor.ShortcutCommandExecutor = fakeCommandExecutor;

            var result = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.Shortcut.ToString(),
                ActionId = "shortcut.send",
                Parameter = "Gesture=Ctrl+S;Mode=Tap",
            }, "SW01", "UI");

            Assert.Equal(ActionExecutionStatus.Succeeded, result.Status);
            Assert.Equal("SaveProject", result.ResolvedCommandName);
            Assert.Empty(fakeSender.KeyTaps);
            Assert.Empty(fakeSender.Shortcuts);
        }
        finally
        {
            ShortcutActionExecutor.ShortcutSender = previous;
            ShortcutActionExecutor.ShortcutCommandExecutor = previousCommandExecutor;
        }
    }

    private sealed class DummyParameterItem
    {
        public double Y { get; set; }
        public double Zoom { get; set; }
        public double Opacity { get; set; }
        public double Rotation { get; set; }
        public double PlaybackRate { get; set; }
        public int Frame { get; set; }
        public int Length { get; set; }
    }

    private sealed class DummyAnimationItem
    {
        public Animation? Y { get; set; }
        public Animation? Zoom { get; set; }
        public Animation? Opacity { get; set; }
        public Animation? Rotation { get; set; }
    }

    private sealed class Animation
    {
        public double Value { get; set; }

        public void AddToEachValues(double delta)
        {
            Value += delta;
        }
    }

    private sealed class DummyLengthItem
    {
        public int Frame { get; set; }
        public int Length { get; set; }
    }

    private sealed class FakeShortcutSender : IShortcutSender
    {
        public string? LastFailureDetail => null;
        public List<ShortcutKeyStroke> Shortcuts { get; } = new();
        public List<ushort> KeyTaps { get; } = new();
        public List<ushort> KeyDowns { get; } = new();
        public List<ushort> KeyUps { get; } = new();
        public int SequenceCount { get; private set; }

        public bool SendKeyTap(ushort virtualKey)
        {
            KeyTaps.Add(virtualKey);
            return true;
        }

        public bool SendKeyDown(ushort virtualKey)
        {
            KeyDowns.Add(virtualKey);
            return true;
        }

        public bool SendKeyUp(ushort virtualKey)
        {
            KeyUps.Add(virtualKey);
            return true;
        }

        public bool SendShortcutTap(ShortcutKeyStroke gesture)
        {
            Shortcuts.Add(gesture);
            return true;
        }

        public bool SendShortcutSequence(IEnumerable<ShortcutKeyStroke> gestures)
        {
            SequenceCount++;
            Shortcuts.AddRange(gestures);
            return true;
        }
    }

    private sealed class FakeShortcutCommandExecutor : IShortcutCommandExecutor
    {
        public Func<ShortcutKeyStroke, (bool Success, string Message, string ResolvedCommandName)> TapHandler { get; set; } =
            _ => (false, string.Empty, string.Empty);

        public bool TryExecuteShortcutTap(ShortcutKeyStroke gesture, out string message, out string resolvedCommandName)
        {
            var result = TapHandler(gesture);
            message = result.Message;
            resolvedCommandName = result.ResolvedCommandName;
            return result.Success;
        }

        public bool TryExecuteShortcutSequence(IEnumerable<ShortcutKeyStroke> gestures, out string message, out string resolvedCommandName)
        {
            message = string.Empty;
            resolvedCommandName = string.Empty;
            return false;
        }
    }
}
