// SPDX-License-Identifier: AGPL-3.0-or-later
using SirenBox.LeapOfFaith;
using System;
using System.Linq;
using GateType = Saucy.Framework.Module.GateType;

namespace Saucy;

public partial class PluginUI
{
    private (long Second, GateType Type, string Clock) _eventClock;

    // A new timetable is needed at most once a second, never once per rendered frame.
    private string NextEventClock(GateType type)
    {
        var now = GoldSaucerGateTimeline.Now;
        if (_eventClock.Second == now && _eventClock.Type == type) return _eventClock.Clock;
        const int step = GoldSaucerGateTimeline.SlotSeconds;
        long slot = now / step * step;
        string clock = "等待场次";
        for (int i = 0; i <= 86400 / step; ++i, slot += step)
        {
            var entry = GoldSaucerGateTimeline.Predict(slot);
            if (entry.Type != type || slot + entry.EntrySeconds <= now) continue;
            clock = slot <= now ? "等候场内确认" : Countdown(slot - now);
            break;
        }
        _eventClock = (now, type, clock);
        return clock;
    }

    private void DrawLeapPanel(NavItem page)
    {
        var cfg = C.GoldSaucerGates;
        bool local = ArrivalSession.Armed(ArrivalRules.Leap) && !LeapSession.OnTour;
        var pilot = LeapSession.Pilot;
        bool inside = LeapSession.InCourse;
        bool active = LeapSession.Active;
        var blocked = LeapSession.Blocker;
        bool tour = GoldSaucerGateRunner.IsRunning;
        bool here = blocked == null && LeapSession.CanStartHere && (!tour || LeapSession.OnTour);
        var status = blocked ?? (active ? LeapSession.Message : null);
        string? notice = !inside && !Signup.CanWalk ? "请先走近报名员。进场后按方向键可接手。" : null;
        if (!active && tour) notice = cfg.LeapOnTour ? "巡回将按时间表报名。" : "可在巡回安排中勾选跳跳乐。";
        string clock = inside ? "" : Signup.SecondsOpen > 0 ? "报名中 · " + Countdown(Signup.SecondsOpen) : NextEventClock(GateType.LeapOfFaith);

        LeapMedal[]? medals = null;
        int jumps = 0, landed = 0;
        string? route = null;
        if (pilot?.Course is { } course)
        {
            clock = Countdown((long)pilot.RemainingSeconds);
            var current = pilot.Phase is LeapPhase.Running or LeapPhase.Chest || pilot.Completed ? pilot.Route : null;
            var order = current?.Trophies.Where(i => !pilot.Collected.Contains(i)).ToList() ?? [];
            medals = course.Trophies.Select((t, i) => new LeapMedal((int)t.Tier,
                pilot.Collected.Contains(i), pilot.Pending.Contains(i), order.IndexOf(i) + 1))
                .OrderByDescending(t => t.Collected).ThenBy(t => t.Order == 0 ? int.MaxValue : t.Order).ToArray();
            jumps = current?.Jumps ?? 0;
            landed = current?.LandedJumps(pilot.RemainingLegs) ?? 0;
            if (pilot.Phase == LeapPhase.Running && current is { } r)
                route = $"计划再拿 {order.Count} 枚    本段预计共 {r.Seconds:F0} 秒" + (r.ReachesGoal ? "" : " · 当前路线未到终点");
        }
        var run = SessionFor(page, "只等下一场跳跳乐", active ? "" : LeapSession.Message);
        if (active)
            run = run with { Start = new("StopClimb", LeapSession.OnTour ? "停止本场跳跳乐" : "停止跳跳乐", () => LeapSession.Stop(), Stop: true) };
        else if (!local && (inside || blocked != null || tour))
            run = run with { Start = run.Start with { Press = null } };
        Key? startHere = (!active || here) && !local ? new("Here", "已进场，开始跳跃",
            here ? LeapSession.StartOne : null, Hint: !here ? "进入可用关卡后开启" : null) : null;
        _view!.ClimbPage(new(run, "收集奖牌 · 抵达终点", clock, status, notice,
            local ? null : Setting(cfg.LeapAutoStart, on => cfg.LeapAutoStart = on),
            Setting(cfg.LeapAutoLeave, on => cfg.LeapAutoLeave = on), null, startHere, jumps, landed,
            pilot?.Failures ?? 0, medals, route, active, inside));
    }
}
