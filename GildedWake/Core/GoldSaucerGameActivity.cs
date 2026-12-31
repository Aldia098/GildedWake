using Dalamud.Game.ClientState.Conditions;
using Saucy.Cactpot;
using Saucy.Framework;
using Saucy.KeyboundBrawler;
using Saucy.OtherGames;
using System;

namespace Saucy;

internal static class GoldSaucerGameActivity
{
    public static bool IsAnyGamePlaying(bool includeRescue = true)
    {
        if (ArrivalSession.Playing(ModuleNames.Mahjong) || ArrivalSession.Playing(ModuleNames.KeyboundBrawler) ||
            ArrivalSession.Playing(ModuleNames.TripleTriad) ||
            Array.Exists(GoldSaucerArcadeMachineHelper.All, IsArcadeMachineSessionActive) ||
            IsTriadSessionActive() ||
            IsMiniCactpotSessionActive() ||
            IsJumboCactpotSessionActive() ||
            IsAirForceSessionActive() ||
            IsBrawlerSessionActive() ||
            ChocoboRacing.ChocoboRacingSession.IsActive ||
            ChocoboBreeding.StableErrand.IsRunning ||
            Mahjong.MahjongSession.IsActive ||
            (includeRescue && RescueSession.Working) ||
            LeapSession.Working ||
            GoldSaucerGateRunner.IsAtGate ||
            TriadBattlehallCup.IsTalking ||
            TriadCardTour.IsAtHallDoor ||
            TriadCupPrize.IsRunning ||
            TriadSpareCards.IsRunning ||
            Verminion.VerminionRun.IsInMatch ||
            Verminion.VerminionRun.IsStartingStage ||
            IsGateAutoMovementActive())
        {
            return true;
        }

        return false;
    }

    private static bool IsArcadeMachineSessionActive(GoldSaucerArcadeMachine machine) =>
        GoldSaucerArcadeMachineHelper.IsEnabled(machine) &&
        (ArcadeMachineSession.IsInteractPending(machine) ||
         Svc.Condition[ConditionFlag.OccupiedInQuestEvent] ||
         GoldSaucerRewardHelper.IsVisible());

    private static bool IsTriadSessionActive() =>
        TriadRunSession.ModuleEnabled &&
        (TriadUiState.IsAutomationFlowActive() ||
         uiReaderGame.IsVisible ||
         TriadMapNavigation.IsNavigationActive ||
         TriadCardFarmSession.SessionActive);

    private static bool IsMiniCactpotSessionActive() =>
        C.IsModuleEnabled(ModuleNames.MiniCactpot) && CactpotSessionActivity.IsMiniActive;

    private static bool IsJumboCactpotSessionActive() =>
        C.IsModuleEnabled(ModuleNames.JumboCactpot) && CactpotSessionActivity.IsJumboActive;

    private static bool IsAirForceSessionActive() =>
        C.IsModuleEnabled(ModuleNames.AirForceOne) &&
        Svc.Condition[ConditionFlag.BoundByDuty95];

    internal static bool IsBrawlerSessionActive() =>
        C.IsModuleEnabled(ModuleNames.KeyboundBrawler) &&
        (KeyboundBrawlerAutomation.IsInActiveMinigame ||
         KeyboundBrawlerAutomation.KeyboundBrawlerAutoQueue && KeyboundBrawlerAutomation.IsAutoQueueFlowActive);

    private static bool IsGateAutoMovementActive()
    {
        if (GateDirector.IsInGate(Module.GateType.SliceIsRight) &&
            C.IsModuleEnabled(ModuleNames.SliceIsRight) &&
            GoldSaucerGateRunner.DodgeSlices)
        {
            return true;
        }

        if (GateDirector.IsInGate(Module.GateType.AnyWayTheWindBlows) &&
            C.IsModuleEnabled(ModuleNames.AnyWayTheWindBlows) &&
            GoldSaucerGateRunner.AvoidWind &&
            !AnyWayTheWindBlows.Stage.SafeSpot.On)
        {
            return true;
        }

        return false;
    }
}
