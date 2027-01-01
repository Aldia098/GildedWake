using System;
using System.Numerics;

namespace MappingTheRealm.Navigation.Movement;

internal enum RouteInputState { Clear, Yielding, MovementCommand, Conflict }

// Movement axes are shared with the game and other controllers. Only sample the
// original, usable input, before steering. Consume it once on the framework tick.
internal sealed class RouteInput
{
    private const float Neutral = 0.001f;
    // Give control back before the navigator's 1500 ms stall-and-replan timer.
    private const long ConflictMs = 900;
    private const long MaxSampleGapMs = 350;
    private const float Progress = 0.15f;
    private long? blockedSince;
    private long lastSample;
    private Vector3 origin;
    private Vector3 goal;

    internal bool Pending { get; private set; }

    internal bool CanSteer(float left, float forward, float up = 0)
    {
        // A second neutral pass cannot erase a valid input from this frame.
        if (!(MathF.Abs(left) <= Neutral && MathF.Abs(forward) <= Neutral && MathF.Abs(up) <= Neutral))
            Pending = true;
        return !Pending;
    }

    internal RouteInputState Consume(long now, Vector3 position, Vector3 target, bool movementCommand)
    {
        var hadInput = Pending;
        Pending = false;
        if (!hadInput || movementCommand)
        {
            blockedSince = null;
            return hadInput ? RouteInputState.MovementCommand : RouteInputState.Clear;
        }

        // Yield on every non-neutral sample, but do not discard a viable route
        // on a brief pulse or while still advancing up the ramp. Compare against
        // a fixed goal so a changing steering target cannot fake progress.
        if (blockedSince is null || now < lastSample || now - lastSample > MaxSampleGapMs ||
            Vector3.Distance(position, goal) + Progress <= Vector3.Distance(origin, goal))
        {
            origin = position;
            goal = target;
            blockedSince = now;
        }
        lastSample = now;
        return now - blockedSince.Value >= ConflictMs ? RouteInputState.Conflict : RouteInputState.Yielding;
    }

    internal void Reset()
    {
        Pending = false;
        blockedSince = null;
    }
}
