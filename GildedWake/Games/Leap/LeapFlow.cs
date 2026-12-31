// SPDX-License-Identifier: AGPL-3.0-or-later
namespace Saucy;

internal enum LeapMode { Next, Tour, Here }
internal enum LeapAction { Hold, Register, OnEntry, InCourse, Left, Cancel }

// A session may only enter a single course once. Releasing movement (including for manual
// input) never implicitly rearms it, even when the territory briefly reloads.
internal sealed class LeapFlow(LeapMode mode, ulong owner, long latestEntry)
{
    public LeapMode Mode { get; } = mode;
    public ushort Round { get; private set; }

    public LeapAction Advance(ulong player, bool transitioning, uint zone, ushort content, long now,
        bool committed, bool finishOnly, bool conflict)
    {
        if (conflict || owner == 0 || player != owner) return LeapAction.Cancel;
        if (transitioning) return LeapAction.Hold;
        if (SirenBox.LeapOfFaith.CourseIds.Territory(zone))
        {
            if (content == 0) return LeapAction.Hold;
            if (!SirenBox.LeapOfFaith.CourseIds.Contains(content)) return LeapAction.Cancel;
            if (Round == content) return LeapAction.InCourse;
            if (Round != 0) return LeapAction.Cancel;
            Round = content;
            return LeapAction.OnEntry;
        }
        if (Round != 0) return LeapAction.Left;
        if (zone != 144 || Mode == LeapMode.Here) return LeapAction.Cancel;
        // Once our own queue has popped, accept it even if the GATE marker expires.
        if (!committed && (finishOnly || now >= latestEntry)) return LeapAction.Cancel;
        if (committed && latestEntry != long.MaxValue && now >= latestEntry + 90) return LeapAction.Cancel;
        return LeapAction.Register;
    }

    // An early arrival in the Chocobo Square still needs a transfer back to the main Saucer.
    public static bool NeedsTransfer(uint zone) => zone == 388;
    public static bool LiveEntry(long slot, long end, long now) =>
        end > now && now >= slot && end - slot <= 1200;
    public static bool AcceptPop(bool requested, uint poppedId) =>
        requested && SirenBox.LeapOfFaith.CourseIds.Contains(poppedId);
    public static bool OwnsDialogue(bool requested, ulong registrar, ulong target) =>
        requested && registrar != 0 && registrar == target;
    public static bool MissedEntry(long observedEnd, long currentEnd, long now) =>
        observedEnd > 0 && (now >= observedEnd || currentEnd > 0 && observedEnd != currentEnd);
    public static bool MayLeave(bool enabled, bool openedChest, bool ownRound) => enabled && openedChest && ownRound;
    public static bool StartOnEntry(LeapMode mode, bool autoStart) => mode == LeapMode.Here || autoStart;
    public static bool IsCompetitor(string name, bool loaded) => loaded && name is "SirenBox" or "AutoLeap";
}
