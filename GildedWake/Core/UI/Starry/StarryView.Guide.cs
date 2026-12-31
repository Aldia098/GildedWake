using Dalamud.Bindings.ImGui;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private readonly record struct GuideBird(string Coat, string Rank, string Division, string Experience, string Training, float Done);

    private readonly record struct GuideNote(string First, string Value, string Other, string Detail);

    private sealed partial class StarryView
    {
        // The game font may omit both Unicode stars. Draw a 13-pixel, font-independent control.
        private static readonly string[] Badge =
        [
            "......#......", ".....###.....", ".....#o#.....", "....##o##....", "#####ooo#####",
            ".#ooooooooo#.", "..#ooooooo#..", "...#ooooo#...", "...#ooooo#...", "..#ooo#ooo#..",
            "..#oo#.#oo#..", "..#o#...#o#..", "..##.....##.."
        ];
        private static void PinStar(Vector2 center, bool saved, bool over)
        {
            float k = Math.Max(1, MathF.Round(Em / 14f));
            var at = new Vector2(MathF.Floor(center.X - 6.5f * k), MathF.Floor(center.Y - 6.5f * k));
            uint color = saved || over ? Gold : Muted;
            for (int y = 0; y < Badge.Length; y++)
                for (int x = 0; x < Badge[y].Length; x++)
                    if (Badge[y][x] == '#' || (saved && Badge[y][x] == 'o'))
                        Fill(at + new Vector2(x, y) * k, new(k), color);
        }

        // Landmarks and their hit rectangles use the same coordinate space as each map texture.
        public void Guide(List<string> pins, Func<NavItem, bool> enabled, int palette, bool panorama, Func<GuideBird> getBird, Func<string, GuideNote> describe)
        {
            float e = Em, w = Width;
            meterPalette = palette;
            bool wide = panorama && w >= 52 * e;
            bool stacked = wide || w < e * 46;
            var grid = wide ? WideAreas : Areas;
            float mapW = stacked ? w : MathF.Floor(Math.Min(w * .687f, w - 19 * e));
            float mapH = MathF.Round(mapW * (wide ? 200f / 584 : .7f));
            var start = Cursor;
            start.Y += PinBar(pins, start, w, false);
            var mapSize = new Vector2(mapW, mapH);
            var panel = start + (stacked ? new Vector2(0, mapH) : new Vector2(mapW, 0));
            float panelW = stacked ? w : w - mapW;
            Fill(start, mapSize, Night);
            Art(wide ? $"wide{palette}" : $"floor{palette}", start, mapSize);
            Art(wide ? "glow-wide" : "glow", start, mapSize, frame: StageFrame);
            var scale = mapSize / (wide ? new Vector2(584, 200) : new Vector2(400, 280));
            int hover = -1;
            for (int i = 0; i < grid.Length; ++i)
            {
                var z = grid[i];
                var a = start + new Vector2(z.X - z.Rx, z.Y - z.Ry) * scale;
                var size = new Vector2(2 * z.Rx, 2 * z.Ry) * scale;
                if (Hit("Zone" + z.Id, a, size, out bool over)) nav.Area = i;
                if (over) hover = i;
            }
            for (int i = 0; i < grid.Length; i++)
            {
                var z = grid[i];
                bool selected = nav.Area == i, over = hover == i;
                float radius = z.Rx * scale.X;
                float width = Math.Min(2 * radius, Measure(z.Name) + e);
                // A number remains legible even when a 5-character label cannot fit at the chosen font size.
                string caption = width >= Measure(z.Name) + .36f * e ? z.Name : (i + 1).ToString();
                float height = Math.Min(e * 1.42f, z.Ry * scale.Y);
                var center = start + new Vector2(z.X, z.Base) * scale;
                center.Y = Math.Min(center.Y, start.Y + (z.Y + z.Ry) * scale.Y - height * .5f);
                var size = new Vector2(width, height);
                var corner = center - size * .5f;
                Fill(corner + new Vector2(0, 2), size, 0x0A0917, 220);
                Fill(corner, size, selected ? Gold : over ? 0x6A4432u : 0x121324u, selected || over ? (byte)255 : (byte)214);
                if (selected || over) Box(corner, size, selected ? 0xFFF0ABu : Gold);
                Center(corner, size, caption, selected ? 0x361912u : Ink);
                if (selected || over)
                {
                    var top = start + new Vector2(z.X, z.Y - z.Ry) * scale;
                    top.Y += Math.Min(4 * scale.Y, 5);
                    float step = Math.Max(1, MathF.Round(e / 8));
                    for (int j = 0; j < 4; j++)
                    {
                        float length = (7 - j * 2) * step;
                        var point = top + new Vector2(-length / 2, j * step);
                        Fill(point + new Vector2(0, 2), new(length, step), Night);
                        Fill(point, new(length, step), selected ? 0xFFF0A6u : Ink);
                    }
                }
                if (over && caption != z.Name) ImGui.SetTooltip(z.Name);
            }
            var chosen = grid[nav.Area];
            float pad = Math.Min(e, panelW * .04f);
            float column = wide ? Math.Max(15.6f * e, panelW * .24f) : panelW;
            float innerW = column - 2 * pad, titleHeight = 3.45f * e;
            bool race = chosen.Id == "race";
            bool picture = !wide && chosen.Links.Length < 4;
            float artH = picture ? Math.Min(innerW * (race ? 58f / 218 : 54f / 140), 7.8f * e) : 0;
            float summary = race ? e * 6.55f : picture || wide ? e * 4.95f : 0;
            float rowH = 3.97f * e;
            float minH = titleHeight + artH + summary + rowH * chosen.Links.Length + pad;
            float sideH = wide ? e * 10.6f : stacked ? minH : Math.Max(minH, mapH);
            Fill(panel, new(panelW, sideH), Panel);
            DotPaper(panel, new(panelW, sideH));
            Inlay(panel, new(panelW, sideH), Line);
            Fill(panel, stacked ? new(panelW, 1) : new(1, sideH), Line);
            if (!stacked && sideH > mapH) Fill(start + new Vector2(0, mapH), new(mapW, sideH - mapH), Night);
            var left = panel + new Vector2(pad, 0);
            var name = mapW < 23 * e ? $"{nav.Area + 1}  {chosen.Name}" : chosen.Name;
            var titleScale = innerW < 14 * e ? 1.05f : 1.23f;
            Label(left + new Vector2(0, 1.05f * e), Ellipsis(name, innerW / titleScale), Gold, titleScale);
            var pos = left + new Vector2(0, titleHeight);
            if (picture)
            {
                var bounds = new Vector2(innerW, artH);
                if (race) RaceStrip(pos, bounds, false);
                else Painting(chosen.Links[0].Key, pos, bounds);
                pos.Y += artH;
            }
            if (race || picture || wide)
            {
                void Pair(float shift, string a, string b, uint color)
                {
                    float inset = wide && !race ? MathF.Ceiling(e * .70f) : 0;
                    var row = pos + new Vector2(inset, e * shift);
                    if (inset > 0)
                        Fill(row - new Vector2(inset, e * .38f), new(innerW, 1.76f * e), Night);
                    float room = innerW - 2 * inset;
                    var value = Ellipsis(b, room * .65f);
                    var valueWidth = Measure(value);
                    Label(row, Ellipsis(a, room - valueWidth - .48f * e), color);
                    Label(row + new Vector2(room - valueWidth, 0), value, inset > 0 ? Mint : color);
                }
                if (!race)
                {
                    var note = describe(chosen.Id);
                    Pair(1.04f, note.First, note.Value, Ink);
                    Pair(3.08f, note.Other, note.Detail, Muted);
                }
                else
                {
                    var bird = getBird();
                    Pair(.86f, bird.Coat, bird.Rank, Ink);
                    if (bird.Experience.Length > 0)
                    {
                        Pair(2.62f, "等级经验", bird.Experience, Muted);
                        Gauge(pos + new Vector2(0, e * 3.86f), new(innerW, .8f * e), ExperienceMeter, bird.Done * 100);
                        Pair(5.05f, bird.Division, bird.Training, Muted);
                    }
                }
            }
            pos.Y += summary;
            int count = chosen.Links.Length;
            int cols = wide ? Math.Min(count, 3) : 1;
            float gap = e * .78f;
            float cellW = wide ? (w - column - 2 * pad - gap * (cols - 1)) / cols : innerW;
            var origin = pos;
            if (wide)
            {
                var rule = panel + new Vector2(column, pad);
                for (float j = 0; j < sideH - pad * 2; j += e * .65f)
                    Fill(rule + new Vector2(0, j), new(1, e * .32f), Line);
                origin = panel + new Vector2(column + pad, (sideH - rowH * ((count + cols - 1) / cols)) / 2);
            }
            for (int i = 0; i < count; ++i)
            {
                var link = chosen.Links[i];
                var entry = StarNavigation.Find(link.Key);
                pos = origin + new Vector2((i % cols) * (cellW + gap), (i / cols) * rowH);
                float starWidth = Math.Min(2.12f * e, cellW * .23f);
                var size = new Vector2(cellW - starWidth, rowH);
                if (Hit("Place" + link.Key, pos, size, out bool over)) nav.Requested = link.Key;
                if (ImGui.IsItemVisible())
                {
                    if (over) Fill(pos, size, Ocean);
                    Fill(pos, new(cellW, 1), Line);
                    if (wide && i + cols >= count) Fill(pos + new Vector2(0, rowH), new(cellW, 1), Line);
                    float offset = wide && count == 1 ? rowH * 2.5f : 0;
                    if (offset > 0)
                        Painting(entry.Key, pos + new Vector2(0, .17f * e), new(offset, rowH - .34f * e));
                    var iconPos = pos + new Vector2(offset, 0);
                    float artW = 2.45f * e;
                    var logo = iconPos + new Vector2(1.48f * e - artW * .5f, (rowH - artW) * .5f);
                    Art(StarNavigation.Symbol(entry), logo, new(artW));
                    bool on = enabled(link.Key);
                    float room = size.X - offset - (on ? 4.20f : 3.35f) * e;
                    string main = Ellipsis(entry.Label, room);
                    string hint = Ellipsis(link.Tip, room);
                    Label(iconPos + new Vector2(3.1f, .79f) * e, main, over ? Gold : Ink);
                    Label(iconPos + new Vector2(3.1f, 2.13f) * e, hint, Muted);
                    if (on) Fill(pos + new Vector2(size.X - .80f * e, (rowH - .5f * e) * .5f), new(.5f * e), Mint);
                    if (over && (main != entry.Label || hint != link.Tip)) ImGui.SetTooltip($"{entry.Label}   {link.Tip}");
                }
                PinButton(entry, pins, pos + new Vector2(size.X, 1), new(starWidth, rowH - 2), false);
                pos.Y += rowH;
            }
            if (!wide) Fill(pos, new(innerW, 1), Line);
            Advance(start, (stacked ? mapH : 0) + sideH);
        }

        public void GuideFooter(string heading, string name, string remaining, float progress, bool running)
        {
            float e = Em, w = Width, h = 2.25f * e;
            var start = Cursor;
            float gap = e * .38f;
            float unit = Math.Min(6.5f * e, (w - 2 * gap) / 2.86f);
            float actions = 2.86f * unit + 2 * gap;
            bool wrapped = w < actions + e * 24;
            float total = (wrapped ? 2.15f * e : 0) + h + .82f * e;
            Fill(start, new(w, total), Panel);
            Fill(start, new(w, 1), Line);
            var corner = start + new Vector2(.45f * e, .51f * e);
            Art("clock", corner + new Vector2(0, .38f * e), new(1.25f * e));
            var label = corner + new Vector2(1.79f, .49f) * e;
            float available = (wrapped ? w : w - actions) - e * 2.95f;
            var clock = Ellipsis(remaining, available * .54f);
            var title = Ellipsis(heading + "  " + name, available - Measure(clock) - .68f * e);
            Label(label, title);
            Label(label + new Vector2(Measure(title) + .68f * e, 0), clock, Gold);
            var buttons = start + new Vector2(w - actions, total - h - .36f * e);
            if (ActionButton("Schedule", buttons, new(.86f * unit, h), "时间表")) nav.Requested = NavItem.Timeline;
            buttons.X += .86f * unit + gap;
            if (ActionButton("Plan", buttons, new(unit, h), "巡回安排")) nav.Requested = NavItem.GateRunner;
            buttons.X += unit + gap;
            if (ActionButton("Tour", buttons, new(unit, h), running ? "停止巡回" : "开始巡回", !running, running)) nav.ToggleTour = true;
            Fill(start, new(w * Math.Clamp(progress, 0f, 1f), 1), Gold);
            Advance(start, total);
        }
    }
}
