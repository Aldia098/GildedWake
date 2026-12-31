// SPDX-License-Identifier: AGPL-3.0-or-later
// Bell interaction and Addon row references after PunishXIV/AutoRetainer. See NOTICE.md.
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.GameHelpers;
using ECommons.UIHelpers.AddonMasterImplementations;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Saucy.Framework;
using System;
using System.Collections.Generic;
using static ECommons.GenericHelpers;
using GameClock = FFXIVClientStructs.FFXIV.Client.System.Framework.Framework;
using Addon = Lumina.Excel.Sheets.Addon;
using RetainerTask = Lumina.Excel.Sheets.RetainerTask;

namespace Saucy;

internal static unsafe class AutoRetainerPause
{
    private const uint SummoningBellBaseId = 196630;
    public static readonly uint[] CityBellBaseIds = [2000401, 2000441];
    private const float BellInteractRange = 6f;
    private const uint VentureCurrency = 21072;
    private const uint ReportRow = 2385;
    private const uint QuitRow = 2383;

    private enum Stage { None, Approach, List, Report, Result, Ask, Verify, Dismiss, Exit, Manual }
    private static Stage current;
    private static readonly HashSet<ulong> handled = [];
    private static VentureTicket ticket;
    private static ulong owner;
    private static long nextAction, deadline, refreshAfter;
    private static int cost;

    public static bool IsHandling => current != Stage.None;
    public static bool IsBlocking => IsHandling || RetainerBellTrip.IsActive;
    public static bool WaitingForPlayer => current == Stage.Manual;
    private static bool AtBell => Svc.Condition[ConditionFlag.OccupiedSummoningBell];
    public static bool HasBellInRange() => FindNearbySummoningBell() != null;

    // Called by enabled tour/arcade settings only. Character data, never an external plugin's saved list.
    internal static bool HasCompletedVenture()
    {
        if (!Svc.ClientState.IsLoggedIn || Svc.Objects.LocalPlayer == null || AtBell ||
            Svc.Condition[ConditionFlag.BetweenAreas] || Svc.Condition[ConditionFlag.BetweenAreas51]) return false;
        var manager = RetainerManager.Instance();
        if (manager == null) return false;
        if (!manager->IsReady)
        {
            var now = Environment.TickCount64;
            if (now >= refreshAfter && Player.Interactable)
            {
                refreshAfter = now + 120000;
                manager->RequestVenturesTimers(0);
            }
            return false;
        }
        var time = GameClock.GetServerTime();
        var character = Svc.PlayerState.ContentId;
        foreach (ref var r in manager->Retainers)
            if (r.Available && r.ClassJob != 0 &&
                new VentureTicket(character, r.RetainerId, r.VentureId, r.VentureComplete).IsReady(time)) return true;
        return false;
    }

    public static void BeginAtBell()
    {
        if (IsHandling || AtBell || !HasCompletedVenture()) return;
        owner = Svc.PlayerState.ContentId;
        handled.Clear();
        Advance(Stage.Approach);
    }

    private static void Advance(Stage step)
    {
        current = step;
        nextAction = Environment.TickCount64 + 450;
        deadline = nextAction + 16000;
    }

    public static void Stop()
    {
        // Stopping must never send a callback to a player-owned dialog.
        current = Stage.None;
        owner = 0;
        ticket = default;
        handled.Clear();
    }

    private static void HandOff(string reason)
    {
        current = Stage.Manual;
        Svc.Log.Warning($"[夜航/雇员] {reason}");
        Svc.Chat.PrintError($"金碟夜航　{reason} 请手动处理，退出传唤铃后继续。");
    }

    private static bool Visible(string name) =>
        TryGetAddonByName<AtkUnitBase>(name, out var addon) && addon->IsVisible;

    public static void Tick()
    {
        if (!IsHandling) return;
        if (!Svc.ClientState.IsLoggedIn || Svc.PlayerState.ContentId != owner ||
            Svc.Condition[ConditionFlag.BetweenAreas] || Svc.Condition[ConditionFlag.BetweenAreas51])
        {
            Stop();
            return;
        }

        if (WaitingForPlayer)
        {
            if (!AtBell && !Visible("SelectYesno") && !Visible("RetainerList") && !Visible("SelectString") &&
                !Visible("RetainerTaskAsk") && !Visible("RetainerTaskResult") && Player.Interactable) Stop();
            return;
        }

        var now = Environment.TickCount64;
        if (now < nextAction) return;
        nextAction = now + 120;
        try
        {
            if (now > deadline)
            {
                HandOff($"等待雇员界面超时（{current}）。");
                return;
            }
            if (Visible("SelectYesno") || Visible("RetainerSell") || Visible("RetainerTaskSupply") ||
                Visible("RetainerItemTransferList") || Visible("InputNumeric") || Visible("SelectIconString"))
            {
                HandOff("遇到预期外的对话，已暂停雇员探险。");
                return;
            }
            if (current == Stage.Approach)
            {
                if (AtBell || Visible("RetainerList") || Visible("SelectString"))
                {
                    HandOff("传唤铃已由其他操作打开。");
                    return;
                }
                if (FindNearbySummoningBell() is { } bell && ObjectHelper.TryInteractWithObject(bell, "GildedWake.Bell"))
                    Advance(Stage.List);
                return;
            }
            if (current == Stage.Exit)
            {
                if (AtBell || !Player.Interactable) return;
                Svc.Chat.Print($"金碟夜航　已收取并续派 {handled.Count} 名雇员。");
                Stop();
                return;
            }

            if (!AtBell) return;
            var manager = RetainerManager.Instance();
            if (manager == null || !manager->IsReady) return;
            if (current == Stage.List)
            {
                if (!TryGetAddonByName<AtkUnitBase>("RetainerList", out var list) || !list->IsVisible || !IsAddonReady(list) ||
                    Visible("SelectString") || Visible("RetainerTaskResult") || Visible("RetainerTaskAsk")) return;
                ChooseRetainer(manager, list);
                return;
            }

            var active = manager->GetActiveRetainer();
            if (active == null || active->RetainerId != ticket.Retainer) return;
            switch (current)
            {
                case Stage.Report:
                    if (active->VentureId != ticket.TaskId || active->VentureComplete != ticket.Due)
                    {
                        HandOff("雇员任务已改变。");
                        return;
                    }
                    if (Select(ReportRow)) Advance(Stage.Result);
                    break;
                case Stage.Result:
                    if (!TryGetAddonByName<AddonRetainerTaskResult>("RetainerTaskResult", out var result) ||
                        !result->IsVisible || !IsAddonReady(&result->AtkUnitBase) ||
                        result->ReassignButton == null || !result->ReassignButton->IsEnabled) return;
                    if (!CheckFunds()) return;
                    new AddonMaster.RetainerTaskResult(result).Reassign();
                    Advance(Stage.Ask);
                    break;
                case Stage.Ask:
                    if (!TryGetAddonByName<AddonRetainerTaskAsk>("RetainerTaskAsk", out var ask) ||
                        !ask->IsVisible || !IsAddonReady(&ask->AtkUnitBase) ||
                        ask->AssignButton == null || !ask->AssignButton->IsEnabled) return;
                    var agent = AgentRetainerTask.Instance();
                    if (agent == null || agent->RetainerTaskId == 0) return;
                    var bag = InventoryManager.Instance();
                    if (bag == null || !ticket.MayRepeat(Svc.PlayerState.ContentId, active->RetainerId, agent->RetainerTaskId,
                        bag->GetInventoryItemCount(VentureCurrency), cost))
                    {
                        HandOff("续派任务与原探险不符或探险币不足。");
                        return;
                    }
                    new AddonMaster.RetainerTaskAsk((nint)ask).Assign();
                    Advance(Stage.Verify);
                    break;
                case Stage.Verify:
                    if (!ticket.Renewed(active->RetainerId, active->VentureId, active->VentureComplete, GameClock.GetServerTime())) return;
                    handled.Add(ticket.Retainer);
                    Advance(Stage.Dismiss);
                    break;
                case Stage.Dismiss:
                    if (Select(QuitRow)) Advance(Stage.List);
                    break;
            }
        }
        catch (Exception ex)
        {
            Svc.Log.Error(ex, "[夜航] 雇员探险处理异常。");
            HandOff("雇员探险已暂停。");
        }
    }

    private static bool Select(uint row) =>
        SelectStringHelper.TryGetVisibleSelectString(out var menu) &&
        SelectStringHelper.TrySelectEntryByText(menu, Svc.Data.GetExcelSheet<Addon>().GetRow(row).Text);

    private static bool CheckFunds()
    {
        var bag = InventoryManager.Instance();
        if (bag == null) return false;
        if (bag->GetEmptySlotsInBag() < 2)
        {
            HandOff("请为雇员奖励预留至少两格背包空间。");
            return false;
        }
        if (cost <= 0 || bag->GetInventoryItemCount(VentureCurrency) < cost)
        {
            HandOff("探险币不足或无法确认费用。");
            return false;
        }
        return true;
    }

    private static void ChooseRetainer(RetainerManager* manager, AtkUnitBase* list)
    {
        var time = GameClock.GetServerTime();
        if (time <= 0) return;
        foreach (ref var r in manager->Retainers)
        {
            if (!r.Available || r.ClassJob == 0 || handled.Contains(r.RetainerId)) continue;
            ticket = new(owner, r.RetainerId, r.VentureId, r.VentureComplete);
            if (!ticket.IsReady(time)) continue;
            if (!Svc.Data.GetExcelSheet<RetainerTask>().TryGetRow(ticket.TaskId, out var task))
            {
                HandOff("无法识别当前雇员的探险任务。");
                return;
            }
            cost = task.VentureCost;
            if (!CheckFunds()) return;
            foreach (var row in new AddonMaster.RetainerList(list).Retainers)
            {
                if (string.IsNullOrEmpty(row.Name) || row.Name != r.NameString) continue;
                row.Select();
                Advance(Stage.Report);
                return;
            }
            return; // Wait for the list to populate rather than guessing a display order.
        }
        list->FireCallbackInt(-1);
        Advance(Stage.Exit);
    }

    private static IGameObject? FindNearbySummoningBell()
    {
        IGameObject? nearest = null;
        var best = BellInteractRange;
        foreach (var obj in Svc.Objects)
        {
            if (!obj.IsTargetable ||
                !(obj.ObjectKind == ObjectKind.HousingEventObject && obj.BaseId == SummoningBellBaseId ||
                  obj.ObjectKind == ObjectKind.EventObj && Array.IndexOf(CityBellBaseIds, obj.BaseId) >= 0)) continue;
            var distance = Player.DistanceTo(obj);
            if (distance > best) continue;
            nearest = obj;
            best = distance;
        }
        return nearest;
    }
}
