// SPDX-License-Identifier: AGPL-3.0-or-later
namespace Saucy;

// A trip can repeat the venture we observed as complete. Never pick a new task for an idle retainer.
internal readonly record struct VentureTicket(ulong Owner, ulong Retainer, uint TaskId, uint Due)
{
    internal bool IsReady(long now) =>
        Owner != 0 && Retainer != 0 && TaskId != 0 && Due != 0 && now > 0 && Due <= now;

    internal bool MayRepeat(ulong owner, ulong selected, uint proposed, int coins, int cost) =>
        Owner == owner && Retainer == selected && TaskId != 0 && TaskId == proposed && cost > 0 && coins >= cost;

    internal bool Renewed(ulong selected, uint current, long newDue, long now) =>
        Retainer == selected && TaskId == current && newDue > Due && newDue > now;
}
