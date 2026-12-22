using System.IO;
using System.Runtime.CompilerServices;

namespace YMMKeyboardPlugin.Tests;

internal static class TestDiagnostics
{
    [ModuleInitializer]
    internal static void Isolate()
    {
        var logs = Directory.CreateTempSubdirectory("ymmkeyboard-tests-");
        Environment.SetEnvironmentVariable("YMMK_DIAGNOSTICS_DIR", logs.FullName);
        Environment.SetEnvironmentVariable("YMMK_INPUT_DIAGNOSTICS_DIR", logs.FullName);
    }
}
