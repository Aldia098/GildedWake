// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Saucy.Arcade;
using Saucy.Framework;
using static ECommons.GenericHelpers;
using Machine = Saucy.GoldSaucerArcadeMachine;

namespace Saucy;

internal static partial class ArrivalSession
{
    internal static string? MachineName { get; private set; }
    private static Machine currentMachine;
    private static bool boardOpened;
    private static long lastSeen;

    private static bool HasNormalMachine()
    {
        foreach (var m in GoldSaucerArcadeMachineHelper.All)
            if (C.EnabledModules.Contains(GoldSaucerArcadeMachineHelper.GetModuleName(m))) return true;
        return false;
    }

    private static bool Targets(Machine machine)
    {
        uint[] ids = machine switch
        {
            Machine.Limb => ArcadeMachineBaseIds.Limb,
            Machine.Miner => ArcadeMachineBaseIds.Miner,
            Machine.Cuff => ArcadeMachineBaseIds.Cuff,
            Machine.Striker => ArcadeMachineBaseIds.CrystalTowerStriker,
            Machine.Toss => ArcadeMachineBaseIds.MonsterToss,
            Machine.Paw => ArcadeMachineBaseIds.MooglesPaw,
            _ => []
        };
        var target = Svc.Targets.SoftTarget ?? Svc.Targets.Target;
        return target != null && Array.IndexOf(ids, target.BaseId) >= 0;
    }

    private static unsafe bool HasWindow(string name) =>
        TryGetAddonByName<AtkUnitBase>(name, out var addon) && IsAddonReady(addon) && addon->IsVisible;

    private static bool Here(Machine machine, out bool board)
    {
        bool unique = machine switch
        {
            Machine.Limb => HasWindow("MiniGameBotanist"),
            Machine.Miner => HasWindow(FinerMiner.FinerMinerInfo.AddonName),
            _ => ArcadePlayer.Find(machine)?.IsInActiveMinigame == true
        };
        bool shared = machine is Machine.Limb or Machine.Miner && HasWindow("MiniGameAimg");
        bool menu = !unique && !shared && Targets(machine) &&
                    ArcadeMachineGate.HasVisibleArcadeStartMenu() && ArcadeMachineGate.IsUsingMachine();
        if (shared && !unique && HasWindow(machine == Machine.Limb ? FinerMiner.FinerMinerInfo.AddonName : "MiniGameBotanist"))
        {
            board = false;
            return false;
        }
        board = unique || shared;
        bool claimed = MachineName != null && machine == currentMachine;
        bool sameTarget = menu || shared && (Targets(machine) ||
            claimed && Svc.Targets.SoftTarget == null && Svc.Targets.Target == null);
        return ArrivalRules.MatchesMachine(unique, shared, menu, sameTarget,
            claimed && boardOpened);
    }

    private static void CheckMachine()
    {
        long now = Environment.TickCount64;
        if (MachineName != null)
        {
            if (!Armed(MachineName)) { EndMachine(); return; }
            if (Here(currentMachine, out var board))
            {
                boardOpened |= board;
                lastSeen = now;
            }
            // Retain the same owner across short addon transitions and result callbacks.
            // PlayMachine never dispatches a frame with no matching UI.
            else if (GoldSaucerRewardHelper.IsVisible() ||
                     boardOpened && Targets(currentMachine) && ArcadeMachineGate.HasVisibleArcadeStartMenu())
                lastSeen = now;
            else if (now - lastSeen > 1200) EndMachine();
            return;
        }

        foreach (var machine in GoldSaucerArcadeMachineHelper.All)
        {
            var name = GoldSaucerArcadeMachineHelper.GetModuleName(machine);
            if (!Armed(name) || !Here(machine, out var board)) continue;
            currentMachine = machine;
            MachineName = name;
            boardOpened = board;
            lastSeen = now;
            RefreshModules();
            return;
        }
    }

    internal static unsafe void PlayMachine()
    {
        var machine = currentMachine;
        if (MachineName == null || !Armed(MachineName) || OtherRun || !Here(machine, out var board)) return;
        if (!board)
        {
            // A game choice dialog never invokes an ordinary auto-start or an object search.
            ArcadeMachineGate.TryConfirmStartMenu(machine, "Saucy.Arrival." + MachineName);
            return;
        }
        ArcadeMachineSession.MarkPlayingFinalRound(machine);
        if (machine == Machine.Limb) P.LimbManager.RunModule();
        else if (machine == Machine.Miner) P.MinerManager.RunModule();
        else ArcadePlayer.Find(machine)?.RunModule();
    }

    private static void EndMachine()
    {
        if (MachineName == null) return;
        MachineName = null;
        boardOpened = false;
        lastSeen = 0;
        RefreshModules();
    }
}
