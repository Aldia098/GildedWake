using Dalamud.Bindings.ImGui;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private readonly record struct GuideBird(string Coat, string Rank, string Division, string Experience, string Training, float Done, uint? Colour = null);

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
        private void PinStar(Vector2 center, bool saved, bool over)
        {
            float k = Math.Max(1, 18 * Unit / 13f);
            var at = new Vector2(MathF.Floor(center.X - 6.5f * k), MathF.Floor(center.Y - 6.5f * k));
            uint color = saved || over ? finish.Sun : 0x9083A7;
            for (int y = 0; y < Badge.Length; y++)
                for (int x = 0; x < Badge[y].Length; x++)
                    if (Badge[y][x] == '#' || (saved && Badge[y][x] == 'o'))
                        Solid(at + new Vector2(x, y) * k, new(k), color);
        }

        private void LandmarkMarker(Vector2 center, float width)
        {
            float u = Math.Clamp(width / 400, Unit, 2 * Unit);
            int phase = Calm ? 0 : 3 - Math.Abs((int)(Clock / 300 % 6) - 3);
            var at = Vector2.Round(center - new Vector2(6, 3 + .8f * phase) * u);
            for (int i = 0; i < 5; i++)
            {
                int inset = i switch { 0 or 1 => 0, 2 => 2, 3 => 4, _ => 5 };
                Solid(at + new Vector2(inset - 1, i * 2 - 1) * u, new Vector2(14 - inset * 2, 4) * u, finish.Dark);
            }
            Solid(at, new Vector2(12, 2) * u, 0xFFF5C9);
            Solid(at + new Vector2(0, 2) * u, new Vector2(12, 2) * u, 0xFFCF60);
            Solid(at + new Vector2(2, 4) * u, new Vector2(8, 2) * u, 0xFFCF60);
            Solid(at + new Vector2(4, 6) * u, new Vector2(4, 2) * u, 0xE6833C);
            Solid(at + new Vector2(5, 8) * u, new Vector2(2, 2) * u, 0xE6833C);
        }

        private void Map(Vector2 start, Vector2 mapSize, int palette, bool wide)
        {
            var grid = wide ? WideAreas : Areas;
            var scale = mapSize / (wide ? new Vector2(584, 200) : new Vector2(400, 280));
            float u = Unit;
            Art(wide ? $"wide{palette}" : $"floor{palette}", start, mapSize);
            Art(wide ? "glow-wide" : "glow", start, mapSize, frame: StageFrame);
            Border(start, mapSize, 2 * u, finish.Dark);
            Corners(start + new Vector2(7 * u), mapSize - new Vector2(14 * u), 12 * u, 2 * u);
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
                bool selected = nav.Area == i, over = hover == i, hot = selected || over;
                float maxWidth = 2 * z.Rx * scale.X;
                float factor = Math.Clamp(mapSize.X * .0213f / Em, .75f, 1.125f);
                if (wide) factor = Math.Min(factor, 1.06f);
                factor = Math.Min(factor, maxWidth / (Measure(z.Name) + .55f * Em));
                string caption = factor < .67f ? (i + 1).ToString() : z.Name;
                factor = Math.Max(.75f, factor);
                float font = factor * Em;
                var size = new Vector2(MathF.Round(Math.Min(maxWidth, (Measure(caption) + 1.22f * Em) * factor)),
                    MathF.Round(Math.Min(font * 1.56f, z.Ry * scale.Y)));
                var center = start + new Vector2(z.X, z.Base) * scale;
                center.Y = Math.Min(center.Y + size.Y * .16f, start.Y + (z.Y + z.Ry) * scale.Y - size.Y * .5f);
                Vector2 corner = Vector2.Round(center - size * .5f);
                float step = MathF.Max(1, MathF.Round(2 * u));
                uint bg = hot ? finish.Sun : finish.Dark;
                Solid(corner + new Vector2(0, step), size - new Vector2(0, step * 2), bg);
                Solid(corner + new Vector2(step, 0), size - new Vector2(2 * step, 0), bg);
                if (hot) Solid(corner + new Vector2(step, 0), new(size.X - 2 * step, step), 0xFFF5B1);
                Solid(corner + new Vector2(step, size.Y - step), new(size.X - 2 * step, step), hot ? finish.Edge : finish.Trim);
                Print(corner + (size - new Vector2(Measure(caption) * factor, font)) / 2,
                    caption, hot ? 0x311830u : Ink, factor, !hot);
                if (selected)
                {
                    float offset = wide ? .02f : z.Id switch
                    {
                        "race" => .09f, "gate" => -.12f, "arcade" or "triad" or "lotto" => -.04f, _ => .10f
                    };
                    float y = Math.Max(10 * u, (z.Y - z.Ry + offset * 2 * z.Ry) * scale.Y);
                    LandmarkMarker(start + new Vector2(z.X * scale.X, y), mapSize.X);
                }
                if (over && caption != z.Name) ImGui.SetTooltip(z.Name);
            }
        }

        private static float FooterHeight(float w) => Unit * (w < 638 * Unit ? 98 : 67);

        // The map never stretches vertically. Leave spare space evenly above and below
        // it, with the event strip at the bottom, as in the preview's .map-holder.
        public void Guide(List<string> pins, Func<NavItem, bool> enabled, int palette, bool panorama, Func<GuideBird> getBird, Func<string, GuideNote> describe)
        {
            float u = Unit, w = Width;
            meterPalette = palette;
            bool wide = panorama && w >= 899 * u;
            bool stacked = wide || w < 899 * u;
            float mapW = stacked ? w : MathF.Round(Math.Min(w * (800f / 1166), w - 308 * u));
            float mapH = MathF.Round(mapW * (wide ? 200f / 584 : .7f));
            var origin = Cursor;
            float savedHeight = PinBar(pins, origin, w, false);
            var start = origin + new Vector2(0, savedHeight);
            float available = ImGui.GetContentRegionAvail().Y + Cursor.Y - start.Y - FooterHeight(w);
            // A wide guide has three rows of links in the busiest district.
            var chosen = Areas[nav.Area];
            int count = chosen.Links.Length;
            bool race = chosen.Id == "race";
            bool picture = !wide && count < 4;
            float panelW = stacked ? w : w - mapW;
            float pad = (wide ? 18 : panelW < 340 * u ? 16 : 23) * u;
            float divide = (stacked ? 0 : 2 * u);
            float column = wide ? Math.Clamp(w * .242f, 244 * u, 305 * u) : panelW;
            float innerW = column - 2 * pad - divide;
            float titleH = (wide ? 57 : panelW < 340 * u ? 57 : 70) * u;
            float artH = picture ? MathF.Round(Math.Min(innerW * (race ? .356f : .414f), (race ? 112 : 142) * u)) : 0;
            float infoH = race ? (wide ? 104 : 130) * u : picture || wide ? 94 * u : 0;
            float gap = 6 * u;
            int cols = wide ? Math.Min(count, 3) : 1;
            int rows = (count + cols - 1) / cols;
            float rowH = (wide && rows == 3 ? 55 : 63) * u;
            float listH = rows * (rowH + gap) - gap;
            float contentH = titleH + artH + infoH;
            float minimum = wide ? MathF.Max(contentH, listH) + 17 * u : contentH + listH + 15 * u;
            float sideH = stacked ? Math.Max(minimum, available - mapH) : Math.Max(minimum, Math.Max(mapH, available));
            var mapArea = new Vector2(mapW, stacked ? mapH : sideH);
            Solid(start, mapArea, finish.Low);
            float frameGap = MathF.Floor((mapArea.Y - mapH) / 2);
            if (frameGap > 0)
            {
                DotPaper(start, new(mapW, frameGap));
                DotPaper(start + new Vector2(0, frameGap + mapH), new(mapW, frameGap));
            }
            Map(start + new Vector2(0, frameGap), new(mapW, mapH), palette, wide);
            var panel = start + (stacked ? new Vector2(0, mapH) : new Vector2(mapW, 0));
            Solid(panel, new(panelW, sideH), finish.Card);
            DotPaper(panel, new(panelW, sideH));
            void Rule(float x, float weight, uint color)
            {
                Solid(panel + (stacked ? new Vector2(0, x * u) : new Vector2(x * u, 0)),
                    stacked ? new(panelW, weight * u) : new(weight * u, sideH), color);
            }
            Rule(0, 2, finish.Rim);
            Rule(2, 3, stacked ? finish.Trim : finish.Dark);
            if (!stacked) Rule(5, 2, finish.Trim);
            var left = panel + new Vector2(pad + divide, wide ? Math.Max(4 * u, (sideH - contentH) / 2) : 0);
            var title = left + new Vector2(0, titleH * .5f);
            Gem(title - new Vector2(0, 8 * u));
            float labelScale = innerW < 215 * u ? 1.19f : 1.5f;
            string name = mapW < 23 * Em ? $"{nav.Area + 1}  {chosen.Name}" : chosen.Name;
            Print(title + new Vector2(19 * u, -Em * labelScale / 2), Ellipsis(name, (innerW - 19 * u) / labelScale), finish.Sun, labelScale);
            var pos = left + new Vector2(0, titleH);
            if (picture)
            {
                var bounds = new Vector2(innerW, artH);
                if (race) RaceStrip(pos, bounds, false);
                else Painting(chosen.Links[0].Key, pos, bounds);
                pos.Y += artH;
            }
            if (race || picture || wide)
            {
                void Pair(float dy, string a, string b, uint c1, uint c2, float scale, float leading = 0)
                {
                    float inset = race ? 0 : 11 * u;
                    var row = pos + new Vector2(inset, u * dy);
                    if (!race) Solid(row - new Vector2(inset, 8 * u), new(innerW, 31 * u), finish.Low);
                    float room = innerW - 2 * inset;
                    var value = Ellipsis(b, room * .65f / scale);
                    var valueWidth = FaceWidth(value, scale);
                    Print(row + new Vector2(leading, 0), Ellipsis(a, (room - valueWidth - 7 * u - leading) / scale), c1, scale, false);
                    Print(row + new Vector2(room - valueWidth, 0), value, c2, scale, false);
                }
                if (!race)
                {
                    var note = describe(chosen.Id);
                    Pair(16, note.First, note.Value, finish.Sub, finish.Aqua, 15f / 16);
                    Pair(55, note.Other, note.Detail, finish.Sub, finish.Aqua, 15f / 16);
                }
                else
                {
                    var bird = getBird();
                    float first = wide ? 3 : 18;
                    if (bird.Colour is { } color)
                    {
                        var square = pos + new Vector2(0, (first - 2) * u);
                        Solid(square, new(19 * u), color);
                        Border(square, new(19 * u), u, finish.Rail);
                    }
                    Pair(first, bird.Coat, bird.Rank, Ink, Ink, .94f, bird.Colour.HasValue ? 26 * u : 0);
                    if (bird.Experience.Length > 0)
                    {
                        Pair(first + 30, "等级经验", bird.Experience, Ink, finish.Sun, .875f);
                        Gauge(pos + new Vector2(0, u * (first + 50)), new(innerW, 13 * u), ExperienceMeter, bird.Done * 100);
                        Pair(first + 76, bird.Division, bird.Training, finish.Sub, finish.Sub, .875f);
                    }
                }
            }
            float cellW = wide ? (w - column - 2 * pad - gap * (cols - 1)) / cols : innerW;
            var from = wide ? panel + new Vector2(column + pad, (sideH - listH) / 2) : left + new Vector2(0, contentH);
            if (wide)
            {
                var rule = panel + new Vector2(column, pad);
                for (float j = 0; j < sideH - 2 * pad; j += 10 * u)
                    Solid(rule + new Vector2(0, j), new(u, 5 * u), finish.Rail);
            }
            for (int i = 0; i < count; ++i)
            {
                var link = chosen.Links[i];
                var entry = StarNavigation.Find(link.Key);
                pos = Vector2.Round(from + new Vector2((i % cols) * (cellW + gap), (i / cols) * (rowH + gap)));
                float starWidth = Math.Min(36 * u, cellW * .2f);
                var size = new Vector2(cellW - starWidth, rowH);
                if (Hit("Place" + link.Key, pos, size, out bool over)) nav.Requested = link.Key;
                if (ImGui.IsItemVisible())
                {
                    var bounds = new Vector2(cellW, rowH);
                    bool on = enabled(link.Key);
                    Ticket(pos, bounds, over, on);
                    float offset = wide && count == 1 ? rowH * 2.5f : 0;
                    if (offset > 0)
                        Painting(entry.Key, pos + new Vector2(2, 3) * u, new(offset - 2 * u, rowH - 6 * u));
                    var iconPos = pos + new Vector2(offset, 0);
                    bool tiny = cellW < 236 * u;
                    float icon = (tiny ? 31 : 40) * u;
                    float indent = icon + (tiny ? 13 : 24) * u;
                    var logo = iconPos + new Vector2((tiny ? 7 : 12) * u, (rowH - icon) * .5f);
                    Art(StarNavigation.Symbol(entry), logo, new(icon));
                    float room = size.X - offset - indent - 4 * u;
                    float textScale = tiny ? .925f : 1.0625f, hintScale = tiny ? .8125f : .875f;
                    string main = Ellipsis(entry.Label, room / textScale);
                    string hint = Ellipsis(link.Tip, room / hintScale);
                    Print(iconPos + new Vector2(indent, rowH * .5f - 19 * u), main, over ? finish.Sun : Ink, textScale);
                    Print(iconPos + new Vector2(indent, rowH * .5f + 6 * u), hint, finish.Sub, hintScale);
                    if (over && (main != entry.Label || hint != link.Tip)) ImGui.SetTooltip($"{entry.Label}   {link.Tip}");
                }
                PinButton(entry, pins, pos + new Vector2(size.X, u), new(starWidth, rowH - 2 * u), false);
            }
            JoinBelow(origin, savedHeight + (stacked ? mapH : 0) + sideH);
        }

        private void Ticket(Vector2 at, Vector2 size, bool over, bool on)
        {
            float u = Unit;
            Solid(at, size, over ? finish.High : finish.Base);
            Border(at, size, u, over ? finish.Sun : finish.Thin);
            Solid(at + new Vector2(u, u), new(2 * u, size.Y - 2 * u), over ? finish.Sun : on ? finish.Aqua : finish.Trim);
            Solid(at + new Vector2(u, u), new(size.X - 2 * u, u), finish.Trim);
            Solid(at + new Vector2(u, size.Y - 3 * u), new(size.X - 2 * u, 2 * u), finish.Dark);
        }

        private bool TextLink(string id, string label, Vector2 at, Vector2 size)
        {
            bool click = Hit(id, at, size, out bool hover);
            float scale = Math.Min(1, size.X / (Measure(label) + 4 * Unit));
            Print(at + (size - new Vector2(FaceWidth(label, scale), Em * scale)) * .5f, label, hover ? finish.Aqua : Ink, scale);
            return click;
        }

        private bool GoldKey(string id, string label, Vector2 at, Vector2 size, bool stop)
        {
            bool click = Hit(id, at, size, out bool hover);
            float u = Unit;
            bool down = ImGui.IsItemActive();
            if (down) at.Y += 2 * u;
            Solid(at + new Vector2(0, 3 * u), size, finish.Dark);
            Solid(at, size, stop ? (hover ? 0xA73953u : 0x742D42u) : hover ? 0xFFE89Du : finish.Sun);
            Solid(at + new Vector2(0, .5f * size.Y), new(size.X, .5f * size.Y), stop ? 0x69273Bu : hover ? finish.Sun : 0xF1BC68);
            Solid(at, new(size.X, 2 * u), stop ? 0xFF9791u : 0xFFF0AFu);
            Solid(at, new(2 * u, size.Y - 4 * u), stop ? 0xFF9791u : 0xFFF0AFu);
            Solid(at + new Vector2(0, size.Y - 4 * u), new(size.X, 4 * u), stop ? 0x49202Du : finish.Edge);
            Solid(at + new Vector2(size.X - 2 * u, 2 * u), new(2 * u, size.Y - 6 * u), stop ? 0x49202Du : 0xD89D54);
            float scale = Math.Min(1.0625f, (size.X - 8 * u) / Math.Max(1, Measure(label)));
            Print(at + (size - new Vector2(FaceWidth(label, scale), Em * scale)) / 2 - new Vector2(0, u), label,
                stop ? Ink : 0x311830u, scale, false);
            return click;
        }

        public void GuideFooter(string heading, string name, string remaining, bool running)
        {
            float u = Unit, w = Width, h = FooterHeight(w);
            var start = Cursor;
            bool wrapped = w < 638 * u;
            Solid(start, new(w, h), finish.Inner);
            Solid(start, new(w, 2 * u), finish.Rim);
            Solid(start + new Vector2(0, 2 * u), new(w, 3 * u), finish.Trim);
            Solid(start + new Vector2(0, h - 3 * u), new(w, 3 * u), finish.Base);
            float pad = (wrapped ? 10 : 18) * u;
            float factor = MathF.Min(u, (w - 2 * pad) / 283);
            float x = w - (wrapped ? pad : 26 * u) - 283 * factor;
            var keys = start + new Vector2(x, h - 54 * u);
            if (TextLink("Schedule", "时间表", keys, new(56 * factor, 41 * u))) nav.Requested = NavItem.Timeline;
            if (TextLink("Plan", "巡回安排", keys + new Vector2(72 * factor, 0), new(73 * factor, 41 * u)))
                nav.Requested = NavItem.GateRunner;
            if (GoldKey("Tour", running ? "停止巡回" : "开始巡回", keys + new Vector2(161 * factor, 0),
                new(122 * factor, 41 * u), running)) nav.ToggleTour = true;

            var center = start + new Vector2(pad, (wrapped ? 24 : 33.5f) * u);
            Art("clock", center - new Vector2(0, 13 * u), new(26 * u));
            var p = center + new Vector2(38 * u, 0);
            var room = start.X + (wrapped ? w - pad : x - 8 * u) - p.X;
            float clockWidth = FaceWidth(remaining, 1.25f);
            bool caption = room >= (Measure(heading) + 76 * u + clockWidth);
            if (caption)
            {
                Print(p - new Vector2(0, 7.5f * u), heading, finish.Sub, .9375f, false);
                float used = FaceWidth(heading, .9375f) + 12 * u;
                p.X += used;
                room -= used;
            }
            string title = Ellipsis(name, room - clockWidth - 12 * u);
            Print(p - new Vector2(0, 8 * u), title, Ink);
            if (title != name && ImGui.IsMouseHoveringRect(center - new Vector2(0, 15 * u), p + new Vector2(room, 16 * u)))
                ImGui.SetTooltip(heading + "  " + name);
            Print(p + new Vector2(Measure(title) + 12 * u, -10 * u), remaining, finish.Sun, 1.25f);
            Corners(start, new(w, h), 14 * u, 3 * u, top:false);
            JoinBelow(start, h);
        }
    }
}
