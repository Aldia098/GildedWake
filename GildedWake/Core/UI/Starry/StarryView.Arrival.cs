// SPDX-License-Identifier: AGPL-3.0-or-later
using Dalamud.Bindings.ImGui;
using System;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private static string? ArrivalKey(NavItem item)
    {
        string key = item switch
        {
            NavItem.CuffACur => ModuleNames.CuffACur,
            NavItem.OutOnALimb => ModuleNames.OutOnALimb,
            NavItem.FinerMiner => ModuleNames.FinerMiner,
            _ => item.ToString()
        };
        return ArrivalRules.Supports(key) ? key : null;
    }

    private static (string Waiting, string Action) ArrivalText(string key) => key switch
    {
        ModuleNames.SliceIsRight => ("等待你进场", "自行报名，按设置提示或躲避落刀。"),
        ModuleNames.AnyWayTheWindBlows => ("等待你进场", "自行报名，按设置提示或前往安全点。"),
        ModuleNames.AirForceOne => ("等待你进场", "自行报名，进入射击活动后自动瞄准。"),
        ArrivalRules.Leap => ("等待你进场", "自己进入关卡后开始跳跃，可随时接手。"),
        ArrivalRules.Rescue => ("等待你进场", "登上起跳平台后开始营救，失足后交还控制。"),
        ModuleNames.TripleTriad => ("等待你开始对战", "自行选牌开局，自动出牌，不自动再战。"),
        ModuleNames.KeyboundBrawler => ("等待你进场", "自己报名后完成这一局，不排下一局。"),
        ModuleNames.Mahjong => ("等待你入座", "自己入座后接手这一局，不找牌桌、不排队。"),
        ModuleNames.MiniCactpot => ("等待你打开刮奖界面", "自己与店员对话后，按下方设置刮奖。"),
        ModuleNames.JumboCactpot => ("等待你打开购券界面", "自行与店员对话，兑奖或购券后不换柜台。"),
        _ => ("等待你打开机台", "只接手你打开的这一局，不续局。")
    };

    private readonly record struct Session(NavItem Item, Flag Arrival, bool Playing, Key Secondary, Key Start,
        string Record, string? Status = null, string? Instructions = null);

    private sealed partial class StarryView
    {
        private void ArrivalHeader(Form f, Session run, string heading)
        {
            var key = ArrivalKey(run.Item);
            if (key == null)
            {
                f.Heading(heading);
                return;
            }
            var (waiting, note) = ArrivalText(key);
            bool enabled = run.Arrival.On;
            const string label = "到场自动执行";
            float sw = FaceWidth(label, .9375f) / Unit + 54;
            bool wrap = f.W < FaceWidth(heading, 20 / 16f) / Unit + sw + 34;
            f.Row(wrap ? 66 : 32, (p, s) =>
            {
                Caption(p + new Vector2(0, 6 * Unit), heading, wrap ? s.X : s.X - (sw + 8) * Unit);
                float w = Math.Min(sw * Unit, s.X);
                var start = p + new Vector2(s.X - w, s.Y - 32 * Unit);
                bool changed = Hit("Arrival" + key, start, new(w, 32 * Unit), out bool over);
                if (changed) run.Arrival.Set?.Invoke(!enabled);
                LineText(start, new(w - 48 * Unit, 32 * Unit), label,
                    over ? Ink : enabled ? finish.Aqua : finish.Sub, 15, 0, false);
                var origin = start + new Vector2(w - 40 * Unit, 6 * Unit);
                float d = 2 * Unit;
                uint tint = enabled ? finish.Aqua : finish.Rim;
                Fill(origin + new Vector2(2 * d, 0), new(16 * d, 10 * d), tint);
                Fill(origin + new Vector2(d, d), new(18 * d, 8 * d), tint);
                Fill(origin + new Vector2(0, 2 * d), new(20 * d, 6 * d), tint);
                Fill(origin + new Vector2(2 * d, 9 * d), new(16 * d, d), enabled ? 0x409D9Du : Ocean);
                var knob = origin + new Vector2(MathF.Round((2 + 10 * SwitchPosition(key, enabled)) * d), 2 * d);
                Fill(knob, new(6 * d, 6 * d), enabled ? Night : Ink);
                Fill(knob + new Vector2(0, 6 * d), new(6 * d, d), enabled ? 0x68C9C3u : Ocean);
                if (over && run.Arrival.Hint != null) ImGui.SetTooltip(run.Arrival.Hint);
            });
            f.Text((enabled ? "" : "开启后，") + (run.Instructions ?? note), 14);
            if (enabled) f.Info("到场自动执行", run.Playing ? "正在执行" : waiting);
        }

        private Key Go(string id, string text, NavItem page) => new(id, text, () => nav.Requested = page);

        private void PlaySheet(Session run, string subtitle, string heading, Action<Form> form)
        {
            Sheet(run.Item, subtitle, f =>
            {
                ArrivalHeader(f, run, heading);
                form(f);
                if (run.Status is { Length: > 0 }) f.Text(run.Status, 15, finish.Aqua, note: true);
                f.Actions(run.Secondary, run.Start);
            });
            Recent(run.Record);
        }

        private void Recent(string record)
        {
            FormSection(f =>
            {
                f.Heading("最近记录", Go("AllStats", "全部统计", NavItem.Stats));
                f.Text(string.IsNullOrEmpty(record) ? "本次还没有记录。完成游戏后可在这里查看结果。" : record, 16, note: true);
            });
        }
    }
}
