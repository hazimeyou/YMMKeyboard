using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Models;

namespace YMMKeyboardPlugin.Actions;

// The dispatcher owns this queue. Submit never waits for YMM. While one seek
// runs, preserve the order of input steps but send just the next absolute target.
internal sealed class PreviewSeekQueue(Func<int> read, Func<int> length,
    Func<Func<int, Task>?> resolve)
{
    private sealed record Request(int Delta, Func<bool> Fresh)
    {
        internal TaskCompletionSource<ActionExecutionResult> Completion { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private readonly List<Request> pending = [];
    private bool running;
    private bool invoking;

    internal ActionExecutionResult Submit(int delta, Func<bool> fresh)
    {
        if (invoking) return ActionExecutionResult.Skipped("Reentrant seek");
        if (pending.Count >= 512 || !fresh() || length() <= 0 || resolve() is null)
            return ActionExecutionResult.Skipped("Preview unavailable, input expired or queue full");
        var request = new Request(delta, fresh);
        pending.Add(request);
        if (!running) _ = DrainAsync();
        var task = request.Completion.Task;
        if (task.IsCompletedSuccessfully) return task.Result;
        var result = ActionExecutionResult.Partial("シーク受付 preview=pending");
        result.Completion = task;
        return result;
    }

    private async Task DrainAsync()
    {
        running = true;
        Request[] batch = [];
        try
        {
            while (pending.Count > 0)
            {
                batch = pending.ToArray();
                pending.Clear();
                if (resolve() is not { } seek || length() <= 0)
                    break;
                int before = read(), target = before, last = length() - 1;
                foreach (var request in batch)
                {
                    if (!request.Fresh())
                    {
                        request.Completion.TrySetResult(ActionExecutionResult.Skipped("Stale input"));
                        continue;
                    }
                    // Clamp every step, including reversals at either boundary.
                    target = (int)Math.Clamp((long)target + request.Delta, 0, last);
                }
                if (before != target)
                {
                    Task work;
                    invoking = true;
                    try { work = seek(target); }
                    finally { invoking = false; }
                    await work;
                }

                // Freshness is checked before execution. Rendering itself may
                // take longer than the HID deadline and cannot be cancelled.
                if (resolve() is null) break;
                int after = read();
                var message = $"Seek before={before} target={target} actual={after} inputs={batch.Length} preview=unverified";
                var result = after == target ? ActionExecutionResult.Success(message) : ActionExecutionResult.Failed(message);
                result.BeforeValue = before.ToString();
                result.AfterValue = after.ToString();
                result.ResolvedPropertyName = "CurrentFrame";
                Complete(batch, result);
                if (!result.Succeeded)
                {
                    PluginLogger.Warn(nameof(PreviewSeekQueue), message);
                    break;
                }
                batch = [];
            }
        }
        catch (Exception ex)
        {
            PluginLogger.Error(nameof(PreviewSeekQueue), "Host preview seek failed", ex);
            Complete(batch, ActionExecutionResult.Failed("Preview seek failed", ex));
        }
        finally
        {
            var stopped = ActionExecutionResult.Skipped("Seek cancelled after failure or timeline change");
            Complete(batch, stopped);
            Complete(pending, stopped);
            pending.Clear();
            running = false;
        }
    }

    private static void Complete(IEnumerable<Request> requests, ActionExecutionResult result)
    {
        foreach (var request in requests)
            request.Completion.TrySetResult(result);
    }
}
