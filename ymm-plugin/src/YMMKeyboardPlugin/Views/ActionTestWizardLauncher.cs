using System.Windows;

namespace YMMKeyboardPlugin.Views;

public static class ActionTestWizardLauncher
{
    private static ActionTestWizardWindow? currentWindow;

    public static bool Show()
    {
        var application = Application.Current;
        if (application?.Dispatcher is null)
            return false;

        if (!application.Dispatcher.CheckAccess())
            return application.Dispatcher.Invoke(Show);

        try
        {
            if (currentWindow is { IsLoaded: true })
            {
                if (currentWindow.WindowState == WindowState.Minimized)
                    currentWindow.WindowState = WindowState.Normal;

                currentWindow.Activate();
                currentWindow.Topmost = true;
                currentWindow.Topmost = false;
                currentWindow.Focus();
                return true;
            }

            currentWindow = new ActionTestWizardWindow();
            currentWindow.Closed += (_, _) => currentWindow = null;
            currentWindow.Show();
            currentWindow.Activate();
            return true;
        }
        catch
        {
            currentWindow = null;
            return false;
        }
    }
}
