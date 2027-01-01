using Dalamud.Game.ClientState.Conditions;
using Saucy.Cactpot;
using Saucy.ChocoboRacing;
using Saucy.Framework;
using Saucy.Mahjong;
using SirenBox.LeapOfFaith;
using System;
using Gate = Saucy.Framework.Module.GateType;
using Source = Saucy.Stats.Source;

namespace Saucy;

public sealed partial class Saucy
{
    private readonly ActivityTracker activityTracker = new();
    private long nextWalletCheck;
    private bool reportedWalletError;

    private void TrackActivity()
    {
        var now = Environment.TickCount64;
        if (now < nextWalletCheck) return;
        nextWalletCheck = now + 80;
        try
        {
            if (!Svc.ClientState.IsLoggedIn)
            {
                activityTracker.Reset();
                return;
            }
            if (Svc.Condition[ConditionFlag.BetweenAreas] || Svc.Condition[ConditionFlag.BetweenAreas51])
            {
                activityTracker.BeginAreaChange(now);
                return;
            }
            if (!Svc.PlayerState.IsLoaded || Svc.PlayerState.ContentId == 0 || Svc.Objects.LocalPlayer == null) return;

            var active = CurrentActivity(out var round, out var otherGame);
            var receipt = activityTracker.Observe(Svc.PlayerState.ContentId, now,
                ChocoboRaceReader.GetMgp(), active, round, otherGame);
            if (receipt is { } entry)
            {
                C.UpdateStats(stats => stats.Activity(entry.Game, entry.Mgp, entry.Games));
                C.Save();
            }
            reportedWalletError = false;
        }
        catch (Exception ex)
        {
            activityTracker.Reset();
            nextWalletCheck = now + 5000;
            if (!reportedWalletError) Svc.Log.Warning(ex, "Could not update activity totals.");
            reportedWalletError = true;
        }
    }

    private static unsafe Source? CurrentActivity(out long round, out bool otherGame)
    {
        round = 0;
        var zone = Svc.ClientState.TerritoryType;
        otherGame = zone == 1335 || ChocoboRaceTrack.IsRaceTerritory(zone) ||
            TriadOpenTournament.IsInside || GoldSaucerGameActivity.IsBrawlerSessionActive();
        if (otherGame) return null;
        if (LeapSession.InCourse && CourseReader.IsLeapContent(CourseReader.ContentId))
            return Source.Leap;
        if (zone == MahjongSources.DutyTerritory) return Source.Mahjong;
        if (GateDirector.InSaucer)
        {
            if (GateDirector.IsPlayerOnStage() && GateDirector.TryGetDirector(out var director))
            {
                round = director->EndTimestamp;
                var game = (Gate)director->GateType;
                if (game == Gate.Cliffhanger) return Source.Rescue;
                if (game == Gate.AnyWayTheWindBlows) return Source.Wind;
                if (game == Gate.SliceIsRight) return Source.Slice;
            }

            if (CactpotDialogueHelper.IsMiniBoardVisible()) return Source.Mini;
            if (CactpotDialogueHelper.IsJumboInputVisible() || CactpotDialogueHelper.IsJumboRewardListVisible())
                return Source.Jumbo;
            var npc = Svc.Targets.SoftTarget?.BaseId ?? Svc.Targets.Target?.BaseId;
            if (npc == CactpotNpcs.MiniBrokerBaseId && CactpotDialogueHelper.HasNpcDialogueUi())
                return Source.Mini;
            if (npc is CactpotNpcs.JumboBrokerBaseId or CactpotNpcs.CashierBaseId && CactpotDialogueHelper.HasNpcDialogueUi())
                return Source.Jumbo;
        }
        if (TriadCupPrize.IsRunning && Svc.Targets.Target?.BaseId == TriadBattlehallCup.RecordkeeperBaseId)
            return Source.Cup;
        if (TriadSpareCards.SaleWindowVisible) return Source.Cards;
        if (TriadRunSession.ModuleEnabled && (TriadUiState.IsAutomationFlowActive() || uiReaderGame.IsVisible))
            return Source.Triad;
        foreach (var machine in GoldSaucerArcadeMachineHelper.All)
        {
            if (!GoldSaucerArcadeMachineHelper.IsEnabled(machine)) continue;
            if (!ArcadeMachineSession.IsInteractPending(machine) &&
                !(Svc.Condition[ConditionFlag.OccupiedInQuestEvent] &&
                  ObjectHelper.IsTargeting(GoldSaucerArcadeMachineHelper.GetScope(machine)))) continue;
            return machine switch
            {
                GoldSaucerArcadeMachine.Cuff => Source.Cuff,
                GoldSaucerArcadeMachine.Limb => Source.Limb,
                GoldSaucerArcadeMachine.Miner => Source.Miner,
                GoldSaucerArcadeMachine.Striker => Source.Striker,
                GoldSaucerArcadeMachine.Toss => Source.Toss,
                GoldSaucerArcadeMachine.Paw => Source.Paw,
                _ => null
            };
        }
        return null;
    }
}
