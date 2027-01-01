// SPDX-License-Identifier: AGPL-3.0-or-later
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;

internal sealed partial class Package
{
    // Exercise the packaged host with its actual queue and mock log. Its normal
    // constructor starts the live navigator, which must not run in a test.
    private void CheckInputStop()
    {
        var nav = Module("GildedWake.Navigation");
        var hostType = nav.GetType("MappingTheRealm.TravelHost", true)!;
        var host = RuntimeHelpers.GetUninitializedObject(hostType);
        var queueField = hostType.GetField("routeQueue", Members)!;
        var queue = Activator.CreateInstance(queueField.FieldType)!;
        queueField.SetValue(host, queue);
        var enqueue = queue.GetType().GetMethod("Enqueue", Members)!;
        var release = queue.GetType().GetMethod("Release", Members)!;
        var stop = hostType.GetMethod("RecordInputStop", Members)!;
        var activeType = nav.GetType("MappingTheRealm.ActiveRoute", true)!;
        var inputType = stop.GetParameters()[1].ParameterType;
        foreach (var reason in new[] { "MovementCommand", "Conflict" })
        {
            using var first = new CancellationTokenSource();
            using var next = new CancellationTokenSource();
            object Route(CancellationTokenSource cts) => Activator.CreateInstance(activeType, "GildedWake", cts)!;
            var a = Route(first);
            var b = Route(next);
            var running = (Task)enqueue.Invoke(queue, [a, false, false])!;
            var waiting = (Task)enqueue.Invoke(queue, [b, false, true])!;
            if (!running.IsCompletedSuccessfully || waiting.IsCompleted)
                throw new InvalidDataException("Expected one active and one queued request.");
            stop.Invoke(host, [new Vector3(77.12627f, -7.467989f, -52.8756f), Enum.Parse(inputType, reason)]);
            if (!first.IsCancellationRequested || !next.IsCancellationRequested || !waiting.IsCanceled)
                throw new InvalidDataException($"Input stop did not cancel the entire route: {reason}");
            release.Invoke(queue, [b]);
            release.Invoke(queue, [a]);
        }
        Console.WriteLine("Packaged navigation: input takeover and conflict cancel active and queued requests, fresh start passed.");
    }

    private delegate Task Walk(Func<Task> approach, Func<bool> building, Func<IEnumerable<Vector3>> look,
        Func<Vector3, Task<bool>> reach, Func<Vector3, Task> stand, string noSpot, CancellationToken token, int lookMs);

    internal void CheckNpcApproach(Assembly plugin)
    {
        var type = plugin.GetType("Saucy.StandingSpot", true)!;
        var walk = type.GetMethod("Walk", Members)!.CreateDelegate<Walk>();
        var goal = new Vector3(76.07157f, -5.0320287f, -64.27164f);
        foreach (var stopAt in new[] { "approach", "look", "reach", "stand", "none" })
        {
            using var cts = new CancellationTokenSource();
            void Visit(string stage)
            {
                if (cts.IsCancellationRequested)
                    throw new InvalidDataException($"NPC walk entered {stage} after cancellation at {stopAt}.");
                if (stage == stopAt) cts.Cancel();
            }

            var stands = 0;
            Task result = walk(
                () => { Visit("approach"); return Task.CompletedTask; },
                () => { Visit("building"); return false; },
                () => { Visit("look"); return [goal]; },
                _ => { Visit("reach"); return Task.FromResult(true); },
                _ => { Visit("stand"); ++stands; return Task.CompletedTask; },
                "No spot", cts.Token, 100);
            if ((stopAt == "none" ? !result.IsCompletedSuccessfully : !result.IsCanceled) ||
                stands != (stopAt is "stand" or "none" ? 1 : 0))
                throw new InvalidDataException($"NPC approach cancellation mismatch at {stopAt}.", result.Exception);
        }
        Console.WriteLine("Packaged NPC walk: cancellation at approach, spot search, route check, final step and normal arrival passed.");
    }
}
