// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Numerics;
using SirenBox.LeapOfFaith;

namespace Saucy;

internal sealed class RescueHazards
{
    // The fuse starts on spawn. In local recordings the interval to 0xE7A is
    // typically 3.7s, occasionally just under 6s. Dead actors linger for ~12s.
    // Count the short approach window only on genuinely new, nearby spawns.
    // An actor already present at entry or after a gap can explode immediately.
    private const int ScanMs = 80;
    private const int ApproachMs = 1000;
    // Continuous nearby observations start around 3.4s before a normal blast.
    // Allow 0.7s to get clear, including a scan, acceleration and latency.
    private const int EscapeMs = 2700;
    private const int MaxFuseMs = 7000;
    private readonly record struct Fuse(RescueBomb Bomb, long First, bool Fresh);
    private readonly List<RescueBomb> samples = [];
    private List<Fuse> previous = [], current = [];
    private long lastScan = -1, observingSince;

    internal Vector3 BlockedAt { get; private set; }

    internal void Reset()
    {
        lastScan = -1;
        current.Clear();
        previous.Clear();
    }

    private void Scan(RescueSite site, Vector3 feet, long tick)
    {
        if (lastScan >= 0 && tick - lastScan < ScanMs) return;
        if (lastScan < 0 || tick - lastScan > 300)
        {
            current.Clear();
            observingSince = tick;
        }
        lastScan = tick;
        (previous, current) = (current, previous);
        current.Clear();
        samples.Clear();
        RescueWorld.ReadBombs(site, samples);
        foreach (var bomb in samples)
        {
            if (!bomb.Live) continue;
            var fuse = new Fuse(bomb, tick, tick - observingSince >= 500 &&
                Vector3.DistanceSquared(feet, bomb.Pos) <= 18 * 18);
            foreach (var old in previous)
                if (old.Bomb.Id == bomb.Id && Vector3.DistanceSquared(old.Bomb.Pos, bomb.Pos) < .25f)
                {
                    fuse = old with { Bomb = bomb };
                    break;
                }
            current.Add(fuse);
        }
    }

    // A fresh landing can become a trap when an older blast blocks the next
    // step. Wait outside overlapping zones until the earlier bomb is spent.
    private bool NearOlderBlast(Fuse fuse, long tick)
    {
        foreach (var other in current)
            if (other.First < fuse.First && tick - other.First < MaxFuseMs && other.Bomb.Overlaps(fuse.Bomb))
                return true;
        return false;
    }

    internal bool Wait(RescueSite site, Runner runner, Vector3 feet, bool air, long tick)
    {
        // Keep observing through a jump without interrupting the approach or flight.
        Scan(site, feet, tick);
        if (air || runner.CommittedJump) return false;
        // Rescue always comes to rest at the takeoff. The next leg has its own
        // landing check before any movement. Don't block a long approach for it.
        var walk = runner.WalkTarget(feet);
        if ((walk ?? runner.JumpTarget) is not { } target) return false;
        return Blocked(feet, target, walk == null, tick);
    }

    internal bool WaitOnSummit(RescueSite site, Vector3 feet, Vector3 target, long tick)
    {
        Scan(site, feet, tick);
        return Blocked(feet, target, false, tick);
    }

    private bool Blocked(Vector3 feet, Vector3 target, bool jump, long tick)
    {
        bool wait = false;
        foreach (var fuse in current)
        {
            long age = tick - fuse.First;
            if (age >= MaxFuseMs) continue;
            // A newly spawned bomb behind us must not push us into an older
            // one. Leave the spot before the nearer fuse can actually go off.
            if (fuse.Bomb.Covers(feet))
            {
                if (!fuse.Fresh || age >= EscapeMs) return false;
                continue;
            }
            if (wait || !fuse.Bomb.Blocks(feet, target, jump)) continue;
            if (fuse.Fresh && age < ApproachMs && !NearOlderBlast(fuse, tick)) continue;
            BlockedAt = fuse.Bomb.Pos;
            wait = true;
        }
        return wait;
    }
}
