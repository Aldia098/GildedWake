// SPDX-License-Identifier: AGPL-3.0-or-later
using Saucy.Framework;

namespace Saucy;

internal static unsafe partial class GoldSaucerGateRunner
{
    internal static bool OnItinerary(string name) => C.GoldSaucerGates.TourGates?.Contains(name) == true;

    internal static void SetItinerary(string name, bool selected)
    {
        if (!ArrivalRules.Gate(name)) return;
        var gates = C.GoldSaucerGates;
        gates.TourGates ??= ArrivalRules.InitialTour(null, C.EnabledModules,
            gates.SliceIsRightAutoMovement, gates.WindBlowsAutoMovement);
        if (selected) gates.TourGates.Add(name);
        else gates.TourGates.Remove(name);
    }

    // A scheduled run includes movement. Outside the tour, honour the player's hint-only preference.
    internal static bool DodgeSlices => AssistedGate == ModuleNames.SliceIsRight ||
        C.GoldSaucerGates.SliceIsRightAutoMovement;
    internal static bool AvoidWind => AssistedGate == ModuleNames.AnyWayTheWindBlows ||
        C.GoldSaucerGates.WindBlowsAutoMovement;

    // A tour temporarily needs the event handler even with manual assistance off.
    // Never persist that temporary permission to EnabledModules.
    internal static string? AssistedGate { get; private set; }

    private static void SyncGateModule()
    {
        var name = IsRunning && phase is Phase.Joining or Phase.Playing ? gate switch
        {
            Module.GateType.AirForceOne => ModuleNames.AirForceOne,
            Module.GateType.AnyWayTheWindBlows => ModuleNames.AnyWayTheWindBlows,
            Module.GateType.SliceIsRight => ModuleNames.SliceIsRight,
            _ => null
        } : null;
        if (AssistedGate == name) return;
        AssistedGate = name;
        RefreshModules();
    }
}
