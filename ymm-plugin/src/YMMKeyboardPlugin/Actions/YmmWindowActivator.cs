using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using YMMKeyboardPlugin.Logging;

namespace YMMKeyboardPlugin.Actions;

public sealed class YmmWindowActivator : IYmmWindowActivator
{
    private const int SwRestore = 9;

    public bool TryEnsureForeground(out ShortcutWindowActivationResult result)
    {
        result = new ShortcutWindowActivationResult
        {
            BeforeForegroundWindowTitle = GetForegroundWindowTitle(),
        };

        try
        {
            var window = Application.Current?.MainWindow;
            if (window is null)
            {
                result = result with { Message = "main window unavailable" };
                PluginLogger.Warn("YmmWindowActivator", result.Message);
                return false;
            }

            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero)
            {
                result = result with
                {
                    TargetWindowTitle = window.Title ?? string.Empty,
                    TargetProcessName = Process.GetCurrentProcess().ProcessName,
                    Message = "main window handle unavailable",
                };
                PluginLogger.Warn("YmmWindowActivator", result.Message);
                return false;
            }

            result = result with
            {
                TargetWindowTitle = window.Title ?? string.Empty,
                TargetProcessName = Process.GetCurrentProcess().ProcessName,
            };

            if (IsIconic(handle))
                ShowWindow(handle, SwRestore);

            window.Activate();
            window.Focus();
            SetForegroundWindow(handle);
            Thread.Sleep(40);

            result = result with
            {
                AfterForegroundWindowTitle = GetForegroundWindowTitle(),
                Succeeded = IsYmmForeground(out var detail),
                Message = detail,
            };

            if (result.Succeeded)
                PluginLogger.Info("YmmWindowActivator", $"foreground ensured: {result.TargetWindowTitle} / {result.TargetProcessName}; before={result.BeforeForegroundWindowTitle}; after={result.AfterForegroundWindowTitle}");
            else
                PluginLogger.Warn("YmmWindowActivator", $"foreground not confirmed: {result.TargetWindowTitle} / {result.TargetProcessName}; before={result.BeforeForegroundWindowTitle}; after={result.AfterForegroundWindowTitle}; detail={result.Message}");

            return result.Succeeded;
        }
        catch (Exception ex)
        {
            result = result with
            {
                AfterForegroundWindowTitle = GetForegroundWindowTitle(),
                Message = ex.Message,
            };
            PluginLogger.Warn("YmmWindowActivator", $"foreground activation failed: {ex.Message}");
            return false;
        }
    }

    private static string GetForegroundWindowTitle()
    {
        try
        {
            var hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero)
                return string.Empty;

            var builder = new StringBuilder(512);
            var length = GetWindowText(hwnd, builder, builder.Capacity);
            return length > 0 ? builder.ToString() : string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static bool IsYmmForeground(out string detail)
    {
        detail = string.Empty;
        try
        {
            var hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero)
            {
                detail = "foreground window unavailable";
                return false;
            }

            _ = GetWindowThreadProcessId(hwnd, out var pid);
            if (pid == 0)
            {
                detail = "foreground process unavailable";
                return false;
            }

            var process = Process.GetProcessById((int)pid);
            var processName = process.ProcessName;
            var title = process.MainWindowTitle ?? string.Empty;
            detail = $"{processName} | {title}";
            return processName.Contains("YukkuriMovieMaker", StringComparison.OrdinalIgnoreCase)
                || processName.Contains("YMM", StringComparison.OrdinalIgnoreCase)
                || title.Contains("YukkuriMovieMaker", StringComparison.OrdinalIgnoreCase)
                || title.Contains("YMM", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            detail = ex.Message;
            return false;
        }
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
}
