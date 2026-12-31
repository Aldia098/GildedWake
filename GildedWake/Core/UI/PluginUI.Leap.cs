// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using System.Linq;
using Dalamud.Bindings.ImGui;
using SirenBox.LeapOfFaith;
using SirenBox.LeapOfFaith.Nav;

namespace Saucy;

public partial class PluginUI
{
    private void DrawLeapLink(long slot)
    {
        var selected = C.GoldSaucerGates.LeapOnTour;
        if (ImGui.SmallButton($"{(selected ? "已加入巡回" : "未加入巡回")} · 查看跳跳乐###LeapSlot{slot}"))
            OpenPage(NavItem.LeapOfFaith);
    }

    private static void DrawLeapChoice(string label)
    {
        bool on = C.GoldSaucerGates.LeapOnTour;
        if (!Widgets.CheckRow(label, ref on)) return;
        C.GoldSaucerGates.LeapOnTour = on;
        C.Save();
    }

    private static string LeapWindow(long now)
    {
        var seconds = Signup.SecondsOpen;
        if (seconds > 0) return $"报名开放中 · 剩余 {seconds / 60}:{seconds % 60:D2}";
        const int step = GoldSaucerGateTimeline.SlotSeconds;
        long slot = now / step * step;
        // Bound the lookup to one day. The schedule is a hint, never a signal to click.
        for (int i = 0; i <= 86400 / step; i++, slot += step)
        {
            var entry = GoldSaucerGateTimeline.Predict(slot);
            if (entry.Type != Framework.Module.GateType.LeapOfFaith || slot + entry.EntrySeconds <= now) continue;
            if (slot <= now) return "预计本场可报名，等待游戏内的报名信息。";
            long remaining = slot - now;
            return $"预计下场 {FormatTimelineStart(slot, now)} · 还有 {remaining / 3600}:{remaining / 60 % 60:D2}:{remaining % 60:D2}";
        }
        return "等待游戏内的报名信息。";
    }

    private void DrawLeapPanel()
    {
        bool local = UsingGuide && ArrivalSession.Armed(ArrivalRules.Leap) && !LeapSession.OnTour;
        var opt = C.GoldSaucerGates;
        var live = LeapSession.Pilot;
        var inCourse = LeapSession.InCourse;
        var blocked = LeapSession.Blocker;
        SaucyTheme.DrawSection(inCourse ? "本场挑战" : "自动跳跳乐", null, () =>
        {
            if (blocked != null) ImGui.TextWrapped(blocked);
            else if (LeapSession.Message.Length != 0) ImGui.TextWrapped(LeapSession.Message);
            else if (!local) ImGui.TextWrapped(inCourse ? "已进场，可从当前位置规划路线。" : "开放时自动报名，收集奖牌后前往终点开宝箱。");

            if (!inCourse && !LeapSession.Working)
                SaucyTheme.TextDisabledWrapped(LeapWindow(GoldSaucerGateTimeline.Now));

            if (live?.Course is { } course)
            {
                var left = (int)Math.Max(0, live.RemainingSeconds);
                var current = live.Phase is LeapPhase.Running or LeapPhase.Chest || live.Completed ? live.Route : null;
                var order = current?.Trophies.Where(i => !live.Collected.Contains(i)).ToList() ?? [];
                var medals = course.Trophies.Select((t,i) => new LeapMedal((int)t.Tier,
                    live.Collected.Contains(i), live.Pending.Contains(i), order.IndexOf(i) + 1))
                    .OrderByDescending(t => t.Collected).ThenBy(t => t.Order == 0 ? int.MaxValue : t.Order).ToArray();
                int count = medals.Length;
                ImGui.TextWrapped($"剩余 {left / 60}:{left % 60:D2}    失误 {live.Failures} 次");
                int jumps = current?.Jumps ?? 0;
                int landed = current?.LandedJumps(live.RemainingLegs) ?? 0;
                if (ActiveGuide is { } view)
                {
                    view.MedalLine(medals);
                    view.LeapGauge(true, live.Collected.Count, count);
                    view.LeapGauge(false, landed, jumps);
                }
                else
                {
                    ImGui.TextWrapped($"已拿到 {live.Collected.Count} / {count} 枚");
                    if (jumps > 0) ImGui.TextWrapped($"当前路线 {landed} / {jumps} 跳");
                }
                if (live.Phase == LeapPhase.Running && current is { } r)
                {
                    ImGui.TextWrapped($"计划再拿 {order.Count} 枚    本段预计共 {r.Seconds:F0} 秒" +
                        (r.ReachesGoal ? "" : " · 当前路线未到终点"));
                }
                if (ImGui.CollapsingHeader("奖牌明细"))
                {
                    foreach (var medal in medals)
                    {
                        var tier = (TrophyTier)medal.Tier switch { TrophyTier.Gold => "金", TrophyTier.Silver => "银", _ => "铜" };
                        var report = medal.Collected ? "已拿到" : medal.Checking ? "等待确认" :
                            !live.Active ? "未拿到" : medal.Order > 0 ? $"路线第 {medal.Order} 枚" :
                            current == null ? "规划中" : "暂时跳过";
                        ImGui.TextWrapped($"{tier}奖牌    {report}");
                    }
                }
            }
            if (!local && !inCourse && !Signup.CanWalk)
                ImGui.TextWrapped("未检测到寻路，需手动走到报名员附近。进入关卡后可独立运行。");
            if (blocked == null && LeapSession.CanStartHere && (!GoldSaucerGateRunner.IsRunning || LeapSession.OnTour))
            {
                if (SaucyWidgets.RunButton("开始跳跃###LeapHere", false)) LeapSession.StartOne();
            }
            else if (!local && !LeapSession.Active && !inCourse && blocked == null)
            {
                if (GoldSaucerGateRunner.IsRunning)
                    ImGui.TextWrapped(opt.LeapOnTour ? "巡回将按时间表报名。" : "想随巡回参加，请到「巡回安排」勾选跳跳乐。");
                else if (SaucyWidgets.RunButton("只等下一场跳跳乐###LeapNext", false))
                    LeapSession.StartOne();
            }
            if (LeapSession.Active && SaucyWidgets.RunButton(LeapSession.OnTour ? "停止本场跳跳乐###LeapStop" : "停止跳跳乐###LeapStop", true))
                LeapSession.Stop();
        });
        SaucyTheme.DrawSection("参与方式", null, () =>
        {
            bool start = opt.LeapAutoStart, leave = opt.LeapAutoLeave;
            if (!local && Widgets.CheckRow("进场后自动开跑", ref start))
            {
                opt.LeapAutoStart = start;
                C.Save();
            }
            if (Widgets.CheckRow("完成后自动退出成绩窗口", ref leave))
            {
                opt.LeapAutoLeave = leave;
                C.Save();
            }
            SaucyTheme.TextDisabledWrapped("自动报名仅在单独等场或巡回时生效。跑图时按方向键可接手。");
            if (ImGui.SmallButton("查看巡回安排")) OpenPage(NavItem.GateRunner);
        });
    }
}
