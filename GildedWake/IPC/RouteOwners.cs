using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Saucy.IPC;

// Only the framework thread dispatches movement requests and takes them back.
// A manual stop cancels the active and queued routes together. Release the tasks
// which submitted them too, before their ordinary retry timers can request a new walk.
internal sealed class RouteOwners
{
    private readonly List<(Task Route, Action Release)> pending = [];

    internal void Track(Task route, Action? release)
    {
        if (release != null && !route.IsCompleted)
            pending.Add((route, release));
    }

    // Called before navigation advances. Cancellation may finish a task synchronously
    // in that same update, so a check *after* cancellation would drop its callback.
    internal void BeforeUpdate() => pending.RemoveAll(static owner => owner.Route.IsCompleted);
    internal void Clear() => pending.Clear();

    internal void TakeOver(Action<Exception> onError)
    {
        if (pending.Count == 0) return;
        var batch = pending.ToArray();
        pending.Clear();
        HashSet<Action> handled = [];
        foreach (var (_, release) in batch)
        {
            if (!handled.Add(release)) continue;
            try { release(); }
            catch (Exception ex) { onError(ex); }
        }
    }
}
