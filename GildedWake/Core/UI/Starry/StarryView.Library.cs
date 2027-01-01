using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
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

        private void Tile(Vector2 at, Vector2 size, bool over, bool selected = false, bool cabinet = false)
        {
            float u = Unit;
            if (over || selected)
            {
                Solid(at, size, finish.Base);
                Fill(at, size, finish.Aqua, 31);
                if (cabinet)
                {
                    DotPaper(at, size, true);
                    if (selected)
                    {
                        var corner = at + new Vector2(6 * u);
                        Solid(corner, new Vector2(9, 3) * u, finish.Aqua);
                        Solid(corner, new Vector2(6, 6) * u, finish.Aqua);
                        Solid(corner, new Vector2(3, 9) * u, finish.Aqua);
                    }
                }
                Solid(at + new Vector2(0, size.Y - 4 * u), new(size.X, 4 * u), finish.Dark);
                Border(at, size, 2 * u, finish.Aqua);
                return;
            }
            Solid(at, size, finish.Dark);
            Solid(at, size - new Vector2(2, 3) * u, cabinet ? finish.Card : finish.High);
            if (cabinet) DotPaper(at, size, true);
            Solid(at, new(size.X, 2 * u), finish.Rail);
            Solid(at, new(2 * u, size.Y), finish.Rail);
        }

#if STARRY_TEST
        internal (Vector2 Position, Vector2 Size) DirectoryRect { get; private set; }
#endif

        // Dialog metrics follow .library in interactions.css. Only the results can
        // scroll. The outer frame and both controls stay at the same screen position.
        public void Directory(bool debug, Func<NavItem, bool> enabled, List<string> pins)
        {
            if (!nav.Library) return;
            float u = Unit;
            // Centre against the whole window. The visible body is asymmetric
            // (title, running status, pinned footer and page scrollbar).
            float viewport = frameSize.X / u;
            float rail = MathF.Round(10 * u);
            float availableWidth = frameSize.X - 2 * rail;
            float clearance = MathF.Min(pageOrigin.Y - frameAt.Y - rail, (frameSize.Y - 120 * u) / 2);
            float availableHeight = MathF.Min(frameSize.Y * .93f, frameSize.Y - 2 * clearance);
            bool narrow = viewport <= 815;
            float pad = (narrow ? 12 : 22) * u;
            float w = MathF.Round(MathF.Min(1100 * u, Math.Min(.96f * frameSize.X, availableWidth - 16 * u)));
            float inner = w - 2 * pad;
            int cols = viewport > 1050 ? 4 : viewport > 710 ? 3 : viewport > 480 ? 2 : 1;
            // At minimum height, keep the search field, dismiss button and one full
            // result reachable even when the running-task strip takes up a row.
            bool shortPanel = availableHeight < 220 * u;
            float top = (shortPanel ? 10 : narrow ? 14 : 23) * u;
            float listTop = top + (shortPanel ? 50 : 100) * u;
            // Size against the unfiltered list so typing never moves the search box.
            int rows = 0, sections = 0, colIndex = 0;
            string? previous = null;
            foreach (var item in StarNavigation.Menu)
            {
                if (!StarNavigation.Match(item, "", debug)) continue;
                string section = StarNavigation.Section(item);
                if (section != previous) { sections++; colIndex = 0; previous = section; }
                if (colIndex++ % cols == 0) rows++;
            }
            float desired = listTop + (rows * 54 + (narrow ? 33 : 3) * sections + 11) * u;
            if (pins.Count != 0) desired += MathF.Ceiling(pins.Count * 160 * u / inner) * 36 * u;
            float h = MathF.Floor(Math.Min(availableHeight, desired));
            var panel = new Vector2(w, h);
            var at = Centred(panel);
            var border = new Vector2(MathF.Ceiling(7 * u));
            ImGui.SetCursorScreenPos(at - border);
            using var surface = ImRaii.PushColor(ImGuiCol.ChildBg, Vector4.Zero);
            using var layer = ImRaii.Child("###StarLibrary", panel + border * 2, false,
                ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
            if (!layer) return;
            ShadePage();
#if STARRY_TEST
            DirectoryRect = (at, panel);
#endif
            Border(at - new Vector2(7 * u), panel + new Vector2(14 * u), 2 * u, finish.Dark);
            Border(at - new Vector2(5 * u), panel + new Vector2(10 * u), 2 * u, finish.Trim);
            Solid(at - new Vector2(3 * u), panel + new Vector2(6 * u), finish.Base);
            DotPaper(at, panel);
            Border(at, panel, 2 * u, finish.Rim);
            var heading = at + new Vector2(pad, top);
            if (!shortPanel) Print(heading, "全部功能", Ink, inner < 224 * u ? 1 : 22f / 16, tracking: .03f);
            float closeWidth = (shortPanel ? 34 : 94) * u;
            var close = heading + new Vector2(inner - closeWidth, (shortPanel ? 4 : -6) * u);
            if (ButtonHit("FoldMenu", ref close, new Vector2(closeWidth, 34 * u), out bool overClose)) nav.Close();
            uint dismiss = overClose ? finish.Aqua : finish.Sub;
            if (!shortPanel) Print(close + new Vector2(7, 9) * u, "收起菜单", dismiss, 15f / 16);
            else if (overClose) ImGui.SetTooltip("收起菜单");
            float crossX = shortPanel ? 11 : 80;
            for (int i = 0; i < 6; ++i)
            {
                Solid(close + new Vector2(crossX + 2 * i, 11 + 2 * i) * u, new(2 * u), dismiss);
                Solid(close + new Vector2(crossX + 10 - 2 * i, 11 + 2 * i) * u, new(2 * u), dismiss);
            }
            var field = heading + new Vector2(0, shortPanel ? 0 : 42 * u);
            float fieldWidth = inner - (shortPanel ? 42 * u : 0);
            ImGui.SetCursorScreenPos(field);
            ImGui.SetNextItemWidth(fieldWidth);
            bool opening = nav.Focus;
            if (opening)
            {
                nav.Focus = false;
                ImGui.SetKeyboardFocusHere();
            }
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(12, 13) * u);
            ImGui.PushStyleColor(ImGuiCol.FrameBg, Shade(finish.Low));
            ImGui.PushStyleColor(ImGuiCol.Text, Shade(Ink));
            ImGui.PushStyleColor(ImGuiCol.TextDisabled, Shade(finish.Sub));
            string queryBefore = nav.Query;
            string hint = fieldWidth < 225 * u ? "搜索功能" : "搜索游戏、设置或原版名称";
            bool enter = ImGui.InputTextWithHint("###FindStar", hint, ref nav.Query, 128, ImGuiInputTextFlags.EnterReturnsTrue);
            ImGui.PopStyleColor(3);
            ImGui.PopStyleVar();
            Border(field, new(fieldWidth, 42 * u), 2 * u, finish.Rail);
            if (ImGui.IsItemActive()) Border(field - new Vector2(4 * u), new(fieldWidth + 8 * u, 50 * u), 2 * u, finish.Sun);
            if (ImGui.IsKeyPressed(ImGuiKey.Escape)) nav.Close();
            var list = at + new Vector2(pad, listTop);
            float room = Math.Max(1, h - listTop - 10 * u);
            ImGui.SetCursorScreenPos(list);
            using var paper = ImRaii.PushColor(ImGuiCol.ChildBg, Vector4.Zero);
            using var noGap = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, Vector2.Zero);
            using var results = ImRaii.Child("###GuideDirectoryResults", new Vector2(inner, room), false);
            if (!results) return;
            if (opening || nav.Query != queryBefore) ImGui.SetScrollY(0);
            DirectoryItems(enter, narrow, cols, debug, enabled, pins);
        }

        private void DirectoryItems(bool enter, bool narrow, int cols, bool debug,
            Func<NavItem, bool> enabled, List<string> pins)
        {
            // ImGui already subtracts a visible scrollbar from the content width.
            // A second reserve here shifted the whole grid to the left.
            float u = Unit, inner = Width;
            float groupWidth = narrow ? 0 : 112 * u;
            bool showSections = !narrow || ImGui.GetContentRegionAvail().Y >= 76 * u;
            float gap = 9 * u, h = 45 * u, across = 10 * u;
            float col = (inner - groupWidth - (cols - 1) * across) / cols;
            var origin = Cursor;
            var pos = origin;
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
                    if (showSections)
                    {
                        Print(pos + new Vector2(0, (narrow ? 5 : 14) * u), group, finish.Aqua);
                        if (narrow) pos.Y += 30 * u;
                    }
                    index = 0;
                }
                var cell = pos + new Vector2(groupWidth + index * (col + across), 0);
                bool running = enabled(entry.Key);
                float extra = StarNavigation.AreaOf(entry.Key) >= 0 ? Math.Min(37 * u, col * .22f) : 0;
                var dims = new Vector2(col - extra, h);
                var target = cell;
                if (ButtonHit("Entry" + entry.Key, ref cell, dims, out bool hover)) nav.Requested = entry.Key;
                if (ImGui.IsItemVisible())
                {
                    Tile(target, new(col, h), false);
                    if (hover)
                    {
                        Solid(cell, dims, finish.Inner);
                        Border(cell, dims, 2 * u, finish.Sun);
                    }
                    HoverArt(StarNavigation.Symbol(entry), cell + new Vector2(7, 6) * u, new(32 * u), hover);
                    var label = Ellipsis(entry.Label, (dims.X - (running ? 60 : 49) * u) * 16 / 15);
                    Print(cell + new Vector2(46, 15) * u, label, hover ? finish.Sun : Ink, 15f / 16);
                    if (hover && label != entry.Label) ImGui.SetTooltip(entry.Label);
                    if (running) Solid(cell + new Vector2(dims.X - 12 * u, 18 * u), new(7 * u), finish.Aqua);
                }
                if (extra > 0) PinButton(entry, pins, target + new Vector2(dims.X, 2 * u), new(extra - 2 * u, h - 4 * u), true);
                if (++index == cols) { index = 0; pos.Y += h + gap; }
            }
            if (index > 0) pos.Y += h + gap;
            if (group == null)
            {
                Print(pos + new Vector2(0, 8 * u), Ellipsis("没有匹配项，试试“培养”或“投篮”。", inner), finish.Sub);
                pos.Y += 32 * u;
            }
            // Avoid a trailing gutter pushing the last row above a one-row viewport.
            Advance(origin, pos.Y - origin.Y - (group == null ? 0 : gap));
        }
    }
}
