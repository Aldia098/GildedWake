// SPDX-License-Identifier: AGPL-3.0-or-later
using MappingTheRealm.Navigation.Movement;
using System.Numerics;

internal static class RouteInputTests
{
    private static void Check(bool value, string label)
    {
        if (!value) throw new InvalidDataException(label);
    }

    private static void CheckTakeover()
    {
        var owners = new Saucy.IPC.RouteOwners();
        int previous = 0, stops = 0, queued = 0;
        var old = new TaskCompletionSource();
        var moving = new TaskCompletionSource();
        var waiting = new TaskCompletionSource();
        var next = new TaskCompletionSource();
        Action release = () => { stops++; owners.Clear(); };
        owners.Track(old.Task, () => previous++);
        owners.Track(moving.Task, release);
        owners.Track(waiting.Task, release);
        owners.Track(next.Task, () => queued++);
        old.SetResult();
        owners.BeforeUpdate();
        // The manual stop is synchronous in TravelHost, but a chained NPC
        // request may complete asynchronously after the cancellation callback.
        moving.SetCanceled();
        owners.TakeOver(e => throw e);
        waiting.SetCanceled();
        next.SetCanceled();
        owners.BeforeUpdate();
        owners.TakeOver(e => throw e);
        Check(previous == 0 && stops == 1 && queued == 1, "stop only the owners of interrupted routes, once");
        var normal = new TaskCompletionSource();
        owners.Track(normal.Task, release);
        owners.Clear();
        owners.TakeOver(e => throw e);
        Check(stops == 1, "routine stop must not leak into next journey");

        // The final approach was retried 58 and 117 ms later, then a new
        // journey started after 5 s. Reproduce those times with a real binding.
        foreach (var duration in new[] { 1, 120, 900, 12000 })
        {
            bool running = true;
            int requests = 0;
            var input = new RouteInput();
            var route = new TaskCompletionSource();
            owners.Track(route.Task, () => running = false);
            foreach (int ms in new[] { 0, 58, 117, 135, 4000, 5000, 5100, 10000, 15000 })
            {
                owners.BeforeUpdate();
                if (!running) continue;
                requests++;
                input.CanSteer(1, 0);
                if (input.Consume(ms, new(-50.55f, 3.26f, -70.95f), new(-51.74f, 3.25f, -66.06f),
                        ms < duration) == RouteInputState.MovementCommand)
                {
                    route.SetCanceled();
                    owners.TakeOver(e => throw e);
                }
            }
            Check(route.Task.IsCanceled && !running && requests == 1, $"takeover must not retry after {duration} ms input");
        }
        Console.WriteLine("Route owners: key tap, held movement and queued walks released once without a delayed restart.");
    }

    internal static void Run()
    {
        CheckTakeover();
        // T144, final 1-yalm approach on the Event Square ramp. The positions
        // and timing are from the incident. Axis pulses are synthetic.
        var input = new RouteInput();
        var goal = new Vector3(76.07157f, -5.0320287f, -64.27164f);
        (long ms, Vector3 point)[] ramp =
        [
            (0, new(77.45707f, -7.5f, -52.13262f)),
            (50, new(77.3732f, -7.500001f, -52.28157f)),
            (109, new(77.22869f, -7.5f, -52.540733f)),
            (168, new(77.12627f, -7.467989f, -52.8756f))
        ];
        foreach (var (ms, point) in ramp)
        {
            Check(!input.CanSteer(0, 1), "Do not overwrite an external axis");
            Check(!input.CanSteer(0, 0), "A second callback lost the first input");
            Check(input.Consume(ms, point, goal, false) == RouteInputState.Yielding, "False stop on ramp");
        }
        Check(input.Consume(186, ramp[^1].point, goal, false) == RouteInputState.Clear, "Stale input after ramp");
        Check(input.CanSteer(0.00001f, -0.00001f), "Floating point noise prevented steering");
        Check(input.Consume(200, goal, goal, true) == RouteInputState.Clear, "Unrelated input with no motion");

        foreach (var fps in new[] { 20, 60, 120, 240 })
        {
            input.Reset();
            for (var i = 0; i <= fps * 2; ++i)
            {
                var position = Vector3.Lerp(ramp[0].point, goal, i / (2f * fps));
                input.CanSteer(-0.2f, 0.98f);
                Check(input.Consume(1000L * i / fps, position, goal, false) == RouteInputState.Yielding,
                    $"Forward progress lost at {fps} FPS");
            }
        }

        input.Reset();
        input.CanSteer(0, 1);
        Check(input.Consume(0, ramp[0].point, goal, true) == RouteInputState.MovementCommand, "Manual movement ignored");
        input.CanSteer(0, 0, -0.8f);
        Check(input.Consume(16, default, goal, true) == RouteInputState.MovementCommand, "Vertical movement ignored");
        input.CanSteer(1, 0);
        Check(input.Consume(32, default, goal, false) == RouteInputState.Yielding, "Pulse after manual input");
        Check(input.Consume(48, default, goal, false) == RouteInputState.Clear, "Missing sample carried over");
        input.CanSteer(1, 0);
        Check(input.Consume(1400, default, goal, false) == RouteInputState.Yielding, "Separate pulses accumulated");
        input.CanSteer(1, 0);
        Check(input.Consume(3400, default, goal, false) == RouteInputState.Yielding, "A long frame was treated as held input");
        for (var ms = 3410; ms <= 4300; ms += 10)
        {
            input.CanSteer(1, 0);
            Check(input.Consume(ms, default, goal * (4300 - ms) / 900f, false) ==
                  (ms < 4300 ? RouteInputState.Yielding : RouteInputState.Conflict), "Persistent competing movement");
        }
        input.CanSteer(1, 0);
        input.Reset();
        Check(input.CanSteer(0, 0) && input.Consume(5000, default, goal, false) == RouteInputState.Clear, "State survived stop");
        Console.WriteLine("T144 movement: 186 ms ramp, 20/60/120/240 FPS, stale input, manual takeover and conflict passed.");
    }
}
