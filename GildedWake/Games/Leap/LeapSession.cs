// SPDX-License-Identifier: AGPL-3.0-or-later
// 2026-12-31. Saucy session adapter for SirenBox/LeapOfFaith by Siren. See NOTICE.md.
using System;
using System.Linq;
using Dalamud.Game.ClientState.Conditions;
using SirenBox.LeapOfFaith;

namespace Saucy;

internal static class LeapSession
{
    private static Movement? movement;
    private static Autopilot? pilot;
    private static Signup? signup;
    private static LeapFlow? flow;
    private static long nextConflictCheck;
    private static string? conflict;
    private static string summary = "";
    private static long missingDataSince;

    internal static bool Active => flow != null;
    internal static bool OnTour => flow?.Mode == LeapMode.Tour;
    internal static bool InCourse => CourseReader.IsLeapTerritory(Svc.ClientState.TerritoryType);
    internal static bool CanStartHere => InCourse && CourseReader.IsLeapContent(CourseReader.ContentId)
        && pilot?.Active != true && pilot?.Completed != true;
    internal static Autopilot? Pilot => flow is { Round: not 0 } && InCourse ? pilot : null;
    internal static bool Working => pilot?.Active == true || signup is { Phase: not SignupPhase.Waiting };
    internal static string Message => !Active ? summary : flow!.Round != 0
        ? pilot!.Phase == LeapPhase.Idle ? "已进场，等待手动开始" : pilot.Message
        : signup!.Message;

    private static string? OtherController(bool fresh = false)
    {
        var now = Environment.TickCount64;
        if (fresh || now >= nextConflictCheck)
        {
            nextConflictCheck = now + 1000;
            conflict = Svc.PluginInterface.InstalledPlugins.FirstOrDefault(
                static p => LeapFlow.IsCompetitor(p.InternalName, p.IsLoaded))?.InternalName;
        }
        return conflict;
    }

    internal static string? Blocker => OtherController() is { } name
        ? $"请先停用 {name}，避免重复报名和移动。" : null;

    // Standalone mode is a one-shot and cannot start a second scheduler beside a tour.
    internal static void StartOne()
    {
        if (Active)
        {
            if (CanStartHere && flow!.Round != 0 && flow.Round == CourseReader.ContentId)
                StartPilot();
            return;
        }
        if (RescueSession.Active) { Warn("请先停止小雏鸟营救。"); return; }
        if (GoldSaucerGateRunner.IsRunning)
        {
            Warn("巡回已在运行，请在巡回安排中勾选跳跳乐。");
            return;
        }
        if (!InCourse && Svc.ClientState.TerritoryType != 144)
        {
            Warn("请先前往金碟游乐场或进入跳跳乐。");
            return;
        }
        Begin(InCourse ? LeapMode.Here : LeapMode.Next, long.MaxValue);
    }

    internal static bool StartHere() =>
        CanStartHere && !Active && !RescueSession.Active && !GoldSaucerGateRunner.IsRunning &&
        Begin(LeapMode.Here, long.MaxValue);

    internal static bool StartTour(long latestEntry) =>
        !Active && !RescueSession.Active && C.GoldSaucerGates.LeapOnTour && Begin(LeapMode.Tour, latestEntry);

    private static bool Begin(LeapMode mode, long latestEntry)
    {
        if (!Svc.ClientState.IsLoggedIn || Svc.PlayerState.ContentId == 0) return false;
        try
        {
            if (OtherController(true) != null)
            {
                Warn(Blocker!);
                return false;
            }
            movement = new Movement();
            pilot = new Autopilot(movement);
            signup = new Signup(pilot, Busy);
            flow = new LeapFlow(mode, Svc.PlayerState.ContentId, latestEntry);
            summary = "";
            missingDataSince = 0;
            return true;
        }
        catch (Exception ex)
        {
            Fail(ex, "跳跳乐移动模块初始化失败，已取消本场。");
            return false;
        }
    }

    private static bool Busy() => OtherActivity(OnTour);

    internal static bool OtherActivity(bool onTour) =>
        AutoRetainerPause.IsBlocking || RetainerBellTrip.IsActive || TriadRunSession.ModuleEnabled ||
        TriadCardTour.IsRunning || TriadBattlehallCup.IsRunning || TriadCupPrize.IsRunning ||
        TriadSpareCards.IsRunning || ChocoboRacing.ChocoboRacingSession.IsEnabled ||
        Mahjong.MahjongSession.IsEnabled || ChocoboBreeding.StableErrand.IsRunning ||
        GoldSaucerArcadeMachineHelper.AnyEnabled() || Verminion.VerminionRun.IsInMatch ||
        Verminion.VerminionRun.IsStartingStage || (!onTour && (GoldSaucerGateRunner.IsRunning ||
        ChocoboBreeding.BreedingRun.IsRunning || GoldSaucerGameActivity.IsAnyGamePlaying(includeRescue: false)));

    internal static void Tick()
    {
        if (flow == null || pilot == null || signup == null || movement == null) return;
        try
        {
            var settings = C.GoldSaucerGates;
            var zone = Svc.ClientState.TerritoryType;
            bool changing = Svc.Condition[ConditionFlag.BetweenAreas] || Svc.Condition[ConditionFlag.BetweenAreas51];
            bool conflictNow = OtherController() != null;
            var id = Svc.ClientState.IsLoggedIn ? Svc.PlayerState.ContentId : 0UL;
            var step = flow.Advance(id, changing, zone,
                !changing && InCourse ? CourseReader.ContentId : (ushort)0, GoldSaucerGateTimeline.Now,
                signup.IsCommitting, OnTour && (GoldSaucerGateRunner.StopAfterCurrent || !settings.LeapOnTour),
                conflictNow || OnTour && !GoldSaucerGateRunner.IsRunning);
            if (step != LeapAction.Hold) missingDataSince = 0;
            switch (step)
            {
                case LeapAction.Cancel:
                    Stop(conflictNow ? Blocker! : "本场报名已停止。");
                    return;
                case LeapAction.Hold:
                    movement.Release();
                    if (missingDataSince == 0) missingDataSince = Environment.TickCount64;
                    if (Environment.TickCount64 - missingDataSince > 60000)
                        Stop("等待关卡超时，已交还控制。");
                    return;
                case LeapAction.Left:
                    Stop(pilot.Completed ? $"已完成 · 奖牌 {pilot.Collected.Count} 枚 · 失误 {pilot.Failures} 次" : "已离开跳跳乐。");
                    return;
                case LeapAction.Register:
                    signup.Update(true, false);
                    if (signup.Exhausted) Stop(signup.Message);
                    return;
                case LeapAction.OnEntry:
                    signup.Update(false, false);
                    pilot.BeginRound();
                    if (LeapFlow.StartOnEntry(flow.Mode, settings.LeapAutoStart))
                        pilot.Start();
                    return;
                case LeapAction.InCourse:
                    var running = pilot.Active;
                    pilot.Update();
                    if (running && !pilot.Active)
                    {
                        if (pilot.Completed)
                            Svc.Chat.Print($"跳跳乐完成 · 奖牌 {pilot.Collected.Count} 枚 · 失误 {pilot.Failures} 次");
                        else
                            Svc.Chat.Print(pilot.Message);
                    }
                    signup.Update(false, settings.LeapAutoLeave);
                    return;
            }
        }
        catch (Exception ex)
        {
            Fail(ex, "跳跳乐已停止并交还控制，详情见日志。");
        }
    }

    private static void StartPilot()
    {
        try
        {
            if (OtherController(true) == null) pilot!.Start();
            else Stop(Blocker!);
        }
        catch (Exception ex) { Fail(ex, "本场无法开始，请手动参加。"); }
    }

    internal static void Stop(string message = "已停止自动跳跳乐。")
    {
        if (!Active && movement == null) return;
        flow = null;
        summary = message;
        try { movement?.Release(); }
        catch (Exception ex) { Svc.Log.Error(ex, "Leap release"); }
        try { signup?.Stop(); }
        catch (Exception ex) { Svc.Log.Error(ex, "Leap signup"); }
        try { pilot?.Dispose(); }
        catch (Exception ex) { Svc.Log.Error(ex, "Leap round"); }
        try { movement?.Dispose(); }
        catch (Exception ex) { Svc.Log.Error(ex, "Leap input"); }
        movement = null;
        pilot = null;
        signup = null;
    }

    private static void Warn(string reason)
    {
        summary = reason;
        Svc.Chat.PrintError(reason);
    }

    private static void Fail(Exception exception, string reason)
    {
        Stop(reason);
        Svc.Log.Error(exception, "[跳跳乐] " + reason);
        Warn(reason);
    }
}
