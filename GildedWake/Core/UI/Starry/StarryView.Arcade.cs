using System;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private sealed record MachineTune(Pick Difficulty, Flag Bank, Count Step, Count Stop, Action Reset);
    private readonly record struct Balance(Flag Enabled, Count Amount);
    private sealed record MachinePlan(Flag Fixed, Count Rounds, Balance Limit, Flag Breaks, Count Play, Count Rest,
        Flag Bell, string? BreakStatus, MachineTune? Tune, Flag Logout);
    private sealed record MahjongPlan(Pick Source, Pick Stop, int Mode, Count Amount, Flag Reset);
    private sealed record TypingPlan(Flag Queue, Flag Fixed, Count Rounds, Flag Open, Count Fast, Count Slow,
        Count Delay, Flag Cap, string? Owned, string? Warning);

    private sealed partial class StarryView
    {
        private static void MgpLimit(Form f, Balance balance)
        {
            f.Check("BalanceStop", "余额达到目标时停止", balance.Enabled);
            if (balance.Enabled.On) f.NumericField("BalanceTarget", "目标金碟币", balance.Amount);
        }

        public void MachinePage(Session run, MachinePlan plan)
        {
            string subtitle = run.Item switch
            {
                NavItem.OutOnALimb => "砍伐树木",
                NavItem.FinerMiner => "寻找矿脉",
                NavItem.CuffACur => "把握出拳时机",
                NavItem.CrystalTowerStriker => "蓄力敲击",
                NavItem.MonsterToss => "瞄准篮筐",
                _ => "抓取小球"
            };
            bool mining = run.Item == NavItem.FinerMiner;
            void Tuning(Form f)
            {
                if (plan.Tune is not { } tune) return;
                f.Columns(2, 210, (i, c) =>
                {
                    if (i == 0) c.Select("Difficulty", "难度", tune.Difficulty, true);
                    else c.Check("CashOut", "下次翻倍前收手", tune.Bank, height: 41);
                }, end: true);
                f.Columns(2, 210, (i, c) =>
                {
                    if (i == 0) c.NumericField("Step", "试探步长", tune.Step, true);
                    else c.NumericField("BankAfter", mining ? "单局赢几轮后收手" : "再开一轮至少剩余（秒）", tune.Stop, true);
                });
                const string reset = "恢复默认步长";
                string tip = mining ? "步长决定初次判断的命中范围。" : "步长决定寻找最佳落点时，前几次落斧的间隔。";
                float keyWidth = FaceWidth(reset, 15 / 16f) / Unit + 12;
                bool wrap = keyWidth + 12 + FaceWidth(tip, 14 / 16f) / Unit > f.W;
                f.Row(32, (p, s) =>
                {
                    LinkButton(new("DefaultStep", reset, tune.Reset), p, new(keyWidth * Unit, s.Y), false, 15);
                    var offset = new Vector2((keyWidth + 12) * Unit, 0);
                    if (!wrap) LineText(p + offset, s - offset, tip, finish.Sub, 14, shadow: false);
                });
                if (wrap) f.Text(tip, 14, before: 4);
            }

            PlaySheet(run, subtitle, StarNavigation.Find(run.Item).Label, f =>
            {
                if (run.Arrival.On)
                {
                    Tuning(f);
                    return;
                }
                f.Columns(2, 210, (i, c) =>
                {
                    if (i == 0) c.Check("Limited", "打完指定局数后停止", plan.Fixed, height: 41);
                    else if (plan.Fixed.On) c.Number("Rounds", "游玩局数", plan.Rounds, true);
                    else c.Info("停止方式", plan.Limit.Enabled.On ? "达到金碟币目标" : "手动停止");
                }, end: true);
                var detail = plan.Limit.Enabled.On ? $"{plan.Limit.Amount.Value:N0} 金碟币" : "";
                if (plan.Breaks.On)
                    detail += (detail.Length == 0 ? "" : " · ") + $"{plan.Play.Value} 分钟后休息";
                f.Foldout("MachineOptions", plan.Tune != null ? "难度、余额与休息" : "余额与休息", detail, body =>
                {
                    Tuning(body);
                    MgpLimit(body, plan.Limit);
                    body.Check("Breaks", "定时休息", plan.Breaks);
                    if (plan.Breaks.On)
                    {
                        body.Columns(2, 210, (i, c) =>
                        {
                            if (i == 0) c.NumericField("PlayTime", "连续游玩（分钟）", plan.Play, true);
                            else c.NumericField("RestTime", "休息（分钟）", plan.Rest, true);
                        });
                        if (plan.BreakStatus != null) body.Text(plan.BreakStatus, 14);
                    }
                    body.Check("Bell", "局间收取并续派原探险（消耗探险币）", plan.Bell);
                    body.Check("ArcadeSignOut", "单独游玩街机时，完成目标后登出角色", plan.Logout);
                });
            });
        }

        public void MahjongPage(Session run, MahjongPlan plan) => PlaySheet(run, "牌桌与匹配", "本次安排", f =>
        {
            if (run.Arrival.On) return;
            f.Columns(2, 210, (i, c) =>
            {
                if (i == 0) c.Select("Table", "选择牌桌", plan.Source, true);
                else c.Select("StopMode", "停止条件", plan.Stop, true);
            });
            f.Number("Amount", plan.Mode switch { 1 => "目标第一名次数", 2 => "时长（分钟）", _ => "游玩局数" }, plan.Amount);
            if (plan.Mode == 2) f.Text("到点后打完当前局。");
            f.Foldout("Rating", "段位设置", "", body =>
            {
                body.Check("ResetRating", "评分低于 1500 时重置段位与评分", plan.Reset);
                body.Text("启用后会在游戏内重置段位与评分。最高评分会保留。", 14);
            });
        });

        public void TypingPage(Session run, TypingPlan plan) => PlaySheet(run, "打字挑战", "本次安排", f =>
        {
            void Speed(Form body)
            {
                body.Check("OpenOnStart", "开局时自动打开面板", plan.Open);
                bool auto = !run.Arrival.On && plan.Queue.On;
                if (auto) body.Check("TypingLimited", "按指定局数停止", plan.Fixed);
                body.Columns(2, 210, (i, c) =>
                {
                    if (i == 0) c.Number("TypingFast", "最快（毫秒）", plan.Fast, true);
                    else c.Number("TypingSlow", "最慢（毫秒）", plan.Slow, true);
                });
                if (plan.Warning != null) body.Text(plan.Warning, 14, finish.Sun);
                if (run.Arrival.On) return;
                if (auto) body.Number("RequeueDelay", "场间等待（秒）", plan.Delay);
                body.Check("Cap", "达到魔光币上限后停止", plan.Cap);
                if (plan.Owned != null) body.Text(plan.Owned, 14);
            }
            if (run.Arrival.On) { Speed(f); return; }
            f.Columns(2, 210, (i, c) =>
            {
                if (i == 0) c.Check("TypingQueue", "结束后自动排下一局", plan.Queue, height: 41);
                else if (plan.Queue.On && plan.Fixed.On) c.Number("TypingRounds", "游玩局数", plan.Rounds, true);
                else c.Info("本次目标", plan.Queue.On ? "持续挑战" : "单局挑战");
            }, end: true);
            f.Foldout("Typing", "按键与排队", $"{plan.Fast.Value}–{plan.Slow.Value} 毫秒 / 字", Speed);
        });

        public void ActivityPage(Session run, Flag? movement)
        {
            var title = StarNavigation.Find(run.Item).Label;
            PlaySheet(run, movement == null ? "自动瞄准目标" : movement.Value.On ? "开启自动移动" : "只提供提示", title, f =>
            {
                if (movement is { } move)
                    f.Check("Move", run.Item == NavItem.SliceIsRight ? "自动避开落下的刀刃" : "自动前往推荐安全点", move);
            });
        }
    }
}
