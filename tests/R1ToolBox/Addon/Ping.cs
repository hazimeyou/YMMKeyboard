using ToolBox.Commons;
using ToolBox.Items;
using ToolBox.Settings;

public sealed class ProbeAddon : IToolBoxAddon
{
    public string Name => "R1Ping";
    public string Description => "Test only";
    public string Author => "R1";
    public string Version => "1";
    public string? RepositoryUrl => null;
    public IReadOnlyList<DraggableItem> GetDraggableItems() => [new Ping()];
    public IReadOnlyList<ToolItemSettings> GetSettings() => [new PingSettings()];
}

public sealed class PingSettings : ToolItemSettings
{
    public override string DisplayName => "R1 Ping";
}

public sealed class Ping : DraggableItem
{
    public override Type SettingsType => typeof(PingSettings);
    public override Type ViewType => typeof(System.Windows.Controls.TextBlock);
    public override Type? ViewModelType => null;
    public override Type? SettingsViewType => null;
    public override Type? SettingsViewModelType => null;
    public override IReadOnlyList<ToolItemCommandDefinition> GetCommandDefinitions() =>
        [new("YMMKeyboard.R1.Ping", (_, p) => p is Action, (_, p) => ((Action)p!)())];
}
