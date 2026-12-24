using System.Collections;
using System.Reflection;
using YMMKeyboardPlugin.Logging;

namespace YMMKeyboardPlugin.Integration.ToolBox;

internal sealed class ToolBoxCommandCatalog
{
    private const string ServiceTypeName = "ToolBox.Commons.ToolBoxCommandService";

    // Only this local v3 build provides the service whose context provider is
    // ToolBoxViewModel.Instance. The v4 catalog alone does not grant execution.
    private const string SupportedVersion = "3.0.0+d5505ece83a1bffd5def267badf247acc5f15c4d";
    private static readonly Guid SupportedModule = new("b848b67c-2ef9-4e19-876e-82e514423508");

    internal static Assembly? FindCompatibleAssembly()
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || !dispatcher.CheckAccess() || dispatcher.HasShutdownStarted)
            return null;

        try
        {
            var candidates = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name == "ToolBox").Take(2).ToArray();
            if (candidates.Length != 1)
                return null;

            var assembly = candidates[0];
            if (assembly.GetName().Version != new Version(3, 0, 0, 0) ||
                assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion != SupportedVersion ||
                assembly.ManifestModule.ModuleVersionId != SupportedModule)
                return null;

            var service = assembly.GetType(ServiceTypeName);
            var contract = assembly.GetType("ToolBox.Commons.IToolBoxCommandService");
            return service is { IsPublic: true } && contract is { IsPublic: true } &&
                contract.IsAssignableFrom(service) ? assembly : null;
        }
        catch (Exception ex)
        {
            PluginLogger.Error(nameof(ToolBoxCommandCatalog), "Unable to identify the ToolBox service.", ex);
            return null;
        }
    }

    private readonly Func<Assembly?> assemblyResolver;

    internal ToolBoxCommandCatalog(Func<Assembly?> assemblyResolver)
    {
        this.assemblyResolver = assemblyResolver;
    }

    public IReadOnlyList<ToolBoxCommandInfo> GetCommands()
    {
        var assembly = assemblyResolver();
        if (assembly is null)
            return [];

        try
        {
            var serviceType = assembly.GetType(ServiceTypeName, throwOnError: false, ignoreCase: false);
            var service = serviceType?.GetProperty("Default", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            var getCommands = service?.GetType().GetMethod("GetCommands", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
            if (getCommands?.Invoke(service, null) is not IEnumerable entries)
            {
                PluginLogger.Warn("ToolBoxCommandCatalog", "ToolBox command catalog is unavailable.");
                return [];
            }

            var commands = new List<ToolBoxCommandInfo>();
            foreach (var entry in entries)
            {
                if (entry is null)
                    continue;

                var entryType = entry.GetType();
                var commandName = entryType.GetProperty("CommandName", BindingFlags.Public | BindingFlags.Instance)?.GetValue(entry) as string;
                if (string.IsNullOrWhiteSpace(commandName))
                    continue;

                var displayName = entryType.GetProperty("DisplayName", BindingFlags.Public | BindingFlags.Instance)?.GetValue(entry) as string;
                var groupName = entryType.GetProperty("GroupName", BindingFlags.Public | BindingFlags.Instance)?.GetValue(entry) as string;
                commands.Add(new ToolBoxCommandInfo(
                    commandName,
                    string.IsNullOrWhiteSpace(displayName) ? commandName : displayName,
                    groupName ?? string.Empty,
                    true));
            }

            return commands;
        }
        catch (Exception ex)
        {
            PluginLogger.Error("ToolBoxCommandCatalog", "Failed to enumerate ToolBox commands.", ex);
            return [];
        }
    }
}
