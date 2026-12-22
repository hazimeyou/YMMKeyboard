using System.Collections;
using System.Reflection;
using System.Windows;

namespace YMMKeyboardPlugin.Integration.ToolBox;

public sealed record ToolBoxEntry(string Id, string DisplayName, string Group);
public sealed record ToolBoxCatalog(string Status, string Version, IReadOnlyList<ToolBoxEntry> Entries);

public static class ToolBoxBridge
{
    private const string Supported = "4.0.0+e8ee27a444dd9bd47eb281937bec3655cdb42654";

    // Only already-loaded assemblies and public v4 catalog members. Never load or cache an addon.
    public static ToolBoxCatalog ReadCatalog()
    {
        try
        {
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null || !dispatcher.CheckAccess() || dispatcher.HasShutdownStarted)
                return new("WrongThread", "", []);
            var candidates = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name == "ToolBox").ToArray();
            if (candidates.Length == 0) return new("Missing", "", []);
            if (candidates.Length != 1) return new("Ambiguous", "", []);
            var assembly = candidates[0];
            var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
            if (version != Supported || assembly.GetName().Version != new Version(4, 0, 0, 0))
                return new("Unsupported", version, []);

            var catalog = assembly.GetType("ToolBox.Commons.CommandCatalog", true)!;
            var getEntries = catalog.GetMethod("GetEntries", BindingFlags.Public | BindingFlags.Static,
                null, Type.EmptyTypes, null);
            if (!catalog.IsPublic || getEntries?.Invoke(null, null) is not IEnumerable rows)
                return new("Error", version, []);
            var result = new List<ToolBoxEntry>();
            foreach (object row in rows)
            {
                string Field(string name) => row.GetType().GetProperty(name)?.GetValue(row) as string
                    ?? throw new InvalidOperationException(name);
                result.Add(new(Field("CommandName"), Field("DisplayName"), Field("GroupName")));
            }
            // GetEntries hides collisions. A display entry is never an execution grant.
            return new("Ready", version, result.AsReadOnly());
        }
        catch (Exception)
        {
            return new("Error", "", []);
        }
    }
}
