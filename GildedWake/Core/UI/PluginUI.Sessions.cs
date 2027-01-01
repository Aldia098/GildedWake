using Saucy.Arcade;
using Saucy.ChocoboRacing;
using Saucy.KeyboundBrawler;
using Saucy.Resources.Core;
using Saucy.Resources.Games;
using Saucy.Resources.Triad;
using System;
using System.Collections.Generic;

namespace Saucy;

public partial class PluginUI
{
    // Only activities with a real runtime switch are registered here. Navigation and
    // favourites use StarIndex, so opening a page can never execute a switch.
    private sealed record GameSwitch(Func<bool> IsOn, Action<bool> Set);

    private static readonly Dictionary<NavItem, GameSwitch> Sessions = new()
    {
        [NavItem.OutOnALimb] = new(() => C.IsModuleEnabled(ModuleNames.OutOnALimb), on => P.LimbManager.SetEnabled(on)),
        [NavItem.FinerMiner] = new(() => C.IsModuleEnabled(ModuleNames.FinerMiner), on => P.MinerManager.SetEnabled(on)),
        [NavItem.CuffACur] = ArcadeSwitch(GoldSaucerArcadeMachine.Cuff),
        [NavItem.CrystalTowerStriker] = ArcadeSwitch(GoldSaucerArcadeMachine.Striker),
        [NavItem.MonsterToss] = ArcadeSwitch(GoldSaucerArcadeMachine.Toss),
        [NavItem.MooglesPaw] = ArcadeSwitch(GoldSaucerArcadeMachine.Paw),
        [NavItem.GateRunner] = RunSwitch(() => GoldSaucerGateRunner.IsRunning && !GoldSaucerGateRunner.PlaysTournamentsOnly,
            () => GoldSaucerGateRunner.Start(), GoldSaucerGateRunner.Stop),
        [NavItem.SliceIsRight] = ModuleSwitch(ModuleNames.SliceIsRight),
        [NavItem.AnyWayTheWindBlows] = ModuleSwitch(ModuleNames.AnyWayTheWindBlows),
        [NavItem.AirForceOne] = ModuleSwitch(ModuleNames.AirForceOne),
        [NavItem.LeapOfFaith] = RunSwitch(() => LeapSession.Active, () => LeapSession.StartOne(), () => LeapSession.Stop()),
        [NavItem.Cliffhanger] = RunSwitch(() => RescueSession.Active, () => RescueSession.StartOne(), () => RescueSession.Stop()),
        [NavItem.TripleTriad] = new(() => TriadRunSession.ModuleEnabled, TriadRunSession.SetEnabled),
        [NavItem.KeyboundBrawler] = new(() => C.IsModuleEnabled(ModuleNames.KeyboundBrawler), on =>
        {
            if (on)
            {
                ChocoboRacingSession.StopForConflict(ModuleDisplayNames.KeyboundBrawler);
                Mahjong.MahjongSession.StopForConflict(ModuleDisplayNames.KeyboundBrawler);
            }
            C.SetModuleEnabled(ModuleNames.KeyboundBrawler, on);
            C.Save();
        }),
        [NavItem.ChocoboRacing] = new(() => ChocoboRacingSession.IsEnabled, ChocoboRacingSession.SetEnabled),
        [NavItem.Mahjong] = new(() => Mahjong.MahjongSession.IsEnabled, Mahjong.MahjongSession.SetEnabled),
        [NavItem.MiniCactpot] = ModuleSwitch(ModuleNames.MiniCactpot),
        [NavItem.JumboCactpot] = ModuleSwitch(ModuleNames.JumboCactpot),
        [NavItem.CardTour] = RunSwitch(() => TriadCardTour.IsRunning, TriadCardTour.Start, TriadCardTour.Stop),
        [NavItem.OpenTournament] = RunSwitch(() => GoldSaucerGateRunner.PlaysTournamentsOnly,
            () => GoldSaucerGateRunner.Start(onlyTournaments: true), GoldSaucerGateRunner.Stop),
        [NavItem.BattlehallCup] = RunSwitch(() => TriadBattlehallCup.IsRunning, TriadBattlehallCup.Start, TriadBattlehallCup.Stop)
    };

    private static GameSwitch RunSwitch(Func<bool> isRunning, Action start, Action stop) =>
        new(isRunning, on => (on ? start : stop)());

    private static GameSwitch ArcadeSwitch(GoldSaucerArcadeMachine machine) =>
        new(() => GoldSaucerArcadeMachineHelper.IsEnabled(machine), on => ArcadePlayer.Find(machine)!.SetEnabled(on));

    private static GameSwitch ModuleSwitch(string moduleName) =>
        new(() => C.EnabledModules.Contains(moduleName), on =>
        {
            C.SetModuleEnabled(moduleName, on);
            C.Save();
        });

    private static bool IsArmed(NavItem item) => ArrivalKey(item) is { } site && ArrivalSession.Armed(site);

    private static bool StarEnabled(NavItem item) =>
        item == NavItem.ChocoboBreeding ? ChocoboBreeding.BreedingRun.IsRunning :
        Sessions.TryGetValue(item, out var session) && session.IsOn() || IsArmed(item);

    private static bool HasActiveSession()
    {
        if (ChocoboBreeding.BreedingRun.IsRunning) return true;
        foreach (var (item, session) in Sessions)
        {
            if (ArrivalKey(item) is { } key)
            {
                if (ArrivalRules.Listener(key))
                {
                    if (ArrivalSession.Armed(key) && ArrivalSession.Playing(key)) return true;
                    continue;
                }
                if (ArrivalSession.Playing(key)) return true;
            }
            if (session.IsOn()) return true;
        }
        return false;
    }

    private static (string Text, float Done)? RunProgress(NavItem item)
    {
        return item switch
        {
            NavItem.OutOnALimb => Machine(GoldSaucerArcadeMachine.Limb),
            NavItem.FinerMiner => Machine(GoldSaucerArcadeMachine.Miner),
            NavItem.CuffACur => Machine(GoldSaucerArcadeMachine.Cuff),
            NavItem.CrystalTowerStriker => Machine(GoldSaucerArcadeMachine.Striker),
            NavItem.MonsterToss => Machine(GoldSaucerArcadeMachine.Toss),
            NavItem.MooglesPaw => Machine(GoldSaucerArcadeMachine.Paw),
            NavItem.TripleTriad when TriadRunSession.PlayXTimes => Left(
                C.TriadWinsOnly ? GamesStrings.WinsLeftThisSessionX : TriadStrings.MatchesLeftThisSessionX,
                TriadRunSession.NumberOfTimes, TriadRunSession.SessionInitialPlayCount),
            NavItem.KeyboundBrawler when C.KeyboundBrawlerPlayXTimes => Left(
                TriadStrings.MatchesLeftThisSessionX, KeyboundBrawlerAutomation.RemainingMatches, C.KeyboundBrawlerMatchCount),
            NavItem.ChocoboRacing when C.ChocoboRacing.RankGoal == 0 && !C.ChocoboRacing.StopAtRank40 => Left(
                C.ChocoboRacing.WinsOnly ? GamesStrings.WinsLeftThisSessionX : GamesStrings.RacesLeftThisSessionX,
                ChocoboRacingSession.RemainingRaces, C.ChocoboRacing.RaceCount),
            NavItem.Mahjong when MahjongCfg.StopByTime => Left(
                GamesStrings.MinutesLeftThisSessionX, Mahjong.MahjongSession.MinutesLeft, MahjongCfg.MinutesToPlay),
            NavItem.Mahjong => Left(
                MahjongCfg.WinsOnly ? GamesStrings.WinsLeftThisSessionX : GamesStrings.MatchesLeftThisSessionX,
                Mahjong.MahjongSession.RemainingMatches, MahjongCfg.MatchCount),
            _ => null
        };

        static (string, float)? Machine(GoldSaucerArcadeMachine machine) =>
            GoldSaucerArcadeRunSession.PlayXTimes(machine)
                ? Left(TriadStrings.MatchesLeftThisSessionX, GoldSaucerArcadeRunSession.GetRemaining(machine),
                    GoldSaucerArcadeRunSession.GetSettings(machine).MatchCount)
                : null;

        static (string, float)? Left(string text, int left, int total) =>
            (Loc.Format(text, Math.Max(0, left)), Math.Clamp(1f - left / (float)Math.Max(1, total), 0f, 1f));
    }

    private static string FormatStatus(BannerInfo info) =>
        info.ModuleStatus == ModuleDisplayNames.Idle
            ? Loc.T(ModuleDisplayNames.Idle)
            : Loc.Format(CoreStrings.EnabledX, Loc.T(info.ModuleStatus));
}
