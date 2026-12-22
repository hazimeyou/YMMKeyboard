using System.Text;
using YMMKeyboardPlugin.Hid;
using YMMKeyboardPlugin.Key;
using Xunit;

namespace YMMKeyboardPlugin.Tests;

public sealed class KeyboardProtocolParserTests
{
    [Fact]
    public void Serial_parser_emits_press_release_uid_and_one_detection()
    {
        using var link = new SerialKeyboardLink("COM-test");
        var detected = 0;
        var inputs = new List<KeyEvent>();
        link.DeviceDetected += _ => detected++;
        link.KeyEventReceived += (_, input) => inputs.Add(input);

        Assert.True(link.ProcessLine("A1B2:P:SW_01\r\n"));
        Assert.True(link.ProcessLine("a1b2:R:SW_01"));

        Assert.Equal(1, detected);
        Assert.Collection(inputs,
            input => AssertInput(input, "a1b2", 1, pressed: true, "Serial"),
            input => AssertInput(input, "a1b2", 1, pressed: false, "Serial"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-event")]
    [InlineData("nothex:P:SW_01")]
    [InlineData("00112233:X:SW_01")]
    public void Serial_parser_ignores_malformed_input(string line)
    {
        using var link = new SerialKeyboardLink("COM-test");
        var received = 0;
        link.KeyEventReceived += (_, _) => received++;

        Assert.False(link.ProcessLine(line));
        Assert.Equal(0, received);
    }

    [Fact]
    public void Serial_parser_strips_control_input_and_processes_read_lines_individually()
    {
        using var link = new SerialKeyboardLink("COM-test");
        KeyEvent? captured = null;
        link.KeyEventReceived += (_, input) => captured = input;

        Assert.True(link.ProcessLine("\u001b[32m00112233:P:SW_02\u001b[0m\0"));

        Assert.NotNull(captured);
        AssertInput(captured, "00112233", 2, pressed: true, "Serial");
    }

    [Fact]
    public void Serial_parser_rejects_a_hex_suffix_before_event()
    {
        using var link = new SerialKeyboardLink("COM-test");
        KeyEvent? captured = null;
        link.KeyEventReceived += (_, input) => captured = input;

        Assert.False(link.ProcessLine("uid:P:SW_01"));
        Assert.Null(captured);
    }

    [Fact]
    public void Serial_parser_preserves_unknown_switch_for_domain_filtering()
    {
        using var link = new SerialKeyboardLink("COM-test");
        KeyEvent? captured = null;
        link.KeyEventReceived += (_, input) => captured = input;

        Assert.True(link.ProcessLine("00112233:P:SW_99"));

        Assert.Equal(99, Assert.IsType<KeyEvent>(captured).SwitchId);
    }

    [Fact]
    public void Hid_ascii_parser_emits_press_release_and_embedded_uid()
    {
        using var link = CreateHidLink();
        var fallback = new SerialKeyboardDevice("fallback");
        var inputs = new List<KeyEvent>();
        link.KeyEventReceived += (_, input) => inputs.Add(input);

        Parse(link, fallback, "00112233:P:SW_01");
        Parse(link, fallback, "00112233:R:SW_01");

        Assert.Collection(inputs,
            input => AssertInput(input, "00112233", 1, pressed: true, "HID"),
            input => AssertInput(input, "00112233", 1, pressed: false, "HID"));
    }

    [Fact]
    public void Hid_matrix_parser_normalizes_coordinate_to_switch()
    {
        using var link = CreateHidLink();
        var fallback = new SerialKeyboardDevice("fallback");
        KeyEvent? captured = null;
        link.KeyEventReceived += (_, input) => captured = input;

        Parse(link, fallback, "MATRIX:K_0_1:P");

        AssertInput(Assert.IsType<KeyEvent>(captured), "fallback", 2, pressed: true, "HID");
    }

    [Theory]
    [InlineData("")]
    [InlineData("garbage")]
    [InlineData("MATRIX:K_9_9:P")]
    [InlineData("00112233:X:SW_01")]
    public void Hid_parser_ignores_empty_invalid_and_unknown_reports(string report)
    {
        using var link = CreateHidLink();
        var fallback = new SerialKeyboardDevice("fallback");
        var received = 0;
        link.KeyEventReceived += (_, _) => received++;

        Parse(link, fallback, report);

        Assert.Equal(0, received);
    }

    [Fact]
    public void Both_parsers_preserve_rotary_wire_ids()
    {
        using var serial = new SerialKeyboardLink("COM-test");
        using var hid = CreateHidLink();
        KeyEvent? serialInput = null;
        KeyEvent? hidInput = null;
        serial.KeyEventReceived += (_, input) => serialInput = input;
        hid.KeyEventReceived += (_, input) => hidInput = input;

        serial.ProcessLine("00112233:P:SW_36");
        Parse(hid, new SerialKeyboardDevice("fallback"), "00112233:P:SW_37");

        Assert.Equal(36, Assert.IsType<KeyEvent>(serialInput).SwitchId);
        Assert.Equal(37, Assert.IsType<KeyEvent>(hidInput).SwitchId);
    }

    [Fact]
    public void All_matrix_reports_round_trip_without_aliases()
    {
        using var link = CreateHidLink();
        var device = new SerialKeyboardDevice("00112233");
        var inputs = new List<KeyEvent>();
        link.KeyEventReceived += (_, input) => inputs.Add(input);
        var seen = new HashSet<string>();
        for (int row = 0; row < 6; row++)
        for (int col = 0; col < 7; col++)
        {
            inputs.Clear();
            Parse(link, device, $"K_{row}_{col}:P");
            Parse(link, device, $"K_{row}_{col}:R");
            if (col == 6 || row == 5 && col != 0)
            {
                Assert.Empty(inputs);
                continue;
            }

            int id = row == 5 ? 35 : row * 7 + col + 1;
            string name = row == 5 ? "SW35" : $"SW{row * 6 + col + 1:D2}";
            Assert.Collection(inputs,
                input => AssertInput(input, device.Uid, id, true, "HID"),
                input => AssertInput(input, device.Uid, id, false, "HID"));
            Assert.True(Models.SwitchLayout.TryGetSwitchName(inputs[0].SwitchId, out var actual));
            Assert.Equal(name, actual);
            Assert.True(seen.Add(actual));
        }
        Assert.Equal(31, seen.Count);
        foreach (int id in new[] { 0, 7, 14, 21, 28, 38, 99 })
            Assert.False(Models.SwitchLayout.TryGetSwitchName(id, out _));
    }

    [Fact]
    public async Task Reset_discards_pending_keys_and_old_rotary_threshold()
    {
        using var link = CreateHidLink();
        var device = new SerialKeyboardDevice("00112233");
        var resolver = new Mapping.MappingResolver((uid, key) => new Settings.ButtonConfig { ActionName = key });
        var calls = new System.Collections.Concurrent.ConcurrentQueue<string>();
        var pipeline = new Mapping.InputActionPipeline(resolver, request =>
        {
            calls.Enqueue(request.SwitchName);
            return Models.ActionExecutionResult.Success();
        });
        using var state = new KeyboardInputState(resolver, pipeline, () => 2);
        link.KeyEventReceived += (_, input) => state.Handle(input);
        link.InputReset += state.ClearDevice;
        foreach (var report in new[] { "SW36:P", "SW36:R", "K_1_1:P", "YMMK_RESET", "SW36:P", "SW36:P", "SW36:R" })
            Parse(link, device, report);
        await Task.Delay(100);
        Assert.Empty(calls);
        Parse(link, device, "SW36:P");
        Parse(link, device, "SW36:R");
        Assert.Equal("SW36", Assert.Single(calls));
        Parse(link, device, "K_1_1:P");
        await Task.Delay(100);
        Assert.Equal(new[] { "SW36", "SW08" }, calls.ToArray());
    }

    [Fact]
    public void Identical_products_with_distinct_serials_are_separate_candidates()
    {
        static string Group(string serial) => HidKeyboardLink.InterfaceGroup(0x2e8a, 0x4020, "YMMKeyboard", "R1", serial);
        Assert.NotEqual(Group("serial1"), Group("serial2"));
    }

    private static HidKeyboardLink CreateHidLink() => new(null, null, string.Empty, string.Empty);

    private static void Parse(HidKeyboardLink link, SerialKeyboardDevice device, string text)
    {
        var payload = Encoding.ASCII.GetBytes(text);
        var report = new byte[payload.Length + 2];
        payload.CopyTo(report, 1);
        link.ParseReport(device.Uid, device, report, report.Length);
    }

    private static void AssertInput(KeyEvent input, string uid, int switchId, bool pressed, string transport)
    {
        Assert.Equal(uid, input.Uid);
        Assert.Equal(switchId, input.SwitchId);
        Assert.Equal(pressed, input.IsPressed);
        Assert.Equal(transport, input.TransportType);
    }
}
