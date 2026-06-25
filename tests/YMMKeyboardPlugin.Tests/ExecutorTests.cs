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
            new FakeShortcutCommandExecutor());

        var result = executor.ExecuteCommand(new ShortcutExecutionRequest(
            "scenario-1",
            "shortcut.command",
            ShortcutExecutionMode.Command,
            RequireForeground: true,
            RequestedCommandName: "再生/一時停止"));

        Assert.Equal(ActionExecutionStatus.Skipped, result.ToActionExecutionResult().Status);
        Assert.Contains("YMM4 not foreground", result.ExecutionMessage);
    }

    [Fact]
    public void Removed_shortcut_send_returns_unsupported_message()
    {
        var result = ActionExecutorRegistry.Execute(new ButtonConfig
        {
            ActionCategory = ActionCategory.Shortcut.ToString(),
            ActionId = "shortcut.send",
            ActionName = "ショートカットキーを送信",
            Parameter = "Gesture=Ctrl+S;Mode=Tap",
        }, "SW01", "UI");

        Assert.Equal(ActionExecutionStatus.Unsupported, result.Status);
        Assert.Contains("shortcut.send was removed", result.Message);
    }

    [Fact]
    public void Shortcut_command_executor_executes_named_command()
    {
        var executor = new YmmShortcutExecutor(
            new FakeWindowActivator(true, "YMM4 activated"),
            new FakeShortcutCommandExecutor
            {
                CommandHandler = request => new ShortcutExecutionResult
                {
                    ScenarioId = request.ScenarioId,
                    ActionId = request.ActionId,
                    ShortcutMode = request.Mode,
                    RequestedCommandName = request.RequestedCommandName,
                    ResolvedCommandName = "PlayProject",
                    CommandCandidates = "再生/一時停止 (PlayProject)",
                    CanExecute = true,
                    ExecuteResult = "Executed",
                    TargetWindowTitle = "YMM4",
                    ExecutionResult = ActionExecutionStatus.Succeeded.ToString(),
                    ExecutionMessage = "Shortcut command executed: 再生/一時停止",
                    Route = "Command",
                }
            });

        var result = executor.ExecuteCommand(new ShortcutExecutionRequest(
            "scenario-3",
            "shortcut.command",
            ShortcutExecutionMode.Command,
            RequireForeground: true,
            RequestedCommandName: "再生/一時停止"));

        var actionResult = result.ToActionExecutionResult();
        Assert.Equal(ActionExecutionStatus.Succeeded, actionResult.Status);
        Assert.Equal("再生/一時停止", result.RequestedCommandName);
        Assert.Equal("PlayProject", result.ResolvedCommandName);
        Assert.Equal("再生/一時停止 (PlayProject)", result.CommandCandidates);
        Assert.True(result.CanExecute);
        Assert.Equal("Executed", result.ExecuteResult);
    }

    [Fact]
    public void Shortcut_command_executor_reports_missing_command_name()
    {
        var executor = new YmmShortcutExecutor(
            new FakeWindowActivator(true, "YMM4 activated"),
            new FakeShortcutCommandExecutor());

        var result = executor.ExecuteCommand(new ShortcutExecutionRequest(
            "scenario-4",
            "shortcut.command",
            ShortcutExecutionMode.Command,
            RequireForeground: false,
            RequestedCommandName: string.Empty));

        Assert.Equal(ActionExecutionStatus.Failed, result.ToActionExecutionResult().Status);
        Assert.Contains("shortcut.command CommandName is empty.", result.ExecutionMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Shortcut_command_catalog_resolves_copy_aliases()
    {
        var previousProvider = YmmCommandCatalog.AvailableCommandsProvider;

        try
        {
            YmmCommandCatalog.AvailableCommandsProvider = () => new[]
            {
                new YmmCommandInfo
                {
                    CommandTypeName = "Copy",
                    DisplayName = "コピー(_C)",
                    TextWithShortcut = "コピー(_C)",
                    RoutedCommandName = "Copy",
                    RoutedCommandText = "コピー",
                },
            };

            var catalog = new YmmCommandCatalog();
            var command = catalog.ResolveByRequestedName("コピー");

            Assert.NotNull(command);
            Assert.Equal("Copy", command!.CommandTypeName);
        }
        finally
        {
            YmmCommandCatalog.AvailableCommandsProvider = previousProvider;
        }
    }

    [Fact]
    public void Shortcut_command_catalog_resolves_paste_aliases()
    {
        var previousProvider = YmmCommandCatalog.AvailableCommandsProvider;

        try
        {
            YmmCommandCatalog.AvailableCommandsProvider = () => new[]
            {
                new YmmCommandInfo
                {
                    CommandTypeName = "Paste",
                    DisplayName = "貼り付け(_P)",
                    TextWithShortcut = "貼り付け(_P)",
                    RoutedCommandName = "Paste",
                    RoutedCommandText = "貼り付け",
                },
            };

            var catalog = new YmmCommandCatalog();
            var command = catalog.ResolveByRequestedName("貼り付け");

            Assert.NotNull(command);
            Assert.Equal("Paste", command!.CommandTypeName);
        }
        finally
        {
            YmmCommandCatalog.AvailableCommandsProvider = previousProvider;
        }
    }

    [Fact]
    public void Shortcut_command_executor_reports_near_candidates_on_no_match()
    {
        var previousProvider = YmmCommandCatalog.AvailableCommandsProvider;

        try
        {
            YmmCommandCatalog.AvailableCommandsProvider = () => new[]
            {
                new YmmCommandInfo
                {
                    CommandTypeName = "ClipboardCopyCommand",
                    DisplayName = "Clipboard copy command",
                    TextWithShortcut = "Clipboard copy command",
                    RoutedCommandName = "ClipboardCopyCommand",
                    RoutedCommandText = "Clipboard copy command",
                },
                new YmmCommandInfo
                {
                    CommandTypeName = "EditorPasteCommand",
                    DisplayName = "Editor paste command",
                    TextWithShortcut = "Editor paste command",
                    RoutedCommandName = "EditorPasteCommand",
                    RoutedCommandText = "Editor paste command",
                },
            };

            var executor = new YmmCommandExecutor(new YmmCommandCatalog());
            var result = executor.Execute("コピー");

            Assert.Equal(ActionExecutionStatus.Failed, result.Status);
            Assert.Contains("No YMM command matched: コピー", result.ExecutionMessage);
            Assert.Contains("Near candidates:", result.ExecutionMessage);
            Assert.Contains("ClipboardCopyCommand", result.ExecutionMessage);
        }
        finally
        {
            YmmCommandCatalog.AvailableCommandsProvider = previousProvider;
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
        public ShortcutExecutionRequest? LastRequest { get; private set; }

        public ShortcutExecutionResult ExecuteCommand(ShortcutExecutionRequest request)
        {
            LastRequest = request;
            Commands.Add(request);
            return Success(request, "command");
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
    }
}
