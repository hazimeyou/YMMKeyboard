using System.Reflection;
using YukkuriMovieMaker.Project;

namespace YMMKeyboardPlugin.Actions;

// Implemented only by the isolated STA fixture. Production never substitutes a
// CurrentFrame write for a missing preview method.
internal interface IPreviewSeekHost
{
    Func<int, Task>? Resolve(Timeline timeline);
}

internal static class YmmPreviewSeek
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    // Cache metadata only. YMM4 has multiple main windows and Application.MainWindow
    // can refer to the first project even after a different window becomes active.
    private static readonly Type? AppType = typeof(Timeline).Assembly.GetType("YukkuriMovieMaker.App");
    private static readonly Type? MainType = typeof(Timeline).Assembly.GetType("YukkuriMovieMaker.ViewModels.MainViewModel");
    private static readonly MethodInfo? Active = AppType?.GetMethod("GetActiveMainViewModel", Instance, Type.EmptyTypes);
    private static readonly FieldInfo? Model = MainType?.GetField("model", Instance);
    private static readonly PropertyInfo? Current = Model?.FieldType.GetProperty("Timeline", Instance);
    private static readonly MethodInfo? Seek = MainType?.GetMethod("SeekPreviewAsync", Instance, [typeof(int)]);

    internal static bool IsCompatible => MainType is not null && Active?.ReturnType == MainType &&
        Current?.PropertyType == typeof(Timeline) && Seek?.ReturnType == typeof(Task);

    internal static Func<int, Task>? Resolve(Application app, Timeline timeline)
    {
        if (app is IPreviewSeekHost fixture) return fixture.Resolve(timeline);
        if (!IsCompatible || !AppType!.IsInstanceOfType(app)) return null;
        var vm = Active!.Invoke(app, null);
        if (vm is null || Model!.GetValue(vm) is not { } model ||
            !ReferenceEquals(Current!.GetValue(model), timeline)) return null;

        return Seek!.CreateDelegate<Func<int, Task>>(vm);
    }
}
