// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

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
        ModuleNames.SliceIsRight => ("等待你进场", "自行报名。进场后按下方设置提示或躲避落刀。"),
        ModuleNames.AnyWayTheWindBlows => ("等待你进场", "自行报名。进场后按下方设置提示或前往安全点。"),
        ModuleNames.AirForceOne => ("等待你进场", "自行报名，进入射击活动后自动瞄准。"),
        ArrivalRules.Leap => ("等待你进场", "自己进入关卡后开始跳跃，可随时接手。"),
        ArrivalRules.Rescue => ("等待你进场", "自己登上起跳平台后开始营救，失足后交还控制。"),
        ModuleNames.TripleTriad => ("等待你开始对战", "自行选牌开局，自动出牌，不自动再战。"),
        ModuleNames.KeyboundBrawler => ("等待你进场", "自己报名后完成这一局，不排下一局。"),
        ModuleNames.Mahjong => ("等待你入座", "自己入座后接手这一局，不找牌桌、不排队。"),
        ModuleNames.MiniCactpot => ("等待你打开刮奖界面", "自己与店员对话后，按下方设置刮奖。"),
        ModuleNames.JumboCactpot => ("等待你打开购券界面", "自己与店员对话后处理兑奖或购券，不自动换柜台。"),
        _ => ("等待你打开机台", "只接手你打开的这一局，不续局。")
    };

    private sealed partial class StarryView
    {
        // Use the same pixel steps and high contrast track as the guide, including at small scales.
        public bool ArrivalSwitch(string key, bool enabled, bool playing, string heading)
        {
            var at = Cursor;
            float w = Width, e = Em, p = MathF.Max(1, MathF.Round(e / 8));
            float u=Unit, tw=20*p, th=10*p;
            var (waiting, note) = ArrivalText(key);
            string status = playing ? "正在执行" : waiting;
            const string title = "到场自动执行";
            float switchWidth=Measure(title)+tw+16*u;
            float titleWidth=Measure(heading)*1.125f+28*u;
            bool wrap=w<titleWidth+switchWidth+12*u;
            var row=at+new Vector2(w-switchWidth,(wrap?34:0)*u);
            var size=new Vector2(switchWidth,34*u);
            bool clicked=Hit("Arrival"+key,row,size,out bool hover);
            Caption(at+new Vector2(0,7*u),heading,w);
            var origin=row+new Vector2(switchWidth-tw,(size.Y-th)*.5f);
            Print(row+new Vector2(0,9*u),title,hover?Ink:enabled?finish.Aqua:finish.Sub,1,false);
            bool inline=!wrap && w>titleWidth+switchWidth+Measure(status)+32*u;
            if (enabled && inline) Print(row+new Vector2(-Measure(status)-22*u,9*u),status,finish.Aqua);
            Fill(origin + new Vector2(2*p, 0), new(tw-4*p, th), enabled ? Mint : Line);
            Fill(origin + new Vector2(p, p), new(tw-2*p, th-2*p), enabled ? Mint : Line);
            Fill(origin + new Vector2(0, 2*p), new(tw, th-4*p), enabled ? Mint : Line);
            Fill(origin + new Vector2(2*p, th-p), new(tw-4*p, p), enabled ? 0x409D9Du : Ocean);
            var knob = origin + new Vector2(enabled ? 12*p : 2*p, 2*p);
            Fill(knob, new(6*p, 6*p), enabled ? Night : Ink);
            Fill(knob + new Vector2(0, 6*p), new(6*p, p), enabled ? 0x68C9C3u : Ocean);
            JoinBelow(at, (wrap ? 80 : 46) * u);
            if (enabled && !inline) ImGui.TextColored(new Vector4(.50f,.93f,.85f,1), status);
            ImGui.PushStyleColor(ImGuiCol.Text, Shade(finish.Sub));
            ImGui.TextWrapped(enabled ? note : "开启后，" + note);
            ImGui.PopStyleColor();
            return clicked;
        }
    }
}
