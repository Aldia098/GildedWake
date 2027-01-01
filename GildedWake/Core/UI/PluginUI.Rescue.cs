// SPDX-License-Identifier: AGPL-3.0-or-later
using Saucy.IPC;

namespace Saucy;

public partial class PluginUI
{
    private void DrawRescuePanel(NavItem page)
    {
        var now = GoldSaucerGateTimeline.Now;
        var cfg = C.GoldSaucerGates;
        var live = RescueWorld.Read();
        bool open = live.Site != null && !live.Finished && live.End > now;
        bool inside = open || RescueSession.Working;
        bool active = RescueSession.Active;
        bool local = ArrivalSession.Armed(ArrivalRules.Rescue) && !RescueSession.OnTour;
        var clock = inside ? Countdown((RescueSession.Working ? RescueSession.End : live.End) - now)
            : NextEventClock(Framework.Module.GateType.Cliffhanger);
        var subtitle = RescueSession.Place ?? live.Site?.Name ?? "沿平台攀登 · 营救雏鸟";
        string? notice = !MappingTheRealm.Available ? "请先走近报名员。攀登时按方向键可接手。" : null;
        if (active && !local && cfg.RescueRetry)
            notice = "方向键接手本轮，失足后仍可重报。「手动接管」会一并暂停重报。";
        var run = SessionFor(page, open ? "开始营救" : "只等下一场营救", active ? "" : RescueSession.Message);
        Key? extra = null;
        if (active)
        {
            run = run with { Start = new("StopClimb", "停止营救", () => RescueSession.Stop(), Stop: true) };
            if (RescueSession.Manual) extra = new("Resume", "继续营救", RescueSession.Resume, true);
            else if (RescueSession.CanTakeOver) extra = new("TakeOver", "手动接管", RescueSession.TakeOver);
        }
        else if (!local)
        {
            if (GoldSaucerGateRunner.IsRunning)
            {
                notice = cfg.RescueOnTour ? "巡回将在开放时参加。" : "可在巡回安排中勾选小雏鸟的营救者。";
                run = run with { Start = run.Start with { Press = null } };
            }
            else if (open && !live.Joined && live.End - now <= RescueFlow.Margin)
            {
                notice = "本场即将结束，请等下一场。";
                run = run with { Start = run.Start with { Press = null } };
            }
        }
        _view!.ClimbPage(new(run, subtitle, clock, active ? RescueSession.Message : null, notice,
            null, null, local ? null : Setting(cfg.RescueRetry, on => cfg.RescueRetry = on), extra,
            RescueSession.Jumps, RescueSession.Landed, RescueSession.Retries, Active: active, Inside: inside));
    }
}
