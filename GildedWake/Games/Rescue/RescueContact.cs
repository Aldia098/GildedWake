// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;
using Saucy.Framework;
using Saucy.IPC;

namespace Saucy;

// This object only owns an approach it issued and the dialogue of its own interaction target.
internal sealed unsafe class RescueContact
{
    private Task? walking;
    private long nextWalk, nextClick, spoke, nextReply, atDesk;
    private int attempts;
    private ulong npc;
    private long acceptedAt;
    private bool manuallyApproach;

    internal bool EntryTimedOut(long tick) => acceptedAt > 0 && tick - acceptedAt >= 20000;

    internal bool OwnDialogue(long tick) =>
        RescueFlow.OwnsTalk(npc, Svc.Targets.Target?.GameObjectId ?? 0, tick - spoke,
            Svc.Condition[ConditionFlag.OccupiedInQuestEvent] || Svc.Condition[ConditionFlag.OccupiedInEvent]);

    internal void ReleasePath()
    {
        if (walking is not { } task) return;
        walking = null;
        if (task.IsFaulted) _ = task.Exception;
        if (!task.IsCompleted) MappingTheRealm.Stop();
    }

    internal void Reset()
    {
        ReleasePath();
        nextWalk = nextClick = nextReply = spoke = atDesk = 0;
        attempts = 0;
        npc = 0;
        manuallyApproach = false;
        acceptedAt = 0;
    }

    internal bool Reply(RescueFlow session, long now, long tick, bool finishOnly)
    {
        if (!OwnDialogue(tick)) return false;
        bool final = session.ChickRequests > 0;
        // An occupied frame can precede a rejected interaction. Only a real
        // dialogue with our selected chick rules out another approach.
        if (final && TalkHelper.IsVisible()) session.SawChickDialogue();
        if (tick < nextReply) return true;
        if (SelectYesnoHelper.TryGetVisible(out var ask))
        {
            if (!final && SelectYesnoHelper.HasYesnoButtons(ask) &&
                !SelectYesnoHelper.IsBlockedSystemPrompt(ask) &&
                Challenge(session, SelectYesnoHelper.GetPromptText(ask), now, finishOnly, out var retry, out _) &&
                SelectYesnoHelper.PressYes(ask))
                Confirm(session, retry, tick);
        }
        else if (SelectStringHelper.TryGetVisibleSelectString(out var menu))
        {
            // Some client versions present the two replies as a list. Verify both the
            // question and the labels from GoldSaucerTalk, independent of their order.
            if (final || !SelectStringHelper.TryGetArcadeMenuEntryCount(menu, out var count) || count != 2) return true;
            var window = &menu->AtkUnitBase;
            for (int i = 0; i < window->AtkValuesCount; ++i)
            {
                var value = window->AtkValues[i];
                if (value.Type is not (AtkValueType.String or AtkValueType.ManagedString or AtkValueType.ConstString)) continue;
                if (!Challenge(session, value.GetValueAsString(), now, finishOnly, out var retry, out var question)) continue;
                if (SelectStringHelper.HasEntry(menu, question.ChoicesText[1]) &&
                    SelectStringHelper.TrySelectEntryByText(menu, question.ChoicesText[0])) Confirm(session, retry, tick);
                break;
            }
        }
        else if (TalkHelper.TryAdvance("Saucy.Rescue.Talk")) nextReply = tick + 400;
        return true;
    }

    private static bool Challenge(RescueFlow session, string prompt, long now, bool finishOnly,
        out bool retry, out GoldSaucerTalk question)
    {
        var sheet = Svc.Data.GetExcelSheet<GoldSaucerTalk>();
        var rock = session.Site == RescueSite.Corel;
        var repeat = sheet.GetRow(rock ? 23u : 30u);
        retry = RescueFlow.ExactQuestion(prompt, repeat.Message.ToString());
        question = retry ? repeat : sheet.GetRow(rock ? 158u : 159u);
        return RescueFlow.ExactQuestion(prompt, question.Message.ToString()) &&
               session.CanAccept(now, retry, finishOnly, C.GoldSaucerGates.RescueRetry);
    }

    private void Confirm(RescueFlow session, bool retry, long tick)
    {
        session.Accepted(retry);
        acceptedAt = tick;
        nextReply = tick + 750;
    }

    internal string ApproachChick(RescueFlow flow, RescueClimb climb, Vector3 feet, IGameObject? chick, long tick)
    {
        if (!flow.CanAskChick || tick < nextClick) return "等待营救确认";
        bool retry = flow.ChickRequests > 0;
        if (retry && chick?.GameObjectId != npc) chick = null;
        if (!climb.ReadyForChick(feet, chick?.Position, chick != null && ObjectHelper.IsInInteractRange(chick), retry, tick))
            return climb.Message;
        if (chick != null && Interact(chick, "Saucy.Rescue.Chick", tick))
        {
            flow.AskedChick();
            Svc.Log.Information($"[小雏鸟] {flow.Site!.Key} 雏鸟交互第 {flow.ChickRequests} 次，距离 {Vector3.Distance(feet, chick.Position):F2} 码，脚下 {feet:F2}，雏鸟 {chick.Position:F2}");
            return "等待营救确认";
        }
        return "与迷路的雏鸟互动";
    }

    private bool Interact(IGameObject target, string key, long tick)
    {
        if (tick < nextClick || SelectYesnoHelper.IsVisible() || TalkHelper.IsVisible() ||
            !ObjectHelper.TryInteractWithObject(target, key)) return false;
        npc = target.GameObjectId;
        spoke = tick;
        nextClick = tick + 3200;
        return true;
    }

    internal string ApproachDesk(RescueFlow flow, Vector3 feet, long tick)
    {
        if (acceptedAt > 0) return "等待抵达起跳平台";
        var site = flow.Site!;
        var target = RescueWorld.Find(site, false);
        if (target != null && ObjectHelper.IsInInteractRange(target))
        {
            ReleasePath();
            Interact(target, "Saucy.Rescue.Join", tick);
            return "向报名员申请参加";
        }
        var goal = target?.Position ?? site.Desk;
        if (Vector3.Distance(feet, goal) <= (target == null ? 2.3f : 1.5f))
        {
            ReleasePath();
            if (atDesk == 0) atDesk = tick;
            return tick - atDesk < 6000 ? "等待报名员出现" : "未找到报名员，请手动报名";
        }
        if (walking != null && walking.IsCompleted)
        {
            if (walking.IsFaulted) _ = walking.Exception;
            if (walking.IsCanceled) manuallyApproach = true;
            walking = null;
            nextWalk = tick + 1200;
        }
        if (walking != null) return "前往报名员";
        if (!MappingTheRealm.Available || manuallyApproach || attempts >= 3) return "请走近报名员，到达后自动报名";
        if (tick >= nextWalk && !MappingTheRealm.IsPathing())
        {
            attempts++;
            walking = MappingTheRealm.MoveTo(goal);
            nextWalk = tick + 2500;
        }
        return "前往报名员";
    }
}
