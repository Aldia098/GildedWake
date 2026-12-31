// SPDX-License-Identifier: AGPL-3.0-or-later
// Arena dimensions and attack shapes after Malediktus, awgil/ffxiv_bossmod (see NOTICE.md).
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Saucy.OtherGames;

internal enum SliceShape { Disk, Line, Sector }

// X/Z are planar world coordinates. A rotation of 0 faces positive Z.
internal readonly record struct SliceHazard(SliceShape Shape, Vector2 Origin, Vector2 Axis, float Width, float Front, float Back)
{
    public static SliceHazard Circle(Vector2 at, float radius) => new(SliceShape.Disk, at, default, radius, 0, 0);

    public static SliceHazard Bamboo(Vector2 at, float rotation, bool bothSides) =>
        new(SliceShape.Line, at, new(MathF.Cos(rotation), -MathF.Sin(rotation)), 2.5f, 28, bothSides ? 28 : 0);

    public static SliceHazard Charge(Vector2 from, Vector2 to)
    {
        var delta = to - from;
        var length = delta.Length();
        return length > 0.01f ? new(SliceShape.Line, from, delta / length, 3.5f, length, 0) : Circle(from, 3.5f);
    }

    public static SliceHazard Cone(Vector2 at, float angle) =>
        new(SliceShape.Sector, at, new(MathF.Sin(angle), MathF.Cos(angle)), 0, 17.5f, 0);

    public bool Contains(Vector2 point, float margin)
    {
        var d = point - Origin;
        if (Shape == SliceShape.Disk) return d.LengthSquared() <= (Width + margin) * (Width + margin);
        var along = Vector2.Dot(Axis, d);
        var across = MathF.Abs(d.X * Axis.Y - d.Y * Axis.X);
        return Shape == SliceShape.Line
            ? along >= -Back - margin && along <= Front + margin && across <= Width + margin
            : d.LengthSquared() <= (Front + margin) * (Front + margin) && across * 0.5f - along * 0.8660254f <= margin;
    }
}

internal static class SlicePlanner
{
    internal static readonly Vector2 Center = new(70.5f, -36f);
    internal const float StageRadius = 15f;
    internal const float SafeRadius = 13.5f;
    private static readonly Vector2[] Rays = CreateRays();

    private static Vector2[] CreateRays()
    {
        var rays = new Vector2[64];
        for (var i = 0; i < rays.Length; i++)
        {
            var angle = MathF.Tau * i / rays.Length;
            rays[i] = new(MathF.Cos(angle), MathF.Sin(angle));
        }
        return rays;
    }

    internal static bool Safe(Vector2 p, IReadOnlyList<SliceHazard> hazards, float margin)
    {
        if (!(Vector2.DistanceSquared(p, Center) <= SafeRadius * SafeRadius)) return false;
        for (var i = 0; i < hazards.Count; i++)
            if (hazards[i].Contains(p, margin)) return false;
        return true;
    }

    // Keep an existing escape line when a second bamboo appears unless the destination is now unsafe.
    // A straight line between two points inside the circular stage stays inside the stage.
    internal static Vector2? Pick(Vector2 here, IReadOnlyList<SliceHazard> hazards, Vector2? previous = null)
    {
        if (hazards.Count == 0 || !(Vector2.DistanceSquared(here, Center) <= StageRadius * StageRadius)) return null;
        if (previous is { } goal && Safe(goal, hazards, 0.65f) && Vector2.DistanceSquared(here, goal) > 0.09f)
            return goal;
        if (Safe(here, hazards, 0.38f)) return null;

        Vector2? best = null;
        var score = float.PositiveInfinity;
        for (var ring = 0; ring <= 27; ring++)
        {
            var radius = ring * 0.5f;
            if (MathF.Abs(Vector2.Distance(here, Center) - radius) > score) continue;
            for (var i = 0; i < (ring == 0 ? 1 : Rays.Length); i++)
            {
                var point = Center + radius * Rays[i];
                var distance = Vector2.Distance(here, point);
                if (distance >= score || !Safe(point, hazards, 0.85f)) continue;
                var penalty = 0f;
                // Avoid crossing a separate danger zone on the way out of the current one.
                for (var h = 0; h < hazards.Count; ++h)
                {
                    var hazard = hazards[h];
                    if (hazard.Contains(here, 0.2f)) continue;
                    for (var step = 1; step < distance; step++)
                    {
                        if (!hazard.Contains(Vector2.Lerp(here, point, step / distance), 0.2f)) continue;
                        penalty += 12;
                        break;
                    }
                }
                var cost = distance + penalty + radius * 0.06f;
                if (cost >= score) continue;
                best = point;
                score = cost;
            }
        }
        return best;
    }
}

// Some client builds expose only the current animation state. Retain a time-based fallback for
// markers without a timeline. Expired markers stay expired until despawn or another activation.
internal readonly record struct SliceMarker(long Seen, ushort State, long Activated, long Ends)
{
    internal static SliceMarker Start(long now) => new(now, 0, now + 5000, now + 12000);

    internal SliceMarker Observe(ushort state, long now) => state == State ? this : state switch
    {
        1 => this with { State = state, Activated = now, Ends = now + 14500 },
        4 => this with { State = state, Ends = now + 800 },
        _ => this with { State = state }
    };

    internal bool Falling(long now) => now >= Activated && now < Ends;
    internal bool Spawning(long now) => now < Activated && now < Ends;
}
