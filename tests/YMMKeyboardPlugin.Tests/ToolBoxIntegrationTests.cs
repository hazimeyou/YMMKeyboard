using YMMKeyboardPlugin.Actions;
using YMMKeyboardPlugin.Integration.ToolBox;
using YMMKeyboardPlugin.Key;
using YMMKeyboardPlugin.Mapping;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Settings;
using Xunit;

namespace YMMKeyboardPlugin.Tests;

public sealed class ToolBoxIntegrationTests
{
    [Fact]
    public void Missing_plugin_returns_empty_ui_catalog()
    {
        var catalog = new ToolBoxCommandCatalog(() => null);

        var commands = catalog.GetCommands();

        Assert.Empty(commands);
    }

    [Fact]
    public void Ui_catalog_keeps_command_name_and_builds_grouped_display_name()
    {
        ToolBox.Commons.ToolBoxCommandService.Default.Commands =
        [
            new("SortAscendingItemCommand", "昇順に整列", "タイムライン"),
        ];
        try
        {
            var catalog = new ToolBoxCommandCatalog(() => typeof(ToolBox.Commons.ToolBoxCommandService).Assembly);
            var command = Assert.Single(catalog.GetCommands());

            Assert.Equal("SortAscendingItemCommand", command.CommandName);
            Assert.Equal("昇順に整列", command.DisplayName);
            Assert.Equal("タイムライン", command.GroupName);
            Assert.Equal("タイムライン / 昇順に整列", command.FullDisplayName);
            Assert.True(command.IsAvailable);
        }
        finally
        {
            ToolBox.Commons.ToolBoxCommandService.Default.Reset();
        }
    }

    [Fact]
    public void Missing_plugin_is_reported_without_throwing()
    {
        var executor = new ToolBoxCommandExecutor(() => null);

        var result = executor.Execute("SortAscendingItemCommand");

        Assert.Equal(ToolBoxCommandExecutionStatus.PluginUnavailable, result.Status);
    }

    [Fact]
    public void Public_command_service_is_invoked()
    {
        var executed = false;
        ToolBox.Commons.ToolBoxCommandService.Default.Execute = commandName =>
        {
            executed = commandName == "SampleCommand";
            return new(ToolBox.Commons.ToolBoxCommandStatus.Success, "executed");
        };
        try
        {
            var result = CreateExecutor().Execute("SampleCommand");

            Assert.Equal(ToolBoxCommandExecutionStatus.Succeeded, result.Status);
            Assert.True(executed);
        }
        finally
        {
            ToolBox.Commons.ToolBoxCommandService.Default.Reset();
        }
    }

    [Fact]
    public void Unknown_command_is_distinct_from_missing_plugin()
    {
        ToolBox.Commons.ToolBoxCommandService.Default.Reset();
        var executor = CreateExecutor();

        var result = executor.Execute("MissingCommand");

        Assert.Equal(ToolBoxCommandExecutionStatus.CommandNotFound, result.Status);
    }

    [Theory]
    [InlineData(ToolBox.Commons.ToolBoxCommandStatus.CannotExecute, ToolBoxCommandExecutionStatus.CannotExecute)]
    [InlineData(ToolBox.Commons.ToolBoxCommandStatus.ContextUnavailable, ToolBoxCommandExecutionStatus.ContextUnavailable)]
    [InlineData(ToolBox.Commons.ToolBoxCommandStatus.Failed, ToolBoxCommandExecutionStatus.Failed)]
    public void Public_service_status_is_preserved(
        ToolBox.Commons.ToolBoxCommandStatus serviceStatus,
        ToolBoxCommandExecutionStatus expectedStatus)
    {
        ToolBox.Commons.ToolBoxCommandService.Default.Execute = _ => new(serviceStatus, serviceStatus.ToString());

        try
        {
            var result = CreateExecutor().Execute("SampleCommand");

            Assert.Equal(expectedStatus, result.Status);
        }
        finally
        {
            ToolBox.Commons.ToolBoxCommandService.Default.Reset();
        }
    }

    [Fact]
    public void Synthetic_pressed_key_event_reaches_toolbox_command_action()
    {
        var executed = false;
        ToolBox.Commons.ToolBoxCommandService.Default.Execute = _ =>
        {
            executed = true;
            return new(ToolBox.Commons.ToolBoxCommandStatus.Success, "executed");
        };

        try
        {
            var input = new KeyEvent
            {
                Uid = "test01",
                SwitchId = 1,
                InputId = "test01:P:SW_01",
                IsPressed = true,
            };

            var result = ExecuteProbe(new ButtonConfig
            {
                ActionCategory = ActionCategory.ToolBox.ToString(),
                ActionId = "toolbox.command",
                ActionName = "ToolBox command を実行",
                Parameter = "CommandName=SampleCommand",
            }, "SW01", input.Uid, input);

            Assert.Equal(ActionExecutionStatus.Succeeded, result.Status);
            Assert.Equal("SampleCommand", result.ResolvedCommandName);
            Assert.True(executed);
        }
        finally
        {
            ToolBox.Commons.ToolBoxCommandService.Default.Reset();
        }
    }

    [Fact]
    public void Keyboard_and_ui_test_configurations_use_the_same_toolbox_executor()
    {
        var executionCount = 0;
        ToolBox.Commons.ToolBoxCommandService.Default.Execute = _ =>
        {
            executionCount++;
            return new(ToolBox.Commons.ToolBoxCommandStatus.Success, "executed");
        };
        var config = new ButtonConfig
        {
            ActionCategory = ActionCategory.ToolBox.ToString(),
            ActionId = "SampleCommand",
            ActionName = "Sample / Command",
        };

        try
        {
            var keyboardResult = ExecuteProbe(config, "SW01", "test01", new KeyEvent { IsPressed = true });
            var uiResult = ExecuteProbe(config, "SW01", "UIキーボード");

            Assert.Equal(ActionExecutionStatus.Succeeded, keyboardResult.Status);
            Assert.Equal(ActionExecutionStatus.Succeeded, uiResult.Status);
            Assert.Equal(2, executionCount);
        }
        finally
        {
            ToolBox.Commons.ToolBoxCommandService.Default.Reset();
        }
    }

    [Theory]
    [InlineData("toolbox.command", "CommandName=SampleCommand")]
    [InlineData("SampleCommand", "")]
    public void Product_routes_preserve_R1_target_guard(string id, string parameter)
    {
        var config = new ButtonConfig
        {
            ActionCategory = "ToolBox",
            ActionName = "停止",
            ActionId = id,
            Parameter = parameter,
        };

        var input = new KeyEvent { IsPressed = true };
        var keyboard = ActionExecutorRegistry.Execute(config, "SW01", "test01", input);
        var ui = MappingConverter.ExecuteConfiguredAction(config, "SW01", "UIキーボード");
        Assert.Equal(ActionExecutionStatus.Unsupported, keyboard.Status);
        Assert.Equal(ActionExecutionStatus.Unsupported, ui.Status);
        Assert.Equal(id, config.ActionId);
        Assert.Equal(parameter, config.Parameter);
    }

    [Fact]
    public void Loaded_assembly_without_service_is_unavailable()
    {
        var assembly = typeof(ActionExecutorRegistry).Assembly;
        Assert.Empty(new ToolBoxCommandCatalog(() => assembly).GetCommands());
        var result = new ToolBoxCommandExecutor(() => assembly).Execute("SampleCommand");
        Assert.Equal(ToolBoxCommandExecutionStatus.PluginUnavailable, result.Status);
    }

    [Fact]
    public void Target_change_before_service_call_blocks_command()
    {
        var calls = 0;
        ToolBox.Commons.ToolBoxCommandService.Default.Execute = _ =>
        {
            calls++;
            return new(ToolBox.Commons.ToolBoxCommandStatus.Success);
        };
        try
        {
            var result = CreateExecutor().Execute("SampleCommand", () => false);
            Assert.Equal(ToolBoxCommandExecutionStatus.ContextUnavailable, result.Status);
            Assert.Equal(0, calls);
        }
        finally
        {
            ToolBox.Commons.ToolBoxCommandService.Default.Reset();
        }
    }

    // Explicit injection keeps the real registry unchanged even while other tests run.
    private static ActionExecutionResult ExecuteProbe(ButtonConfig config, string key, string source, KeyEvent? input = null)
    {
        var executors = new Dictionary<ActionCategory, IActionExecutor>
        {
            [ActionCategory.ToolBox] = new ToolBoxActionExecutor(CreateExecutor()),
        };
        return ActionExecutorRegistry.Execute(ActionRequest.FromConfig(config, key, source, input), executors);
    }

    private static ToolBoxCommandExecutor CreateExecutor() =>
        new(() => typeof(ToolBox.Commons.ToolBoxCommandService).Assembly);
}
