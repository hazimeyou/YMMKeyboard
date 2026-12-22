using System.Collections.Concurrent;
using YMMKeyboardPlugin.Actions;
using YMMKeyboardPlugin.Key;
using YMMKeyboardPlugin.Mapping;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Settings;
using Xunit;

namespace YMMKeyboardPlugin.Tests;

public sealed class KeyboardInputStateTests
{
    private const string Uid1 = "00112233";
    private const string Uid2 = "44556677";

    [Fact]
    public async Task Single_press_dispatches_once_after_combo_window()
    {
        var execution = CreateExecution(single: (_, _) => Config("single"));
        using var state = execution.CreateState();

        state.Handle(Input(Uid1, 1, pressed: true));

        Assert.Empty(execution.Requests);
        await WaitForCountAsync(execution.Requests, 1);
        Assert.Equal("single", Assert.Single(execution.Requests).ActionId);
    }

    [Fact]
    public async Task Two_pressed_keys_dispatch_combo_and_cancel_both_singles()
    {
        var execution = CreateExecution(
            single: (_, switchName) => Config($"single-{switchName}"),
            combo: (_, comboKey) => comboKey == "SW01+SW02" ? Config("combo") : null);
        using var state = execution.CreateState();

        state.Handle(Input(Uid1, 1, pressed: true));
        state.Handle(Input(Uid1, 2, pressed: true));
        await Task.Delay(KeyboardInputState.ComboDetectionWindowMilliseconds * 3);

        var request = Assert.Single(execution.Requests);
        Assert.Equal("combo", request.ActionId);
        Assert.Equal("SW01+SW02", request.SwitchName);
    }

    [Fact]
    public async Task Combo_key_is_order_independent()
    {
        var execution = CreateExecution(
            single: (_, _) => Config("single"),
            combo: (_, comboKey) => comboKey == "SW01+SW02" ? Config("combo") : null);
        using var state = execution.CreateState();

        state.Handle(Input(Uid1, 2, pressed: true));
        state.Handle(Input(Uid1, 1, pressed: true));
        await Task.Delay(KeyboardInputState.ComboDetectionWindowMilliseconds * 3);

        Assert.Equal("SW01+SW02", Assert.Single(execution.Requests).SwitchName);
    }

    [Fact]
    public async Task Unmapped_combo_keeps_first_single_and_does_not_schedule_second_single()
    {
        var execution = CreateExecution(single: (_, switchName) => Config($"single-{switchName}"));
        using var state = execution.CreateState();

        state.Handle(Input(Uid1, 1, pressed: true));
        state.Handle(Input(Uid1, 2, pressed: true));
        await WaitForCountAsync(execution.Requests, 1);
        await Task.Delay(KeyboardInputState.ComboDetectionWindowMilliseconds * 2);

        Assert.Equal("single-SW01", Assert.Single(execution.Requests).ActionId);
    }

    [Fact]
    public async Task Release_does_not_duplicate_or_cancel_pending_single()
    {
        var execution = CreateExecution(single: (_, _) => Config("single"));
        using var state = execution.CreateState();

        state.Handle(Input(Uid1, 1, pressed: true));
        state.Handle(Input(Uid1, 1, pressed: false));
        await WaitForCountAsync(execution.Requests, 1);

        Assert.Single(execution.Requests);
    }

    [Fact]
    public async Task Pressed_keys_are_isolated_by_uid()
    {
        var execution = CreateExecution(single: (uid, _) => Config($"single-{uid}"));
        using var state = execution.CreateState();

        state.Handle(Input(Uid1, 1, pressed: true));
        state.Handle(Input(Uid2, 2, pressed: true));
        await WaitForCountAsync(execution.Requests, 2);

        Assert.Contains(execution.Requests, request => request.ActionId == $"single-{Uid1}");
        Assert.Contains(execution.Requests, request => request.ActionId == $"single-{Uid2}");
    }

    [Fact]
    public async Task One_side_of_configured_combo_still_runs_its_single_action()
    {
        var execution = CreateExecution(
            single: (_, _) => Config("single"),
            combo: (_, _) => Config("combo"));
        using var state = execution.CreateState();

        state.Handle(Input(Uid1, 1, pressed: true));
        await WaitForCountAsync(execution.Requests, 1);

        Assert.Equal("single", Assert.Single(execution.Requests).ActionId);
    }

    [Fact]
    public async Task Repeated_press_restarts_window_and_dispatches_single_once()
    {
        var execution = CreateExecution(single: (_, _) => Config("single"));
        using var state = execution.CreateState();

        state.Handle(Input(Uid1, 1, pressed: true));
        await Task.Delay(10);
        state.Handle(Input(Uid1, 1, pressed: true));
        await WaitForCountAsync(execution.Requests, 1);
        await Task.Delay(KeyboardInputState.ComboDetectionWindowMilliseconds * 2);

        Assert.Single(execution.Requests);
    }

    [Fact]
    public async Task Dispose_cancels_pending_single_and_is_idempotent()
    {
        var execution = CreateExecution(single: (_, _) => Config("single"));
        var state = execution.CreateState();
        state.Handle(Input(Uid1, 1, pressed: true));

        state.Dispose();
        state.Dispose();
        await Task.Delay(KeyboardInputState.ComboDetectionWindowMilliseconds * 3);
        state.Handle(Input(Uid1, 1, pressed: true));

        Assert.Empty(execution.Requests);
    }

    [Fact]
    public void Rotary_dispatches_once_at_current_sensitivity_threshold()
    {
        var execution = CreateExecution(single: (_, _) => Config("rotary"), rotarySensitivity: 2);
        using var state = execution.CreateState();

        state.Handle(Input(Uid1, 37, pressed: true));
        state.Handle(Input(Uid1, 37, pressed: false));
        state.Handle(Input(Uid1, 37, pressed: true));
        state.Handle(Input(Uid1, 37, pressed: false));

        Assert.Equal("rotary", Assert.Single(execution.Requests).ActionId);
    }

    [Fact]
    public void ToolBox_combo_reaches_registry_with_command_name_intact()
    {
        var executor = new CapturingExecutor();
        var executorMap = new Dictionary<ActionCategory, IActionExecutor>
        {
            [ActionCategory.ToolBox] = executor,
        };
        var resolver = new MappingResolver(
            (_, _) => Config("single"),
            (_, _) => new ButtonConfig
            {
                ActionCategory = ActionCategory.ToolBox.ToString(),
                ActionId = "SampleCommand",
                ActionName = "Sample ToolBox command",
            });
        var pipeline = new InputActionPipeline(
            resolver,
            request => ActionExecutorRegistry.Execute(request, executorMap));
        using var state = new KeyboardInputState(resolver, pipeline, () => 2);

        state.Handle(Input(Uid1, 1, pressed: true));
        state.Handle(Input(Uid1, 2, pressed: true));

        Assert.NotNull(executor.Context);
        Assert.Equal("SampleCommand", executor.Context.Definition.Id);
        Assert.Equal("SampleCommand", executor.Context.Config.ActionId);
    }

    [Fact]
    public void Ui_combo_config_preserves_existing_identity_through_action_request()
    {
        var config = new ButtonConfig
        {
            ActionCategory = ActionCategory.ToolBox.ToString(),
            ActionId = "UiComboCommand",
            ActionName = "UI combo command",
            Parameter = "CommandName=UiComboCommand",
        };

        var request = ActionRequest.FromConfig(config, "SW01+SW02", "UIキーボード");

        Assert.Equal("ToolBox", request.Category);
        Assert.Equal("UiComboCommand", request.ActionId);
        Assert.Equal("CommandName=UiComboCommand", request.Parameter);
    }

    [Fact]
    public async Task Disconnect_cancels_pending_and_invalidates_old_requests_only_for_that_uid()
    {
        var harness = CreateExecution((_, key) => Config(key), rotarySensitivity: 1);
        using var state = harness.CreateState();
        var a = Input(Uid1, 1, true);
        var b = Input(Uid2, 2, true);
        state.Handle(a);
        state.Handle(b);
        state.ClearDevice(Uid1);
        Assert.True(a.Connection.IsCancellationRequested);
        Assert.False(b.Connection.IsCancellationRequested);
        state.Handle(Input(Uid1, 3, true));
        await WaitForCountAsync(harness.Requests, 2);
        Assert.DoesNotContain(harness.Requests, r => r.ActionId == "SW01");
        Assert.Contains(harness.Requests, r => r.ActionId == "SW03");
    }

    [Fact]
    public async Task Held_key_cannot_trigger_a_second_operation_after_single_or_combo()
    {
        var harness = CreateExecution((_, key) => Config(key), (_, combo) => Config(combo));
        using var state = harness.CreateState();
        state.Handle(Input(Uid1, 1, true));
        await WaitForCountAsync(harness.Requests, 1);
        state.Handle(Input(Uid1, 2, true));
        Assert.Single(harness.Requests);
        state.ClearDevice(Uid1);
        state.Handle(Input(Uid1, 1, true));
        state.Handle(Input(Uid1, 2, true));
        state.Handle(Input(Uid1, 3, true));
        Assert.Equal(new[] { "SW01", "SW01+SW02" }, harness.Requests.Select(request => request.ActionId));
    }

    [Fact]
    public async Task Two_quick_taps_are_distinct_and_not_duplicated_by_timer()
    {
        var harness = CreateExecution((_, key) => Config(key));
        using var state = harness.CreateState();
        foreach (bool pressed in new[] { true, false, true, false })
            state.Handle(Input(Uid1, 1, pressed));
        await Task.Delay(100);
        Assert.Equal(2, harness.Requests.Count);
    }

    private static ExecutionHarness CreateExecution(
        Func<string, string, ButtonConfig?> single,
        Func<string, string, ButtonConfig?>? combo = null,
        int rotarySensitivity = 2) =>
        new(single, combo ?? ((_, _) => null), rotarySensitivity);

    private static ButtonConfig Config(string actionId) => new()
    {
        ActionCategory = ActionCategory.Timeline.ToString(),
        ActionId = actionId,
        ActionName = actionId,
    };

    private static KeyEvent Input(string uid, int switchId, bool pressed) => new()
    {
        Uid = uid,
        SwitchId = switchId,
        IsPressed = pressed,
        TransportType = "Synthetic",
        InputId = $"{uid}:{(pressed ? "P" : "R")}:SW_{switchId:00}",
        ReceivedAtUtc = DateTime.UtcNow,
    };

    private static async Task WaitForCountAsync(ConcurrentQueue<ActionRequest> requests, int count)
    {
        var deadline = DateTime.UtcNow.AddSeconds(2);
        while (requests.Count < count && DateTime.UtcNow < deadline)
            await Task.Delay(5);

        Assert.Equal(count, requests.Count);
    }

    private sealed class ExecutionHarness
    {
        private readonly MappingResolver resolver;
        private readonly InputActionPipeline pipeline;
        private readonly int rotarySensitivity;

        public ExecutionHarness(
            Func<string, string, ButtonConfig?> single,
            Func<string, string, ButtonConfig?> combo,
            int rotarySensitivity)
        {
            this.rotarySensitivity = rotarySensitivity;
            resolver = new MappingResolver(single, combo);
            pipeline = new InputActionPipeline(resolver, request =>
            {
                Requests.Enqueue(request);
                return ActionExecutionResult.Success("captured");
            });
        }

        public ConcurrentQueue<ActionRequest> Requests { get; } = new();

        public KeyboardInputState CreateState() => new(resolver, pipeline, () => rotarySensitivity);
    }

    private sealed class CapturingExecutor : IActionExecutor
    {
        public ActionExecutionContext? Context { get; private set; }

        public ActionExecutionResult Execute(ActionExecutionContext context)
        {
            Context = context;
            return ActionExecutionResult.Success("captured");
        }
    }
}
