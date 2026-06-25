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
    [InlineData(ModifierKeys.Control, 0x53, new[] { ShortcutInputStepType.KeyDown, ShortcutInputStepType.KeyDown, ShortcutInputStepType.KeyUp, ShortcutInputStepType.KeyUp })]
    [InlineData(ModifierKeys.Shift, 0x53, new[] { ShortcutInputStepType.KeyDown, ShortcutInputStepType.KeyDown, ShortcutInputStepType.KeyUp, ShortcutInputStepType.KeyUp })]
    [InlineData(ModifierKeys.Alt, 0x53, new[] { ShortcutInputStepType.KeyDown, ShortcutInputStepType.KeyDown, ShortcutInputStepType.KeyUp, ShortcutInputStepType.KeyUp })]
    [InlineData(ModifierKeys.None, 0x41, new[] { ShortcutInputStepType.KeyDown, ShortcutInputStepType.KeyUp })]
    [InlineData(ModifierKeys.None, 0x20, new[] { ShortcutInputStepType.KeyDown, ShortcutInputStepType.KeyUp })]
    public void Shortcut_execution_planner_builds_tap_order(ModifierKeys modifiers, ushort virtualKey, ShortcutInputStepType[] expectedTypes)
    {
        var plan = ShortcutExecutionPlanner.BuildTapPlan(new ShortcutKeyStroke(virtualKey, modifiers));

        Assert.Equal(expectedTypes.Length, plan.Count);
        for (var index = 0; index < expectedTypes.Length; index++)
            Assert.Equal(expectedTypes[index], plan[index].StepType);
    }

    [Fact]
    public void Shortcut_execution_planner_builds_sequence_with_delay()
    {
        var plan = ShortcutExecutionPlanner.BuildSequencePlan(new[]
        {
            new ShortcutKeyStroke(0x41, ModifierKeys.None),
            new ShortcutKeyStroke(0x20, ModifierKeys.None),
        });

        Assert.Equal(5, plan.Count);
        Assert.Equal(ShortcutInputStepType.KeyDown, plan[0].StepType);
        Assert.Equal(ShortcutInputStepType.KeyUp, plan[1].StepType);
        Assert.Equal(ShortcutInputStepType.Delay, plan[2].StepType);
        Assert.Equal(ShortcutExecutionPlanner.SequenceDelayMilliseconds, plan[2].DelayMilliseconds);
        Assert.Equal(ShortcutInputStepType.KeyDown, plan[3].StepType);
        Assert.Equal(ShortcutInputStepType.KeyUp, plan[4].StepType);
    }

    [Theory]
    [InlineData("Gesture=Ctrl+S;Mode=Tap", ShortcutExecutionMode.Tap, 1, 0x53, ModifierKeys.Control)]
    [InlineData("Gesture=A,Space;Mode=Sequence", ShortcutExecutionMode.Sequence, 2, 0x41, ModifierKeys.None)]
    [InlineData("Gesture=A;Mode=Down", ShortcutExecutionMode.KeyDown, 1, 0x41, ModifierKeys.None)]
    [InlineData("Gesture=A;Mode=Up", ShortcutExecutionMode.KeyUp, 1, 0x41, ModifierKeys.None)]
    public void Shortcut_action_executor_forwards_requests(string parameter, ShortcutExecutionMode expectedMode, int expectedGestureCount, ushort expectedVirtualKey, ModifierKeys expectedModifiers)
    {
        var previous = ShortcutActionExecutor.ShortcutExecutor;
        var fake = new RecordingShortcutExecutor();
        try
        {
            ShortcutActionExecutor.ShortcutExecutor = fake;

            var result = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.Shortcut.ToString(),
                ActionId = "shortcut.send",
                Parameter = parameter,
            }, "SW01", "UI");

            Assert.Equal(ActionExecutionStatus.Succeeded, result.Status);
            Assert.NotNull(fake.LastRequest);
            Assert.Equal(expectedMode, fake.LastRequest!.Mode);
            Assert.Equal(expectedGestureCount, fake.LastRequest.Gestures.Count);
            Assert.Equal(expectedVirtualKey, fake.LastRequest.Gestures[0].VirtualKey);
            Assert.Equal(expectedModifiers, fake.LastRequest.Gestures[0].Modifiers);
        }
        finally
        {
            ShortcutActionExecutor.ShortcutExecutor = previous;
        }
    }

    [Fact]
    public void Other_key_actions_use_common_shortcut_path()
    {
        var previous = ShortcutActionExecutor.ShortcutExecutor;
        var fake = new RecordingShortcutExecutor();
        try
        {
            ShortcutActionExecutor.ShortcutExecutor = fake;

            var aResult = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.Other.ToString(),
                ActionId = "other.key-a",
                ActionName = "A",
            }, "SW01", "UI");

            var spaceResult = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.Other.ToString(),
                ActionId = "other.space",
                ActionName = "Space",
            }, "SW01", "UI");

            Assert.Equal(ActionExecutionStatus.Succeeded, aResult.Status);
            Assert.Equal(ActionExecutionStatus.Succeeded, spaceResult.Status);
            Assert.Equal(2, fake.Taps.Count);
            Assert.Equal("shortcut.send", fake.Taps[0].ActionId);
            Assert.Equal("shortcut.send", fake.Taps[1].ActionId);
            Assert.Equal(0x41, fake.Taps[0].Gestures[0].VirtualKey);
            Assert.Equal(0x20, fake.Taps[1].Gestures[0].VirtualKey);
        }
        finally
        {
            ShortcutActionExecutor.ShortcutExecutor = previous;
        }
    }

    [Fact]
    public void Shortcut_command_action_uses_command_execution_path()
    {
        var previous = ShortcutActionExecutor.ShortcutExecutor;
        var fake = new RecordingShortcutExecutor();
        try
        {
            ShortcutActionExecutor.ShortcutExecutor = fake;

            var result = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.Shortcut.ToString(),
                ActionId = "shortcut.command",
                Parameter = "CommandName=再生/一時停止;RequireForeground=true",
            }, "SW01", "UI");

            Assert.Equal(ActionExecutionStatus.Succeeded, result.Status);
            Assert.Single(fake.Commands);
            Assert.Equal(ShortcutExecutionMode.Command, fake.Commands[0].Mode);
            Assert.Equal("再生/一時停止", fake.Commands[0].RequestedCommandName);
            Assert.Empty(fake.Taps);
        }
        finally
        {
            ShortcutActionExecutor.ShortcutExecutor = previous;
        }
    }

    [Fact]
    public void Shortcut_command_action_defaults_to_command_mode_without_gesture_validation()
    {
        var previous = ShortcutActionExecutor.ShortcutExecutor;
        var fake = new RecordingShortcutExecutor();
        try
        {
            ShortcutActionExecutor.ShortcutExecutor = fake;

            var result = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.Shortcut.ToString(),
                ActionId = "shortcut.command",
                Parameter = "CommandName=コピー;RequireForeground=true",
            }, "SW01", "UI");

            Assert.Equal(ActionExecutionStatus.Succeeded, result.Status);
            Assert.Single(fake.Commands);
            Assert.Equal(ShortcutExecutionMode.Command, fake.Commands[0].Mode);
            Assert.Equal("コピー", fake.Commands[0].RequestedCommandName);
            Assert.Empty(fake.Taps);
        }
        finally
        {
            ShortcutActionExecutor.ShortcutExecutor = previous;
        }
    }

    [Fact]
    public void Shortcut_command_action_reports_missing_command_name_without_touching_gesture_validation()
    {
        var previous = ShortcutActionExecutor.ShortcutExecutor;
        var fake = new RecordingShortcutExecutor();
        try
        {
            ShortcutActionExecutor.ShortcutExecutor = fake;

            var result = ActionExecutorRegistry.Execute(new ButtonConfig
            {
                ActionCategory = ActionCategory.Shortcut.ToString(),
                ActionId = "shortcut.command",
                Parameter = "RequireForeground=true",
            }, "SW01", "UI");

            Assert.Equal(ActionExecutionStatus.Failed, result.Status);
            Assert.Empty(fake.Commands);
            Assert.Empty(fake.Taps);
            Assert.Contains("CommandName is empty", result.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            ShortcutActionExecutor.ShortcutExecutor = previous;
        }
    }

    [Fact]
    public void Shortcut_executor_skips_when_foreground_required_and_activation_fails()
    {
        var executor = new YmmShortcutExecutor(
            new FakeWindowActivator(false, "YMM4 not foreground"),
            new FakeShortcutSender(),
            new FakeShortcutCommandExecutor());

        var result = executor.ExecuteTap(new ShortcutExecutionRequest(
            "scenario-1",
            "shortcut.send",
            ShortcutExecutionMode.Tap,
            new[] { new ShortcutKeyStroke(0x41, ModifierKeys.None) },
            RequireForeground: true,
            RequestedCommandName: string.Empty,
            RawGestureText: "A"));

        Assert.Equal(ActionExecutionStatus.Skipped, result.ToActionExecutionResult().Status);
        Assert.Contains("YMM4 not foreground", result.ExecutionMessage);
    }

    [Fact]
    public void Shortcut_executor_reports_send_failure()
    {
        var executor = new YmmShortcutExecutor(
            new FakeWindowActivator(true, "YMM4 activated"),
            new FakeShortcutSender { SendTapResult = false, LastFailureDetailValue = "SendInput failed" },
            new FakeShortcutCommandExecutor());

        var result = executor.ExecuteTap(new ShortcutExecutionRequest(
            "scenario-2",
            "shortcut.send",
            ShortcutExecutionMode.Tap,
            new[] { new ShortcutKeyStroke(0x41, ModifierKeys.None) },
            RequireForeground: false,
            RequestedCommandName: string.Empty,
            RawGestureText: "A"));

        Assert.Equal(ActionExecutionStatus.Failed, result.ToActionExecutionResult().Status);
        Assert.Contains("SendInput failed", result.ExecutionMessage);
    }

    [Fact]
    public void Shortcut_command_executor_executes_named_command()
    {
        var executor = new YmmShortcutExecutor(
            new FakeWindowActivator(true, "YMM4 activated"),
            new FakeShortcutSender(),
            new FakeShortcutCommandExecutor
            {
                CommandHandler = request => new ShortcutExecutionResult
                {
                    ScenarioId = request.ScenarioId,
                    ActionId = request.ActionId,
                    ShortcutMode = request.Mode,
                    RequestedCommandName = request.RequestedCommandName,
                    ResolvedCommandName = "PlayProject",
                    CommandCandidates = "蜀咲函/荳譎ょ●豁｢ (PlayProject)",
                    CanExecute = true,
                    ExecuteResult = "Executed",
                    TargetWindowTitle = "YMM4",
                    ExecutionResult = ActionExecutionStatus.Succeeded.ToString(),
                    ExecutionMessage = "Shortcut command executed: 蜀咲函/荳譎ょ●豁｢",
                    Route = "Command",
                }
            });

        var result = executor.ExecuteCommand(new ShortcutExecutionRequest(
            "scenario-3",
            "shortcut.command",
            ShortcutExecutionMode.Command,
            Array.Empty<ShortcutKeyStroke>(),
            RequireForeground: true,
            RequestedCommandName: "蜀咲函/荳譎ょ●豁｢",
            RawGestureText: string.Empty));

        var actionResult = result.ToActionExecutionResult();
        Assert.Equal(ActionExecutionStatus.Succeeded, actionResult.Status);
        Assert.Equal("蜀咲函/荳譎ょ●豁｢", result.RequestedCommandName);
        Assert.Equal("PlayProject", result.ResolvedCommandName);
        Assert.Equal("蜀咲函/荳譎ょ●豁｢ (PlayProject)", result.CommandCandidates);
        Assert.True(result.CanExecute);
        Assert.Equal("Executed", result.ExecuteResult);
    }

    [Fact]
    public void Shortcut_command_executor_reports_missing_command_name()
    {
        var executor = new YmmShortcutExecutor(
            new FakeWindowActivator(true, "YMM4 activated"),
            new FakeShortcutSender(),
            new FakeShortcutCommandExecutor());

        var result = executor.ExecuteCommand(new ShortcutExecutionRequest(
            "scenario-4",
            "shortcut.command",
            ShortcutExecutionMode.Command,
            Array.Empty<ShortcutKeyStroke>(),
            RequireForeground: false,
            RequestedCommandName: string.Empty,
            RawGestureText: string.Empty));

        Assert.Equal(ActionExecutionStatus.Failed, result.ToActionExecutionResult().Status);
        Assert.Contains("shortcut.command CommandName is empty.", result.ExecutionMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Shortcut_command_executor_uses_copy_aliases_for_main_window_fallback()
    {
        var previousProvider = YmmShortcutCommandExecutor.AvailableCommandsProvider;
        var previousNamesProvider = YmmShortcutCommandExecutor.MainWindowCommandNamesProvider;
        var previousInvoker = YmmShortcutCommandExecutor.MainWindowCommandInvoker;
        IReadOnlyList<string>? capturedCandidates = null;

        try
        {
            YmmShortcutCommandExecutor.AvailableCommandsProvider = () => Array.Empty<ShortcutCommandInfo>();
            YmmShortcutCommandExecutor.MainWindowCommandNamesProvider = () => new[] { "TimelineCopy", "TimelinePaste" };
            YmmShortcutCommandExecutor.MainWindowCommandInvoker = (IReadOnlyList<string> commandNames, out string resolvedCommandName) =>
            {
                capturedCandidates = commandNames.ToArray();
                resolvedCommandName = "TimelineCopy";
                return true;
            };

            var executor = new YmmShortcutCommandExecutor();
            var result = executor.ExecuteCommand(new ShortcutExecutionRequest(
                "scenario-copy",
                "shortcut.command",
                ShortcutExecutionMode.Command,
                Array.Empty<ShortcutKeyStroke>(),
                RequireForeground: false,
                RequestedCommandName: "コピー",
                RawGestureText: string.Empty));

            Assert.Equal(ActionExecutionStatus.Succeeded, result.ToActionExecutionResult().Status);
            Assert.Equal("TimelineCopy", result.ResolvedCommandName);
            Assert.NotNull(capturedCandidates);
            Assert.Contains("コピー", capturedCandidates!);
            Assert.Contains("Copy", capturedCandidates!);
            Assert.Contains("CopyItem", capturedCandidates!);
            Assert.Contains("TimelineCopy", capturedCandidates!);
            Assert.Contains("EditorCopy", capturedCandidates!);
        }
        finally
        {
            YmmShortcutCommandExecutor.AvailableCommandsProvider = previousProvider;
            YmmShortcutCommandExecutor.MainWindowCommandNamesProvider = previousNamesProvider;
            YmmShortcutCommandExecutor.MainWindowCommandInvoker = previousInvoker;
        }
    }

    [Fact]
    public void Shortcut_command_executor_uses_paste_aliases_for_main_window_fallback()
    {
        var previousProvider = YmmShortcutCommandExecutor.AvailableCommandsProvider;
        var previousNamesProvider = YmmShortcutCommandExecutor.MainWindowCommandNamesProvider;
        var previousInvoker = YmmShortcutCommandExecutor.MainWindowCommandInvoker;
        IReadOnlyList<string>? capturedCandidates = null;

        try
        {
            YmmShortcutCommandExecutor.AvailableCommandsProvider = () => Array.Empty<ShortcutCommandInfo>();
            YmmShortcutCommandExecutor.MainWindowCommandNamesProvider = () => new[] { "EditorPaste", "TimelinePaste" };
            YmmShortcutCommandExecutor.MainWindowCommandInvoker = (IReadOnlyList<string> commandNames, out string resolvedCommandName) =>
            {
                capturedCandidates = commandNames.ToArray();
                resolvedCommandName = "EditorPaste";
                return true;
            };

            var executor = new YmmShortcutCommandExecutor();
            var result = executor.ExecuteCommand(new ShortcutExecutionRequest(
                "scenario-paste",
                "shortcut.command",
                ShortcutExecutionMode.Command,
                Array.Empty<ShortcutKeyStroke>(),
                RequireForeground: false,
                RequestedCommandName: "貼り付け",
                RawGestureText: string.Empty));

            Assert.Equal(ActionExecutionStatus.Succeeded, result.ToActionExecutionResult().Status);
            Assert.Equal("EditorPaste", result.ResolvedCommandName);
            Assert.NotNull(capturedCandidates);
            Assert.Contains("貼り付け", capturedCandidates!);
            Assert.Contains("Paste", capturedCandidates!);
            Assert.Contains("PasteItem", capturedCandidates!);
            Assert.Contains("TimelinePaste", capturedCandidates!);
            Assert.Contains("EditorPaste", capturedCandidates!);
        }
        finally
        {
            YmmShortcutCommandExecutor.AvailableCommandsProvider = previousProvider;
            YmmShortcutCommandExecutor.MainWindowCommandNamesProvider = previousNamesProvider;
            YmmShortcutCommandExecutor.MainWindowCommandInvoker = previousInvoker;
        }
    }

    [Fact]
    public void Shortcut_command_executor_reports_near_candidates_on_no_match()
    {
        var previousProvider = YmmShortcutCommandExecutor.AvailableCommandsProvider;
        var previousNamesProvider = YmmShortcutCommandExecutor.MainWindowCommandNamesProvider;
        var previousInvoker = YmmShortcutCommandExecutor.MainWindowCommandInvoker;

        try
        {
            YmmShortcutCommandExecutor.AvailableCommandsProvider = () => new[]
            {
                new ShortcutCommandInfo("ClipboardCopyCommand", "Clipboard copy command", "Clipboard copy command"),
                new ShortcutCommandInfo("EditorPasteCommand", "Editor paste command", "Editor paste command"),
            };
            YmmShortcutCommandExecutor.MainWindowCommandNamesProvider = () => new[] { "TimelineCopy", "ClipboardPaste" };
            YmmShortcutCommandExecutor.MainWindowCommandInvoker = (IReadOnlyList<string> _, out string resolvedCommandName) =>
            {
                resolvedCommandName = string.Empty;
                return false;
            };

            var executor = new YmmShortcutCommandExecutor();
            var result = executor.ExecuteCommand(new ShortcutExecutionRequest(
                "scenario-copy-fail",
                "shortcut.command",
                ShortcutExecutionMode.Command,
                Array.Empty<ShortcutKeyStroke>(),
                RequireForeground: false,
                RequestedCommandName: "コピー",
                RawGestureText: string.Empty));

            Assert.Equal(ActionExecutionStatus.Failed, result.ToActionExecutionResult().Status);
            Assert.Contains("No YMM command matched: コピー", result.ExecutionMessage);
            Assert.Contains("Near candidates:", result.ExecutionMessage);
            Assert.Contains("ClipboardCopyCommand", result.ExecutionMessage);
            Assert.Contains("TimelineCopy", result.ExecutionMessage);
        }
        finally
        {
            YmmShortcutCommandExecutor.AvailableCommandsProvider = previousProvider;
            YmmShortcutCommandExecutor.MainWindowCommandNamesProvider = previousNamesProvider;
            YmmShortcutCommandExecutor.MainWindowCommandInvoker = previousInvoker;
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

    private sealed class RecordingShortcutExecutor : IShortcutExecutor
    {
        public List<ShortcutExecutionRequest> Commands { get; } = new();
        public List<ShortcutExecutionRequest> Taps { get; } = new();
        public List<ShortcutExecutionRequest> Sequences { get; } = new();
        public List<ShortcutExecutionRequest> KeyDowns { get; } = new();
        public List<ShortcutExecutionRequest> KeyUps { get; } = new();
        public ShortcutExecutionRequest? LastRequest { get; private set; }

        public ShortcutExecutionResult ExecuteCommand(ShortcutExecutionRequest request)
        {
            LastRequest = request;
            Commands.Add(request);
            return Success(request, "command");
        }

        public ShortcutExecutionResult ExecuteTap(ShortcutExecutionRequest request)
        {
            LastRequest = request;
            Taps.Add(request);
            return Success(request, "tap");
        }

        public ShortcutExecutionResult ExecuteSequence(ShortcutExecutionRequest request)
        {
            LastRequest = request;
            Sequences.Add(request);
            return Success(request, "sequence");
        }

        public ShortcutExecutionResult ExecuteKeyDown(ShortcutExecutionRequest request)
        {
            LastRequest = request;
            KeyDowns.Add(request);
            return Success(request, "keydown");
        }

        public ShortcutExecutionResult ExecuteKeyUp(ShortcutExecutionRequest request)
        {
            LastRequest = request;
            KeyUps.Add(request);
            return Success(request, "keyup");
        }

        private static ShortcutExecutionResult Success(ShortcutExecutionRequest request, string mode)
            => new()
            {
                ScenarioId = request.ScenarioId,
                ActionId = request.ActionId,
                ShortcutMode = request.Mode,
                RequestedCommandName = request.RequestedCommandName,
                ExecutionResult = ActionExecutionStatus.Succeeded.ToString(),
                ExecutionMessage = mode,
                Route = "fake",
            };
    }

    private sealed class FakeWindowActivator : IYmmWindowActivator
    {
        private readonly bool result;
        private readonly string message;

        public FakeWindowActivator(bool result, string message)
        {
            this.result = result;
            this.message = message;
        }

        public bool TryEnsureForeground(out ShortcutWindowActivationResult result)
        {
            result = new ShortcutWindowActivationResult
            {
                Succeeded = this.result,
                TargetWindowTitle = "YMM4",
                TargetProcessName = "YMMKeyboard",
                BeforeForegroundWindowTitle = "before",
                AfterForegroundWindowTitle = this.result ? "after" : "before",
                Message = message,
            };
            return this.result;
        }
    }

    private sealed class FakeShortcutSender : IShortcutSender
    {
        public string? LastFailureDetail => LastFailureDetailValue;
        public bool SendTapResult { get; set; } = true;
        public string? LastFailureDetailValue { get; set; }

        public bool SendKeyTap(ushort virtualKey) => SendTapResult;
        public bool SendKeyDown(ushort virtualKey) => SendTapResult;
        public bool SendKeyUp(ushort virtualKey) => SendTapResult;
        public bool SendShortcutTap(ShortcutKeyStroke gesture) => SendTapResult;
        public bool SendShortcutSequence(IEnumerable<ShortcutKeyStroke> gestures) => SendTapResult;
    }

    private sealed class FakeShortcutCommandExecutor : IShortcutCommandExecutor
    {
        public Func<ShortcutExecutionRequest, ShortcutExecutionResult> CommandHandler { get; set; } =
            request => new ShortcutExecutionResult
            {
                ScenarioId = request.ScenarioId,
                ActionId = request.ActionId,
                ShortcutMode = request.Mode,
                RequestedCommandName = request.RequestedCommandName,
                ExecutionResult = ActionExecutionStatus.Failed.ToString(),
                ExecutionMessage = "command not found",
                Route = "fake",
            };

        public ShortcutExecutionResult ExecuteCommand(ShortcutExecutionRequest request)
            => CommandHandler(request);

        public bool TryExecuteShortcutTap(ShortcutKeyStroke gesture, out string message, out string resolvedCommandName)
        {
            message = string.Empty;
            resolvedCommandName = string.Empty;
            return false;
        }

        public bool TryExecuteShortcutSequence(IEnumerable<ShortcutKeyStroke> gestures, out string message, out string resolvedCommandName)
        {
            message = string.Empty;
            resolvedCommandName = string.Empty;
            return false;
        }
    }
}

