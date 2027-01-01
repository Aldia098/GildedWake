// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using System.Linq;
using Dalamud.Game.ClientState.Conditions;
using Saucy.Framework;
using Saucy.IPC;

namespace Saucy;

internal static class RescueSession
{
    private static RescueFlow? flow;
    private static RescueClimb? climb;
    private static readonly RescueContact Contact = new();
    private static long loadingSince, entryTick, summitSince, nextLanding;
    private static bool onPlatform;

    private static int heldPose;
    internal static bool Manual => flow?.Manual == true;
    internal static bool Active => flow != null;
    internal static bool Working => flow?.Site != null;
    internal static bool OnTour => flow?.OnTour == true;
    internal static string Message { get; private set; } = "";
    internal static int Picture => flow == null ? -1 : Manual ? heldPose : flow.Confirmed ? 22 : summitSince != 0 ? 21 :
        climb?.WaitingForBlast == true ? 7 : Jumps <= 0 ? 0 :
        Landed * 2 < Jumps ? Landed * 11 / Jumps : Math.Clamp(Landed * 20 / Jumps + 1, 11, 21);
    internal static bool East => flow?.Site == RescueSite.Colossus;
    internal static string? Place => flow?.Site?.Name;
    internal static long End => flow?.End ?? 0;
    internal static int Retries => flow?.Retries ?? 0;
    internal static int Jumps => climb?.Jumps ?? 0;
    internal static int Landed => climb?.Landed ?? 0;

    internal static void Resume()
    {
        if (flow?.Resume(Svc.PlayerState.ContentId, GoldSaucerGateTimeline.Now, RescueWorld.Read()) != true) return;
        onPlatform = false;
        entryTick = Environment.TickCount64;
        nextLanding = entryTick + 350;
        Message = "从当前位置重新规划";
    }

    internal static void TakeOver() => TakeOver(false);

    private static void TakeOver(bool thisClimb)
    {
        if (flow is not { CanTakeOver: true }) return;
        heldPose = Picture;
        flow.TakeOver(thisClimb);
        Svc.Log.Information($"[小雏鸟] {flow.Site?.Key} {(thisClimb ? "方向输入接手本轮" : "手动接管")}，重试 {flow.Retries} 次");
        EndClimb();
        Contact.Reset();
        summitSince = 0;
        Message = "已交还控制，可从当前位置继续营救";
    }

    internal static bool CanTakeOver => climb != null && flow?.CanTakeOver == true;

    internal static void StartOne()
    {
        if (Active) return;
        if (GoldSaucerGateRunner.IsRunning) { Message = "巡回正在运行，请到「巡回安排」勾选小雏鸟的营救者。"; return; }
        Begin(false, long.MaxValue);
    }

    internal static bool StartTour(long latest) => !Active && C.GoldSaucerGates.RescueOnTour && Begin(true, latest);

    internal static bool StartHere() =>
        !Active && !GoldSaucerGateRunner.IsRunning && Begin(false, long.MaxValue, hereOnly: true);

    private static bool Begin(bool tour, long latest, bool hereOnly = false)
    {
        if (!GateDirector.InSaucer || !Svc.ClientState.IsLoggedIn || Svc.PlayerState.ContentId == 0)
        {
            Message = "请先前往金碟游乐场主区。";
            return false;
        }
        if (LeapSession.Active || LeapSession.OtherActivity(tour))
        {
            Message = "请先结束其他自动任务。";
            return false;
        }
        flow = new RescueFlow(Svc.PlayerState.ContentId, tour, latest, hereOnly);
        Message = "等待小雏鸟的营救者开放";
        loadingSince = entryTick = summitSince = nextLanding = 0;
        onPlatform = false;
        return true;
    }

    internal static void Tick()
    {
        if (flow == null) return;
        try { Update(flow); }
        catch (Exception e)
        {
            Svc.Log.Error(e, "[小雏鸟] 营救中断");
            Stop("营救中断，已交还控制。");
        }
    }

    private static void Update(RescueFlow session)
    {
        long now = GoldSaucerGateTimeline.Now, tick = Environment.TickCount64;
        var id = Svc.ClientState.IsLoggedIn ? Svc.PlayerState.ContentId : 0;
        var player = Svc.Objects.LocalPlayer;
        var loading = player == null || Svc.Condition[ConditionFlag.BetweenAreas] || Svc.Condition[ConditionFlag.BetweenAreas51];
        var live = loading ? default : RescueWorld.Read();
        var moving = !loading && (climb != null || session.ManualAttempt) && MappingTheRealm.MovementHeld;
        if (climb != null && (climb.Manual || moving)) TakeOver(true);
        var conflict = !loading && (LeapSession.Active || LeapSession.OtherActivity(session.OnTour));
        bool stopAfter = session.OnTour && (GoldSaucerGateRunner.StopAfterCurrent || !C.GoldSaucerGates.RescueOnTour);
        var release = conflict || session.OnTour && !GoldSaucerGateRunner.IsRunning;
        var air = Svc.Condition[ConditionFlag.Jumping] || Svc.Condition[ConditionFlag.Jumping61];
        var pos = player?.Position ?? default;
        var site = session.Site ?? live.Site;
        var outside = site != null && !site.NearCourse(pos);
        var off = outside && (!session.Entered || !air && (onPlatform || entryTick > 0 && tick - entryTick >= 8000));
        var step = session.Decide(id, Svc.ClientState.TerritoryType, now, live, loading, release, stopAfter,
            C.GoldSaucerGates.RescueRetry, off, !loading && Contact.OwnDialogue(tick), moving);

        if (step != RescueStep.Hold) loadingSince = 0;
        switch (step)
        {
            case RescueStep.Wait: return;
            case RescueStep.Manual:
                Message = session.ManualAttempt && C.GoldSaucerGates.RescueRetry && !stopAfter &&
                    session.Retries < RescueFlow.RetryLimit && session.End - now > RescueFlow.Margin
                    ? "本轮手动，失足落地并松开方向键后会重报" : "已交还控制，可从当前位置继续营救";
                return;
            case RescueStep.Hold:
                Contact.ReleasePath();
                climb?.Release();
                if (loadingSince == 0) loadingSince = tick;
                if (tick - loadingSince > 20000) Stop("等待场地超时，已交还控制。");
                else if (!session.Manual && !loading && Contact.Reply(session, now, tick, stopAfter))
                    Message = session.Confirmed ? "已救下小雏鸟，正在结束对话" : "等待营救结果";
                else Message = "等待场地确认";
                return;
            case RescueStep.Retry:
                Contact.Reset();
                EndClimb();
                entryTick = summitSince = nextLanding = 0;
                onPlatform = false;
                Message = $"失足，返回报名员 · 重试 {session.Retries}/{RescueFlow.RetryLimit}";
                Svc.Log.Information($"[小雏鸟] {session.Site?.Key} {Message}，落地 {pos:F2}，报名标记 {live.Joined}");
                return;
            case RescueStep.Succeeded:
                Stop($"已救下小雏鸟 · {session.Site!.Name} · 重试 {session.Retries} 次");
                return;
            case RescueStep.Lost: Stop("已离开平台，本场不再重报。"); return;
            case RescueStep.Expired: Stop("报名已截止或本场已结束。"); return;
            case RescueStep.Unconfirmed: Stop("本场已结束，未收到营救确认。"); return;
            case RescueStep.Interrupted: Stop("场次发生变化，已交还控制。"); return;
            case RescueStep.Cancel: Stop("营救已停止。"); return;
        }

        if (step == RescueStep.Approach && Contact.EntryTimedOut(tick))
        {
            Stop("等待报名确认超时，已交还控制。");
            return;
        }
        if (Contact.Reply(session, now, tick, stopAfter))
        {
            climb?.Release();
            Message = session.ChickRequests > 0 ? "与雏鸟互动，等待确认" : "正在确认报名";
            return;
        }
        if (Svc.Condition.Any(ConditionFlag.OccupiedInQuestEvent, ConditionFlag.OccupiedInEvent,
            ConditionFlag.OccupiedInCutSceneEvent, ConditionFlag.Occupied33, ConditionFlag.OccupiedSummoningBell,
            ConditionFlag.PlayingMiniGame, ConditionFlag.Casting, ConditionFlag.BoundByDuty,
            ConditionFlag.InDutyQueue, ConditionFlag.WaitingForDuty, ConditionFlag.TradeOpen) ||
            SelectYesnoHelper.IsVisible() || TalkHelper.IsVisible() || SelectStringHelper.IsNpcListMenuVisible())
        {
            Contact.ReleasePath();
            climb?.Release();
            Message = "等待当前操作结束";
            return;
        }
        if (step == RescueStep.Approach)
        {
            if (!air) Message = Contact.ApproachDesk(session, pos, tick);
            return;
        }
        Contact.ReleasePath();
        if (entryTick == 0) { entryTick = tick; nextLanding = tick + 450; }
        if (!onPlatform && (air || outside || tick < nextLanding))
        {
            Message = "等待抵达起跳平台";
            return;
        }
        onPlatform = true;
        var course = session.Site!;
        bool onSummit = !air && course.OnSummit(pos);
        var chick = onSummit && session.CanAskChick ? RescueWorld.Find(course, true) : null;
        if (onSummit && (summitSince != 0 || course.AtFinalWalk(pos, chick?.Position)))
        {
            climb ??= new RescueClimb(course);
            if (summitSince == 0)
            {
                climb.Release(landedAtSummit: true);
                summitSince = tick;
            }
            if (tick - summitSince >= 23000)
            {
                Stop("已到顶，未收到营救确认，请检查雏鸟。");
                return;
            }
            Message = Contact.ApproachChick(session, climb, pos, chick, tick);
            return;
        }
        if (summitSince != 0) climb?.Release();
        summitSince = 0;
        if (session.ChickRequests > 0)
        {
            Stop("雏鸟互动后位置发生变化，请确认结果。");
            return;
        }
        climb ??= new RescueClimb(course);
        var error = climb.Tick(pos, tick, session.End - now, air, player!.StatusList.Any(static s => s.StatusId == 4209));
        if (error != null) Stop(error);
        else Message = climb.Message;
    }

    private static void EndClimb()
    {
        var current = climb;
        climb = null;
        try { current?.Dispose(); }
        catch (Exception e) { Svc.Log.Error(e, "Rescue release"); }
    }

    internal static void Stop(string message = "已停止自动营救。")
    {
        if (flow == null && climb == null) return;
        Svc.Log.Information($"[小雏鸟] {flow?.Site?.Key} {message}，已重试 {Retries} 次");
        flow = null;
        Message = message;
        EndClimb();
        try { Contact.Reset(); }
        catch (Exception e) { Svc.Log.Error(e, "Rescue approach"); }
    }
}
