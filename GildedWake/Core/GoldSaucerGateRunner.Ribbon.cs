using Saucy.Framework;

namespace Saucy;

internal static unsafe partial class GoldSaucerGateRunner
{
    // The strip observes the current handoff. It never starts or advances a tour.
    internal static BetweenGatesActivity? RibbonFiller =>
        IsRunning && phase is Phase.Waiting or Phase.Preparing ? current?.Game : null;

    internal static Module.GateType RibbonGate =>
        IsRunning && phase is Phase.Travel or Phase.Joining or Phase.Playing ? gate : Module.GateType.None;

    internal static bool RibbonCards => IsRunning && phase == Phase.Cards;
}
