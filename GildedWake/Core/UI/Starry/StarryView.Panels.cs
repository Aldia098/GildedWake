using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private sealed partial class StarryView
    {
        // The original settings still run inside these children, including their
        // help, validation, debug and unavailable states. Keep styles local to them.
        private void PanelBody(string id, Vector2 at, Vector2 size, Action body, float padding = 21)
        {
            float u = Unit;
            float inset = MathF.Min(padding, size.X < 390 * u ? 11 : 21) * u;
            float pad = MathF.Round(inset);
            // ImGui rounds each child edge independently. At 175%, two 36.75px
            // insets could leave half a pixel too little and trigger a second scrollbar.
            var content = new Vector2(size.X - 2 * pad, MathF.Ceiling(size.Y - 2 * inset) + 1);
            PanelFrame(at, size);
            ImGui.SetCursorScreenPos(at + new Vector2(pad));
            using var paper = ImRaii.PushColor(ImGuiCol.ChildBg, Vector4.Zero);
            using var card = ImRaii.Child("###GuideOptions" + id, Vector2.Max(new(1), content), false);
            if (!card) return;
            using var colors = ImRaii.PushColor(ImGuiCol.Text, Shade(Ink))
                .Push(ImGuiCol.TextDisabled, Shade(finish.Sub))
                .Push(ImGuiCol.FrameBg, Shade(finish.Low))
                .Push(ImGuiCol.FrameBgHovered, Shade(finish.Trim))
                .Push(ImGuiCol.FrameBgActive, Shade(finish.High))
                .Push(ImGuiCol.Header, Shade(finish.High))
                .Push(ImGuiCol.HeaderHovered, Shade(finish.Trim))
                .Push(ImGuiCol.HeaderActive, Shade(finish.Rail))
                .Push(ImGuiCol.CheckMark, Shade(finish.Aqua))
                .Push(ImGuiCol.Button, Shade(finish.High))
                .Push(ImGuiCol.ButtonHovered, Shade(finish.Trim))
                .Push(ImGuiCol.ButtonActive, Shade(finish.Rail))
                .Push(ImGuiCol.Separator, Shade(finish.Thin))
                .Push(ImGuiCol.Border, Shade(finish.Rail))
                .Push(ImGuiCol.PopupBg, Shade(finish.Base));
            using var style = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(9, 7) * u)
                .Push(ImGuiStyleVar.FrameBorderSize, Math.Max(1, u))
                .Push(ImGuiStyleVar.ItemSpacing, new Vector2(9, 9) * u);
            body();
        }

        public void Section(string name, float height, Action body)
        {
            var at = Cursor;
            var dims = new Vector2(Width, height * Unit);
            PanelBody(name, at, dims, body);
            JoinBelow(at, dims.Y + 16 * Unit);
        }

        private static string TagLine(NavItem key) => key switch
        {
            NavItem.OutOnALimb => "伐木挑战",
            NavItem.FinerMiner => "探测矿脉",
            NavItem.CuffACur => "蓄力出拳",
            NavItem.CrystalTowerStriker => "蓄力敲击",
            NavItem.MonsterToss => "瞄准投篮",
            NavItem.MooglesPaw => "抓取奖品",
            NavItem.Mahjong => "牌桌与匹配",
            NavItem.KeyboundBrawler => "打字挑战",
            NavItem.ChocoboBreeding => "繁殖、训练与练级",
            NavItem.TripleTriad => "选牌与对战",
            NavItem.GateRunner => "巡回与空档",
            NavItem.Timeline => "近期场次与报名提醒",
            NavItem.LeapOfFaith => "收集奖牌  ·  抵达终点",
            NavItem.Cliffhanger => "避开爆弹  ·  营救雏鸟",
            NavItem.SliceIsRight => "躲避落刀",
            NavItem.AnyWayTheWindBlows => "站位与避风",
            NavItem.AirForceOne => "飞行射击",
            NavItem.MiniCactpot => "每日刮奖",
            NavItem.JumboCactpot => "每周选号",
            _ => ""
        };
    }
}
