using System;
using System.IO;
using Xunit;
using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Diagnostics;

namespace YMMKeyboardPlugin.Tests;

[Collection("Settings file")]
public sealed class LogPreservationTests
{
    [Fact]
    public void StartupPreservesBothDailyLogs()
    {
        Assert.StartsWith("ymmkeyboard-tests-", Path.GetFileName(PluginLogger.DiagnosticsDirectoryPath));
        var paths = new[] { PluginLogger.CurrentLogFilePath, PluginLogger.DiagnosticsLogFilePath };
        var marker = Guid.NewGuid().ToString();
        foreach (var path in paths)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.AppendAllText(path, marker + Environment.NewLine);
        }

        PluginLogger.ResetOnStartup();
        PluginLogger.ResetOnStartup();
        PluginLogger.Info("Test", "after-" + marker);
        foreach (var path in paths)
            Assert.Contains(marker + Environment.NewLine, File.ReadAllText(path).Split("after-" + marker)[0]);
        foreach (var path in paths)
            Assert.Contains("after-" + marker, File.ReadAllText(path));

        Assert.NotEqual(PluginConnectionDiagnosticWriter.GetDefaultOutputPath(),
            PluginConnectionDiagnosticWriter.GetDefaultOutputPath());
    }
}
