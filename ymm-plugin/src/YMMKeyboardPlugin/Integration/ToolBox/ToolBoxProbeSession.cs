using System.Windows.Threading;

namespace YMMKeyboardPlugin.Integration.ToolBox;

// R1 allows only a harmless addon probe. A real edit requires a host-owned target contract.
internal sealed class ToolBoxProbeSession : IDisposable
{
    internal const string Ping = "YMMKeyboard.R1.Ping";
    internal sealed record Target(object Identity, long Generation);
    internal enum Result { Rejected, Invoked, Uncertain }
    private readonly Dispatcher dispatcher;
    private Func<Target?>? resolveActive;
    private Func<bool>? canExecute;
    private Action? execute;
    private bool busy;

    internal ToolBoxProbeSession(Dispatcher ui, Func<Target?> resolveActive, Func<bool> canExecute, Action execute)
    {
        ui.VerifyAccess();
        dispatcher = ui;
        this.resolveActive = resolveActive;
        this.canExecute = canExecute;
        this.execute = execute;
    }

    // Capture at input time. The resolver must return null for inactive or ambiguous targets.
    internal Func<Result>? Prepare(string id)
    {
        if (!dispatcher.CheckAccess() || dispatcher.HasShutdownStarted || busy || id != Ping) return null;
        Target? expected;
        try { expected = resolveActive?.Invoke(); }
        catch (Exception) { return null; }
        if (expected?.Identity == null) return null;
        var used = 0;
        var created = Environment.TickCount64;
        return () =>
        {
            if (Interlocked.Exchange(ref used, 1) != 0 || !dispatcher.CheckAccess() || busy ||
                dispatcher.HasShutdownStarted || execute == null) return Result.Rejected;
            bool Matches() => resolveActive?.Invoke() is { } now &&
                ReferenceEquals(expected.Identity, now.Identity) && expected.Generation == now.Generation;
            busy = true;
            try
            {
                if (!Matches() || canExecute?.Invoke() != true || !Matches() || execute == null ||
                    dispatcher.HasShutdownStarted || Environment.TickCount64 - created > 250)
                    return Result.Rejected;
                execute();
                return Result.Invoked;
            }
            catch (Exception) { return Result.Uncertain; }
            finally { busy = false; }
        };
    }

    public void Dispose()
    {
        dispatcher.VerifyAccess();
        execute = null;
        canExecute = null;
        resolveActive = null;
    }
}
