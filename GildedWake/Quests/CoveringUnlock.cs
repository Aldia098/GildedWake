// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Linq;

namespace Saucy.Quests;

internal static class CoveringUnlock
{
    public const ushort Id = 576;
    public const uint Row = 65536 + Id;
    public const int OptionCount = 5;

    // Training order is speed, acceleration, stamina, endurance, cunning.
    // The journal lists cunning third. Never use the training index as a UI index.
    private static readonly uint[] Feeds = [10147, 10148, 10150, 10151, 10149];

    public static bool Contact(ushort quest, QuestStep step) => quest == Id && step is
        { Do: "AcceptQuest", Zone: 388, Object: 1011030 } or { Do: "CompleteQuest", Zone: 148, Object: 1010472 };

    public static uint Reward(ushort quest, IEnumerable<int> stats, IEnumerable<uint> offered)
    {
        if (quest != Id || !offered.Where(i => i != 0).Order().SequenceEqual(Feeds.Order())) return 0;
        int stat = stats.Where(i => i is >= 0 and < OptionCount).DefaultIfEmpty(0).Min();
        return Feeds[stat];
    }

    public static int Option(uint expected, ReadOnlySpan<uint> items)
    {
        if (expected == 0 || items.Length != OptionCount) return -1;
        int index = -1, seen = 0;
        for (int i = 0; i < items.Length; i++)
        {
            uint item = items[i] % 1_000_000;
            int stat = Array.IndexOf(Feeds, item);
            if (stat < 0 || (seen & (1 << stat)) != 0) return -1;
            seen |= 1 << stat;
            if (item == expected) index = i;
        }
        return index;
    }

    // Arrival at a free standing spot isn't proof that an NPC behind a
    // counter is in range. Re-approach only the verified quest actor.
    public static float? Approach(bool inRange, int attempts) =>
        inRange ? null : attempts switch { 0 => 2.3f, 1 => 1.8f, 2 => 1.4f, _ => null };
}
