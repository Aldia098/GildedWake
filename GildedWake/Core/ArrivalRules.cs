// SPDX-License-Identifier: AGPL-3.0-or-later
using System.Collections.Generic;

namespace Saucy;

// Waiting for a game window is a preference, not an active run. Only the five
// passive listeners below can safely remain installed until manual entry.
internal static class ArrivalRules
{
    internal const string Leap = "LeapOfFaith", Rescue = "Cliffhanger";
    internal static bool Gate(string key) => key is ModuleNames.SliceIsRight or
        ModuleNames.AnyWayTheWindBlows or ModuleNames.AirForceOne;

    internal static bool Listener(string key) => Gate(key) ||
        key is ModuleNames.MiniCactpot or ModuleNames.JumboCactpot;

    internal static bool Machine(string key) => key is ModuleNames.OutOnALimb or ModuleNames.FinerMiner
        or ModuleNames.CuffACur or ModuleNames.CrystalTowerStriker or ModuleNames.MonsterToss or ModuleNames.MooglesPaw;

    internal static bool Supports(string key) => Listener(key) || Machine(key) ||
        key is ModuleNames.TripleTriad or ModuleNames.Mahjong or ModuleNames.KeyboundBrawler or Leap or Rescue;

    // On older saves, participating in a scheduled event used the same setting
    // as listening for the player to enter it. Snapshot the selection once,
    // before either side is edited. An explicitly empty itinerary stays empty.
    internal static HashSet<string> InitialTour(HashSet<string>? saved, IEnumerable<string> enabled,
        bool sliceMovement, bool windMovement)
    {
        if (saved != null) return saved;
        var selected = new HashSet<string>();
        foreach (var name in enabled)
            if (name == ModuleNames.AirForceOne ||
                name == ModuleNames.SliceIsRight && sliceMovement ||
                name == ModuleNames.AnyWayTheWindBlows && windMovement)
                selected.Add(name);
        return selected;
    }

    // Only positive evidence from this machine can start a handler. Limb and Miner
    // share MiniGameAimg. Proximity, a selected object alone and other NPC menus
    // must not be enough to claim either of them.
    internal static bool MatchesMachine(bool uniqueGame, bool sharedGame, bool menu, bool exactTarget, bool alreadyPlaying)
        => uniqueGame || sharedGame && exactTarget || menu && exactTarget && !alreadyPlaying;
}

// A local run may end while the same game is still open. A cancellation, manual
// takeover, or error must never keep starting it again on subsequent frames.
internal sealed class ArrivalLatch
{
    private bool entered;

    internal void Clear() => entered = false;

    internal bool Take(bool inside, bool enabled, bool blocked, bool ready = true)
    {
        if (!inside || !enabled) { entered = false; return false; }
        if (!ready || entered) return false;
        entered = true;
        return !blocked;
    }
}
