// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using Dalamud.Bindings.ImGui;
using Saucy.IPC;

namespace Saucy;

public partial class PluginUI
{
    private void DrawRescueLink(long slot)
    {
        var on = C.GoldSaucerGates.RescueOnTour;
        if (ImGui.SmallButton($"{(on ? "已加入巡回" : "未加入巡回")} · 查看营救###RescueSlot{slot}"))
            OpenPage(NavItem.Cliffhanger);
    }

    private static void DrawRescueChoice(string label)
    {
        bool on = C.GoldSaucerGates.RescueOnTour;
        if (!Widgets.CheckRow(label, ref on)) return;
        C.GoldSaucerGates.RescueOnTour = on;
        C.Save();
    }

    private static string RescueWindow(long now)
    {
        const int step = GoldSaucerGateTimeline.SlotSeconds;
        long slot = now / step * step;
        for (int i = 0; i < 86400 / step; i++, slot += step)
        {
            var entry = GoldSaucerGateTimeline.Predict(slot);
            if (entry.Type != Framework.Module.GateType.Cliffhanger || slot + entry.EntrySeconds <= now) continue;
            if (slot <= now) return "等待游戏确认场地";
            return $"预计下场 {FormatTimelineStart(slot, now)} · {entry.Variant.Localized}";
        }
        return "等待下一场营救";
    }

    private void DrawRescuePanel()
    {
        var now = GoldSaucerGateTimeline.Now;
        var live = RescueWorld.Read();
        var open = live.Site != null && !live.Finished && live.End > now;
        var active = RescueSession.Active;
        bool local = UsingGuide && ArrivalSession.Armed(ArrivalRules.Rescue) && !RescueSession.OnTour;
        SaucyTheme.DrawSection(RescueSession.Place ?? (open ? live.Site!.Name : "自动营救"), null, () =>
        {
            if (RescueSession.Message.Length != 0) ImGui.TextWrapped(RescueSession.Message);
            else if (!local) ImGui.TextWrapped("开放后自动报名，沿平台登顶，与雏鸟互动。");
            if (open || RescueSession.Working)
            {
                long left = Math.Max(0, (RescueSession.Working ? RescueSession.End : live.End) - now);
                ImGui.TextWrapped($"剩余 {left / 60}:{left % 60:D2}    重试 {RescueSession.Retries} 次");
                if (RescueSession.Jumps > 0)
                {
                    if (ActiveGuide is { } view) view.LeapGauge(false, RescueSession.Landed, RescueSession.Jumps);
                    else ImGui.TextWrapped($"当前路线 {RescueSession.Landed} / {RescueSession.Jumps} 跳");
                }
            }
            else SaucyTheme.TextDisabledWrapped(RescueWindow(now));
            if (active)
            {
                if (RescueSession.Manual && SaucyWidgets.RunButton("继续营救###RescueResume", false)) RescueSession.Resume();
                else if (RescueSession.CanTakeOver && ImGui.SmallButton("手动接管###RescueManual")) RescueSession.TakeOver();
                if (SaucyWidgets.RunButton("停止营救###RescueStop", true)) RescueSession.Stop();
            }
            else if (GoldSaucerGateRunner.IsRunning)
                SaucyTheme.TextDisabledWrapped(C.GoldSaucerGates.RescueOnTour ? "巡回将在开放时参加。" : "想随巡回参加，请到「巡回安排」勾选小雏鸟的营救者。");
            else if (open && !live.Joined && live.End - now <= RescueFlow.Margin)
                SaucyTheme.TextDisabledWrapped("本场即将结束，请等下一场。");
            else if (!local && SaucyWidgets.RunButton(open ? "开始营救###RescueNow" : "只等下一场营救###RescueNext", false))
                RescueSession.StartOne();
        });
        SaucyTheme.DrawSection("参与方式", null, () =>
        {
            if (local)
            {
                SaucyTheme.TextDisabledWrapped("攀登时手动移动会交还控制。");
                if (ImGui.SmallButton("查看巡回安排")) OpenPage(NavItem.GateRunner);
                return;
            }
            bool retry = C.GoldSaucerGates.RescueRetry;
            if (Widgets.CheckRow("失足后重新报名（最多 3 次）", ref retry))
            {
                C.GoldSaucerGates.RescueRetry = retry;
                C.Save();
            }
            SaucyTheme.TextDisabledWrapped("攀登时手动移动会交还控制。");
            if (!MappingTheRealm.IsInstalled)
                SaucyTheme.TextDisabledWrapped("未启用巡回寻路，请先走近报名员。");
        });
    }
}
