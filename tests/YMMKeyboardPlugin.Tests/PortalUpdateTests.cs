#if NET11_0_OR_GREATER
using System.Reflection;
using YMMKeyboardPlugin.Key;
using YMMKeyboardPlugin.Mapping;
using YMMKeyboardPlugin.Plugin;
using YukkuriMovieMaker.Plugin;
using YukkuriMovieMaker.Plugin.Update;
using Xunit;

namespace YMMKeyboardPlugin.Tests;

public sealed class PortalUpdateTests
{
    [Fact]
    public void Host_reads_repository_and_installed_version_without_opening_a_device()
    {
        using var plugin = new MyToolPlugin(new Keymacro(new KeyboardConnectionManager([]),
            new KeyboardInputState(new MappingResolver(), InputActionPipeline.Default, () => 1)));
#pragma warning disable CS0618 // IPlugin.Updater is the beta API used by the 4.58 portal.
        var updater = Assert.IsType<GitHubReleasesPluginUpdater<MyToolPlugin>>(((IPlugin)plugin).Updater);
#pragma warning restore CS0618

        Assert.Equal("https://github.com/hazimeyou/YMMKeyboard", updater.PluginUrl);
        var version = typeof(MyToolPlugin).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
        Assert.NotNull(version);
        Assert.True(PluginVersion.TryParse(version.InformationalVersion, out var expected));
        Assert.Equal(expected.Version, updater.CurrentVersion.Version);
        Assert.Equal(expected.Suffix, updater.CurrentVersion.Suffix);
    }
}
#endif
