namespace YMMKeyboardPlugin.Actions;

public interface IYmmWindowActivator
{
    bool TryEnsureForeground(out ShortcutWindowActivationResult result);
}
