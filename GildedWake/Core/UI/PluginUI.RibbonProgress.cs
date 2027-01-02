// SPDX-License-Identifier: AGPL-3.0-or-later
using Dalamud.Game.ClientState.Conditions;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using Saucy.Arcade;
using Saucy.ChocoboBreeding;
using Saucy.Framework;
using Saucy.KeyboundBrawler;
using SirenBox.LeapOfFaith;
using System;
using System.Linq;
using Gate = Saucy.Framework.Module.GateType;

namespace Saucy;

public partial class PluginUI
{
    private static RibbonStatus WithMeter(RibbonStatus task, RibbonMeter? meter) =>
        meter is not { } m ? task : task with { Progress = m.Value, Readout = m.Label, MeterHint = m.Hint };

    private static RibbonMeter? ArcadeMeter(GoldSaucerArcadeMachine machine)
    {
        bool limited = GoldSaucerArcadeRunSession.PlayXTimes(machine);
        var limit = GoldSaucerArcadeRunSession.GetSettings(machine).MatchCount;
        var done = limited ? limit - GoldSaucerArcadeRunSession.GetRemaining(machine) : 0;
        RibbonMeter? stage = null;
        if (machine == GoldSaucerArcadeMachine.Limb && P.LimbManager.IsInActiveMinigame &&
            P.LimbManager.SwingsLeft is int swings)
            stage = RibbonMeter.Count(10 - swings, 10, "斧", "当前这轮已用斧数");
        else if (machine == GoldSaucerArcadeMachine.Miner && P.MinerManager.IsInActiveMinigame &&
            P.MinerManager.SwingProgress is { } picks)
            stage = RibbonMeter.Count(picks.Done, picks.Total, "镐", "本轮已用采掘次数");
        else if (ArcadePlayer.Find(machine) is { IsInActiveMinigame: true, RibbonStage: > 0 } game)
        {
            bool claw = machine == GoldSaucerArcadeMachine.Paw;
            string phase = claw ? game.RibbonStage switch { 1 => "横移", 2 => "纵移", _ => "抓取" }
                : game.RibbonStage == 1 ? "瞄准" : "出手";
            stage = new RibbonMeter(game.RibbonStage / (claw ? 4f : 3f), phase, "本局操作阶段，结算后计入局数");
        }
        if (!limited) return stage;
        return RibbonMeter.Count(done, limit, "局", "已完成局数和当前操作阶段", stage?.Value ?? 0);
    }

    private static RibbonMeter? SessionMeter(NavItem item)
    {
        switch (item)
        {
            case NavItem.OutOnALimb: return ArcadeMeter(GoldSaucerArcadeMachine.Limb);
            case NavItem.FinerMiner: return ArcadeMeter(GoldSaucerArcadeMachine.Miner);
            case NavItem.CuffACur: return ArcadeMeter(GoldSaucerArcadeMachine.Cuff);
            case NavItem.CrystalTowerStriker: return ArcadeMeter(GoldSaucerArcadeMachine.Striker);
            case NavItem.MonsterToss: return ArcadeMeter(GoldSaucerArcadeMachine.Toss);
            case NavItem.MooglesPaw: return ArcadeMeter(GoldSaucerArcadeMachine.Paw);
            case NavItem.MiniCactpot:
                return RibbonMeter.Ticket(MiniCactpot.MiniCactpot.Completed, C.ScratchAllTickets ? 3 : 1,
                    MiniCactpot.MiniCactpot.Revealed);
            case NavItem.JumboCactpot:
                return RibbonMeter.Count(JumboCactpot.JumboCactpot.Submitted, C.JumboCactpot.Limit, "张", "已提交的选号张数");
            case NavItem.CardTour when TriadCardTour.IsRunning:
                var visit = TriadCardTour.RoundProgress;
                return RibbonMeter.Count(visit.Done, visit.Total, "人", "本轮已走完的对手数");
            case NavItem.BattlehallCup when TriadBattlehallCup.RoundProgress is { } games:
                return RibbonMeter.Count(games.Done, games.Total, "局", "本次大赛已完成的对局");
            case NavItem.Mahjong when MahjongCfg.StopByTime && Mahjong.MahjongSession.IsEnabled:
                return RibbonMeter.Countdown(Mahjong.MahjongSession.SecondsLeft, MahjongCfg.MinutesToPlay * 60d, "剩余", "本轮已用时间");
            case NavItem.ChocoboBreeding when GoalRun.Active:
                if (GoalRun.Leveling)
                {
                    if (GoalRun.Current?.Step?.Training != null)
                        return RibbonMeter.Count(GoalRun.SessionsDone, GoalRun.PlannedSessions, "次", "本轮已完成的训练次数");
                    return RibbonMeter.Count(RaceChocobo.Progress.Rank, ChocoboBreedingPlan.MaxRank, "级", "当前赛鸟等级");
                }
                return RibbonMeter.Count(GoalRun.CoverLimit - GoalRun.CoversLeft, GoalRun.CoverLimit, "胎", "本轮已配种次数和上限");
            case NavItem.ChocoboBreeding when BreedingRun.IsRunning:
                return RibbonMeter.Count(RaceChocobo.ReadAdult()?.Stock.Pedigree ?? 0, ChocoboBreedingPlan.MaxPedigree, "代", "当前血统与目标血统");
            case NavItem.GateRunner:
                const int interval = GoldSaucerGateTimeline.SlotSeconds;
                return RibbonMeter.Countdown(interval - GoldSaucerGateTimeline.Now % interval, interval, "下场", "距下一场机遇任务的时间，包含未勾选的场次");
            case NavItem.SliceIsRight: return StageTime(Gate.SliceIsRight);
            case NavItem.AnyWayTheWindBlows: return StageTime(Gate.AnyWayTheWindBlows);
            case NavItem.AirForceOne when Svc.ClientState.TerritoryType == 1335:
                return DutyTime();
            case NavItem.KeyboundBrawler when KeyboundBrawlerAutomation.IsInActiveMinigame:
                return DutyTime() ?? (KeyboundBrawlerAutomation.WordProgress is { } word ? new RibbonMeter(word, "输入中", "当前词条的输入进度") : null);
        }
        return null;
    }

    private static unsafe RibbonMeter? StageTime(Gate gate)
    {
        if (!GateDirector.IsInGate(gate) || !GateDirector.TryGetDirector(out var d)) return null;
        long now = GoldSaucerGateTimeline.Now;
        const int interval = GoldSaucerGateTimeline.SlotSeconds;
        if (RibbonMeter.Timeline(now, d->DirectorStartTimestamp, d->DirectorEndTimestamp,
            interval, "剩余", "当前机遇任务的计时进度") is { } live) return live;
        // Some clients only expose the entry cutoff. Reuse the same schedule
        // as the timetable, mark this as an estimate, and never time a different gate.
        var predicted = GoldSaucerGateTimeline.Predict(now / interval * interval);
        if (predicted.Type != gate || predicted.InProgressSeconds <= 0) return null;
        long end = predicted.Slot + predicted.EntrySeconds + predicted.InProgressSeconds;
        return RibbonMeter.Timeline(now, predicted.Slot, end, interval, "约剩", "按时间表估算，包含入场时间");
    }

    private static unsafe RibbonMeter? DutyTime()
    {
        if (Svc.Condition[ConditionFlag.BetweenAreas] || Svc.Condition[ConditionFlag.BetweenAreas51]) return null;
        var game = EventFramework.Instance();
        if (game == null || CourseReader.HasStaleDirectors) return null;
        var director = game->DirectorModule.ActiveContentDirector;
        if (director == null) return null;
        long start = director->DirectorStartTimestamp, end = director->DirectorEndTimestamp;
        double remaining = director->ContentTimeLeft;
        // Some instance directors publish a remaining-time counter without a start timestamp.
        double duration = start > 0 && end - start is > 0 and <= 3600 ? end - start :
            remaining is > 0 and <= 3600 ? director->GetContentTimeMax() : 0;
        return RibbonMeter.Duty(GoldSaucerGateTimeline.Now, start, end, remaining, duration);
    }

    private static RibbonMeter? BoardMeter(NavItem item)
    {
        if (item is not (NavItem.TripleTriad or NavItem.CardTour or NavItem.OpenTournament or NavItem.BattlehallCup) ||
            uiReaderGame?.currentState?.board is not { Length: 9 } board) return null;
        return RibbonMeter.Count(board.Count(card => card.isPresent), 9, "格", "当前对局已落下的牌");
    }
}
