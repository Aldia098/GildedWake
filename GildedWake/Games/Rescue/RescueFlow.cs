// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using System.Numerics;
using SirenBox.LeapOfFaith.Nav;

namespace Saucy;

internal sealed record RescueSite(byte Location, string Key, string Name, uint EntryMarker,
    uint SummitMarker, Vector3 Desk, Vector3 Summit, float Floor)
{
    // The fourteen GFATE variants share two pairs of markers in zone 144.
    internal static readonly RescueSite Corel = new(3, "Corel", "科瑞尔山 · 圆形广场",
        4982056, 4982057, new(-17.273f, 3.283f, -83.233f), new(-34.6896f, 18.0247f, -58.1259f), 5.66f);
    internal static readonly RescueSite Colossus = new(1, "Colossus", "巨人柱 · 奇妙广场",
        4982059, 4982058, new(49.601f, 4f, 45.089f), new(29.5436f, 31.3003f, 57.9532f), 13.077f);

    internal static RescueSite? Identify(byte location, uint marker)
    {
        RescueSite? byPlace = location switch { 1 => Colossus, 3 => Corel, _ => null };
        RescueSite? byMarker = marker switch { 4982056 or 4982057 => Corel, 4982058 or 4982059 => Colossus, _ => null };
        if (byPlace != null && byMarker != null && byMarker != byPlace) return null;
        return byPlace ?? (location == 0 ? byMarker : null);
    }

    internal bool OnSummit(Vector3 pos) => Math.Abs(pos.Y - Summit.Y) <= 1.25f && Vector3.Distance(pos, Summit) <= 3.2f;
    // OnSummit is a search area, not permission to interact. Keep following the
    // planned walk until close to the actual chick or the end of the route.
    internal const float ChickReach = 1.1f;
    internal bool AtFinalWalk(Vector3 feet, Vector3? chick) => OnSummit(feet) &&
        (Vector3.DistanceSquared(feet, Summit) <= ChickReach * ChickReach ||
         chick is { } p && OnSummit(p) && Vector3.DistanceSquared(feet, p) <= ChickReach * ChickReach);
    internal bool AtDesk(Vector3 pos) => Math.Abs(pos.Y - Desk.Y) < 3f && Vector3.Distance(pos, Desk) < 6f;
    internal bool NearCourse(Vector3 pos) => pos.Y > Floor - 1f && pos.Y < Summit.Y + 5f &&
        new Vector2(pos.X - Summit.X, pos.Z - Summit.Z).LengthSquared() < 21 * 21;

    internal bool ExpectedNpc(bool chick, uint npc, Vector3 pos) => chick
        ? (npc is 1010449 or 1010450 or >= 1010466 and <= 1010470) && OnSummit(pos)
        : (npc is 1010447 or 1010473) && AtDesk(pos);

    internal static RoutePlanner Planner(PackedCourse data) =>
        new RoutePlanner(data.Graph, data.Course) { PreserveTakeoffs = true };

    internal PackedCourse? Load(bool jog)
    {
        var packed = PackedCourse.LoadResource($"Saucy.Rescue.{Key}{(jog ? 72 : 60)}.nav");
        if (packed == null || packed.Course.ContentId != Location || packed.Course.Goal is not { } goal ||
            Vector3.Distance(goal, Summit) > 0.25f || !NearCourse(packed.Course.Start) ||
            packed.Graph.Speed != (jog ? 7.2f : 6f) || packed.Course.Trophies.Count != 0) return null;
        return packed;
    }
}

internal readonly record struct RescueEvent(RescueSite? Site, long End, bool Joined, bool Finished);
internal enum RescueStep { Wait, Hold, Manual, Approach, Climb, Retry, Succeeded, Expired, Interrupted, Lost, Cancel, Unconfirmed }

// Only the game can confirm a rescue. Being close, arriving, a dialogue or a timer cannot.
internal sealed class RescueFlow(ulong owner, bool tour, long latestEntry, bool hereOnly = false)
{
    internal const int RetryLimit = 3;
    internal const int Margin = 30;
    internal bool OnTour { get; } = tour;
    internal RescueSite? Site { get; private set; }
    internal long End { get; private set; }
    internal int Retries { get; private set; }
    internal bool Entered { get; private set; }
    internal bool Confirmed { get; private set; }
    internal bool Manual { get; private set; }
    internal int ChickRequests { get; private set; }
    internal bool ChickDialogue { get; private set; }
    internal bool CanTakeOver => Entered && !Manual && !ChickDialogue && !Confirmed;
    internal bool CanAskChick => CanTakeOver && ChickRequests < 2;
    internal void AskedChick() => ChickRequests++;
    internal void SawChickDialogue() => ChickDialogue = ChickRequests > 0;

    // Directional input gives the player this climb. The explicit button gives
    // them the whole session, including what happens after a fall.
    internal bool ManualAttempt { get; private set; }
    internal void TakeOver(bool thisClimb = false)
    {
        if (!CanTakeOver) return;
        ChickRequests = 0;
        Manual = true;
        ManualAttempt = thisClimb && !hereOnly;
        lost = -1;
    }
    internal bool Resume(ulong character, long now, RescueEvent live)
    {
        if (!Manual || character != owner || live.End != End || now >= End || live.Site != Site ||
            !live.Joined || live.Finished) return false;
        Manual = ManualAttempt = false;
        lost = -1;
        return true;
    }
    private long missing = -1;
    private long lost = -1;
    private bool retryPending;
    private bool accepted;

    internal bool CanAccept(long now, bool again, bool finishOnly, bool retry)
    {
        if (hereOnly || Site == null || Entered || accepted || finishOnly || now >= latestEntry || End - now <= Margin) return false;
        return !(again || retryPending) || (retry && (retryPending || Retries < RetryLimit));
    }

    internal void Accepted(bool again)
    {
        if (accepted) return;
        // A manual attempt may have happened before this controller was started.
        if (again && !retryPending) Retries++;
        accepted = true;
        // Keep retryPending until a joined player is actually back on the course.
    }

    internal static bool ExactQuestion(string shown, string expected) =>
        !string.IsNullOrWhiteSpace(expected) && string.Equals(shown.Trim(), expected.Trim(), StringComparison.Ordinal);

    internal RescueStep Decide(ulong player, uint zone, long now, RescueEvent e, bool loading,
        bool giveBack, bool finishOnly, bool allowRetry, bool groundedOffCourse, bool ownDialogue, bool moving = false)
    {
        if (player == 0 || player != owner || giveBack) return RescueStep.Cancel;
        if (loading) return RescueStep.Hold;
        if (zone != 144) return RescueStep.Cancel;
        if (hereOnly)
        {
            if (!Entered && (!e.Joined || e.Site == null || e.Finished)) return RescueStep.Cancel;
            allowRetry = false;
        }
        if (Site == null)
        {
            if (finishOnly || now >= latestEntry) return RescueStep.Expired;
            if (e.Site == null || e.End <= now || e.End > now + 1200) return RescueStep.Wait;
            if (e.Finished || (!e.Joined && e.End - now <= Margin))
                return OnTour ? RescueStep.Expired : RescueStep.Wait;
            Site = e.Site;
            End = e.End;
        }
        if (e.End > 0 && e.End != End || e.Site != null && e.Site != Site) return RescueStep.Interrupted;
        if (e.Site == Site && e.End == End && e.Finished)
        {
            if (!Entered || ChickRequests == 0) return RescueStep.Unconfirmed;
            Confirmed = true;
        }
        // The director may signal success before the last line of the chick's
        // dialogue. Keep just that conversation alive, even if the flag clears.
        if (Confirmed) return ownDialogue ? RescueStep.Hold : RescueStep.Succeeded;
        if (now >= End) return RescueStep.Expired;
        if (e.Site == null || e.End == 0)
        {
            if (missing < 0) missing = now;
            return now - missing < 5 ? RescueStep.Hold : RescueStep.Interrupted;
        }
        missing = -1;
        var mayEnter = !finishOnly && now < latestEntry && End - now > Margin;
        if (Manual)
        {
            if (e.Joined && !groundedOffCourse) { lost = -1; return RescueStep.Manual; }
            if (!ManualAttempt || !allowRetry || !mayEnter || Retries >= RetryLimit) return RescueStep.Cancel;
            // Never steer back while the player is still moving or in mid-air.
            if (!groundedOffCourse || moving) { lost = -1; return RescueStep.Manual; }
        }
        if (retryPending && (!e.Joined || groundedOffCourse))
        {
            if (!mayEnter || !allowRetry) return RescueStep.Lost;
            // IsJoined can lag behind a fall and can flicker during the walk back.
            // Only the platform, not a stale flag at ground level, ends the retry.
            return RescueStep.Approach;
        }
        if (e.Joined && (!Entered || !groundedOffCourse))
        {
            Entered = true;
            retryPending = false;
            lost = -1;
            return RescueStep.Climb;
        }
        if (!Entered) return mayEnter ? RescueStep.Approach : RescueStep.Expired;
        // Filter momentary director/height changes during a fall or the final conversation.
        if (lost < 0) lost = now;
        if (now - lost < 2 || ownDialogue && now - lost < 8) return RescueStep.Hold;
        if (ChickRequests > 0) return RescueStep.Unconfirmed;
        if (!allowRetry || !mayEnter || Retries >= RetryLimit) return RescueStep.Lost;
        Retries++;
        Manual = ManualAttempt = false;
        retryPending = true;
        accepted = false;
        Entered = false;
        lost = -1;
        return RescueStep.Retry;
    }

    internal static bool OwnsTalk(ulong npc, ulong target, long elapsedMs, bool occupied) =>
        npc != 0 && npc == target && occupied && elapsedMs is >= 0 and < 18000;
}

internal readonly record struct RescueBomb(uint Id, Vector3 Pos, uint Name, uint Hp, uint MaxHp, bool Dead)
{
    internal const uint BaseId = 3782;
    internal const uint NameId = 1385;
    internal const uint Explosion = 3706;
    internal const float Radius = 2f; // Action.EffectRange, not the size of the smoke.
    private const float Clearance = .45f;
    internal bool Live => Name == NameId && !Dead && (Hp != 0 || MaxHp == 0);

    internal bool Overlaps(RescueBomb other) => Covers(other.Pos, Radius + 2 * Clearance);

    internal bool Covers(Vector3 p, float extra = 0)
    {
        var d = p - Pos;
        return MathF.Abs(d.Y) < 1.75f && d.X * d.X + d.Z * d.Z <= (Radius + extra) * (Radius + extra);
    }

    // Check the full crossing before committing a jump. Both ends can be safe
    // while the middle passes through a bomb on the same platform.
    internal bool Blocks(Vector3 feet, Vector3 target, bool jump)
    {
        const float ahead = 1.5f;
        // Leave room for landing error and the first step after touching down.
        if (jump && Covers(target, 1f)) return true;
        var step = target - feet;
        var length = step.Length();
        if (length < .01f) return false;
        var t = Math.Clamp(Vector3.Dot(Pos - feet, step) / (length * length), 0, jump ? 1 : Math.Min(1, ahead / length));
        return t > 0 && Covers(feet + step * t, Clearance);
    }
}
