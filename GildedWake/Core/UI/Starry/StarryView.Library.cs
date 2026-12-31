using Dalamud.Bindings.ImGui;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private sealed partial class StarryView
    {
        private void PanelFrame(Vector2 at, Vector2 size, bool dotted = false)
        {
            float u = Unit;
            Solid(at + new Vector2(0, 4 * u), size, finish.Dark);
            Solid(at, size, finish.Card);
            if (dotted) DotPaper(at, size);
            Border(at, size, 2 * u, finish.Rail);
            Border(at + new Vector2(2 * u), size - new Vector2(4 * u), 2 * u, finish.Low);
            Border(at + new Vector2(4 * u), size - new Vector2(8 * u), u, finish.Trim);
            foreach (int y in Boundary)
                foreach (int x in Boundary)
                {
                    var corner = at + new Vector2(x * size.X + (1 - x * 2) * 7 * u, y * size.Y + (1 - y * 2) * 7 * u);
                    Solid(corner - new Vector2(x * 8 * u, y * 2 * u), new(8 * u, 2 * u), finish.Trim);
                    Solid(corner - new Vector2(x * 2 * u, y * 8 * u), new(2 * u, 8 * u), finish.Trim);
                }
        }

        private void Tile(Vector2 at, Vector2 size, bool over, bool selected = false)
        {
            float u = Unit;
            Solid(at, size, finish.Dark);
            Solid(at, size - new Vector2(2 * u), over ? finish.Trim : finish.High);
            Solid(at, new(size.X, 2 * u), finish.Rail);
            Solid(at, new(2 * u, size.Y), finish.Rail);
            if (selected)
            {
                Fill(at + new Vector2(2 * u), size - new Vector2(4 * u), finish.Low, 144);
                Fill(at + new Vector2(2 * u), size - new Vector2(4 * u), finish.Aqua, 24);
            }
            if (over || selected) Border(at, size, 2 * u, over ? finish.Sun : finish.Aqua);
        }

        // The body below the title bar is the only input layer while the menu is open.
        // No covered game button can capture clicks, even on the frame the menu closes.
        public void Directory(bool debug, Func<NavItem, bool> enabled, List<string> pins)
        {
            float u = Unit, w = Width;
            var origin = Cursor;
            bool narrow = w < 570 * u;
            float pad = (narrow ? 10 : 22) * u;
            float offset = Math.Max(0, w - 1100 * u);
            float top = (narrow ? 3 : 16) * u;
            var at = origin + new Vector2(offset, top);
            w -= offset;
            float inner = w - 2 * pad;
            float groupWidth = narrow ? 0 : 112 * u;
            float gap = 9 * u, h = 45 * u;
            int cols = Math.Clamp((int)((inner - groupWidth + gap) / (213 * u + gap)), 1, 4);
            float col = (inner - groupWidth - (cols - 1) * gap) / cols;
            var panel = new Vector2(w, MathF.Max(120 * u, ImGui.GetContentRegionAvail().Y - top - 2 * u));
            Solid(origin, new(Width, panel.Y + top), finish.Dark);
            DotPaper(origin, new(Width, panel.Y + top));
            PanelFrame(at, panel, true);
            var heading = at + new Vector2(pad, (narrow ? 13 : 21) * u);
            Print(heading, "全部功能", Ink, inner < 224 * u ? 1 : 1.5f);
            var close = heading + new Vector2(inner - 94 * u, -6 * u);
            if (Hit("FoldMenu", close, new Vector2(94, 34) * u, out bool overClose)) nav.Close();
            Print(close + new Vector2(10, 9) * u, "收起菜单", overClose ? finish.Sun : finish.Sub);
            for (int i = 0; i < 6; ++i)
            {
                Solid(close + new Vector2(80 + 2 * i, 11 + 2 * i) * u, new(2 * u), overClose ? finish.Sun : finish.Sub);
                Solid(close + new Vector2(90 - 2 * i, 11 + 2 * i) * u, new(2 * u), overClose ? finish.Sun : finish.Sub);
            }
            var field = heading + new Vector2(0, 43 * u);
            ImGui.SetCursorScreenPos(field);
            ImGui.SetNextItemWidth(inner);
            if (nav.Focus)
            {
                nav.Focus = false;
                ImGui.SetKeyboardFocusHere();
            }
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(12, 13) * u);
            ImGui.PushStyleColor(ImGuiCol.FrameBg, Shade(finish.Low));
            ImGui.PushStyleColor(ImGuiCol.Text, Shade(Ink));
            ImGui.PushStyleColor(ImGuiCol.TextDisabled, Shade(finish.Sub));
            bool enter = ImGui.InputTextWithHint("###FindStar", "搜索游戏、设置或原版名称", ref nav.Query, 128, ImGuiInputTextFlags.EnterReturnsTrue);
            ImGui.PopStyleColor(3);
            ImGui.PopStyleVar();
            Border(field, new(inner, 42 * u), 2 * u, finish.Rail);
            if (ImGui.IsItemActive()) Border(field - new Vector2(4 * u), new(inner + 8 * u, 50 * u), 2 * u, finish.Sun);
            if (ImGui.IsKeyPressed(ImGuiKey.Escape)) nav.Close();
            var pos = field + new Vector2(0, 58 * u);
            if (string.IsNullOrWhiteSpace(nav.Query)) pos.Y += PinBar(pins, pos, inner, true);
            string? group = null;
            int index = 0;
            foreach (var entry in StarNavigation.Menu)
            {
                if (!StarNavigation.Match(entry, nav.Query, debug)) continue;
                if (group == null && enter) nav.Requested = entry.Key;
                if (group != StarNavigation.Section(entry))
                {
                    if (index > 0) pos.Y += h + gap;
                    if (group != null) pos.Y += 3 * u;
                    group = StarNavigation.Section(entry);
                    Print(pos + new Vector2(0, (narrow ? 5 : 14) * u), group, finish.Aqua);
                    if (narrow) pos.Y += 30 * u;
                    index = 0;
                }
                var cell = pos + new Vector2(groupWidth + index * (col + gap), 0);
                bool running = enabled(entry.Key);
                float extra = StarNavigation.AreaOf(entry.Key) >= 0 ? Math.Min(37 * u, col * .22f) : 0;
                var dims = new Vector2(col - extra, h);
                if (Hit("Entry" + entry.Key, cell, dims, out bool hover)) nav.Requested = entry.Key;
                if (ImGui.IsItemVisible())
                {
                    Tile(cell, new(col, h), hover);
                    Art(StarNavigation.Symbol(entry), cell + new Vector2(7, 6) * u, new(32 * u));
                    var label = Ellipsis(entry.Label, dims.X - (running ? 60 : 49) * u);
                    Print(cell + new Vector2(46, 14) * u, label, hover ? finish.Sun : Ink);
                    if (hover && label != entry.Label) ImGui.SetTooltip(entry.Label);
                    if (running) Solid(cell + new Vector2(dims.X - 12 * u, 18 * u), new(7 * u), finish.Aqua);
                }
                if (extra > 0) PinButton(entry, pins, cell + new Vector2(dims.X, 2 * u), new(extra - 2 * u, h - 4 * u), true);
                if (++index == cols) { index = 0; pos.Y += h + gap; }
            }
            if (index > 0) pos.Y += h + gap;
            if (group == null)
            {
                Print(pos + new Vector2(0, 8 * u), Ellipsis("没有匹配项，试试“培养”或“投篮”。", inner), finish.Sub);
                pos.Y += 32 * u;
            }
            JoinBelow(origin, pos.Y - origin.Y + 9 * u);
        }
    }
}
