using Dalamud.Bindings.ImGui;
using System;
using System.Linq;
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
            var at = Vector2.Round(center - new Vector2(6, 3) * u - new Vector2(0, phase * 5 * Unit / 3));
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

        private static readonly Vector2[] LightRing = Enumerable.Range(0, 32)
            .Select(i => new Vector2(MathF.Cos(i * MathF.Tau / 32), MathF.Sin(i * MathF.Tau / 32))).ToArray();

        private void Map(Vector2 start, Vector2 mapSize, int palette, bool wide)
        {
            var grid = wide ? WideAreas : Areas;
            var scale = mapSize / (wide ? new Vector2(584, 200) : new Vector2(400, 280));
            float u = Unit;
            var canvas = GuidePixels.Grid.Canvas(mapSize, u);
            Art(wide ? $"wide{palette}" : $"floor{palette}", start, mapSize, grid: canvas);
            Art(wide ? "glow-wide" : "glow", start, mapSize, frame: StageFrame, grid: canvas);
            Border(start, mapSize, 2 * u, finish.Dark);
            Corners(start + new Vector2(7 * u), mapSize - new Vector2(14 * u), 12 * u, 2 * u);
            int hover = -1;
            for (int i = 0; i < grid.Length; ++i)
            {
                var z = grid[i];
                var a = start + new Vector2(z.X - z.Rx, z.Y - z.Ry) * scale;
                var size = new Vector2(2 * z.Rx, 2 * z.Ry) * scale;
                if (Hit("Zone" + z.Id, a, size, out bool over)) nav.Area = i;
                if (over)
                {
                    hover = i;
                    // The original map lights the hovered landmark under its label.
                    var centre = a + size * .5f;
                    var draw = ImGui.GetWindowDrawList();
                    for (int ring = 9; ring > 0; ring--)
                    {
                        var radius = size * (ring / 18f);
                        foreach (var point in LightRing) draw.PathLineTo(centre + radius * point);
                        draw.PathFillConvex(Shade(0xFFFBB5, 4));
                    }
                }
            }
            for (int i = 0; i < grid.Length; i++)
            {
                var z = grid[i];
                bool selected = nav.Area == i, over = hover == i, hot = selected || over;
                float maxWidth = 2 * z.Rx * scale.X;
                float factor = WindowWidth <= 590 ? .75f : Narrow
                    ? Math.Clamp(mapSize.X * .025f / Em, .875f, 17 / 16f)
                    : Math.Clamp(mapSize.X * .0213f / Em, 13 / 16f, 18 / 16f);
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
                        "race" => .09f,
                        "gate" => -.12f,
                        "arcade" or "triad" or "lotto" => -.04f,
                        _ => .10f
                    };
                    float y = Math.Max(10 * u, (z.Y - z.Ry + offset * 2 * z.Ry) * scale.Y);
                    LandmarkMarker(start + new Vector2(z.X * scale.X, y), mapSize.X);
                }
                if (over && caption != z.Name) ImGui.SetTooltip(z.Name);
            }
        }

        private Vector2 footerAt;
        private float FooterHeight => (WindowWidth <= 590 ? 88 : Narrow ? 65 : 67) * Unit;

        // The map never stretches vertically. Leave spare space evenly above and below
        // it, with the event strip at the bottom, as in the preview's .map-holder.
        public void Guide(List<string> pins, Func<NavItem, bool> enabled, int palette, bool panorama, Func<GuideBird> getBird, Func<string, GuideNote> describe, Func<NavItem, bool>? armed = null)
        {
            float u = Unit, w = Width;
            meterPalette = palette;
            bool wide = panorama && !Narrow;
            bool stacked = wide || Narrow;
            bool phone = WindowWidth <= 590;
            bool small = WindowWidth <= 1024;
            bool slim = WindowWidth <= 1100;
            float mapW = stacked ? w : slim ? w - 308 * u : MathF.Round(w * 800 / 1166);
            float mapH = MathF.Round(mapW * (wide ? 200f / 584 : .7f));
            var origin = Cursor;
            float savedHeight = PinBar(pins, origin, w, false);
            var start = origin + new Vector2(0, savedHeight);
            // Use the unscrolled parent height even when the previous frame had a scrollbar.
            float available = footerAt.Y - pageOrigin.Y - savedHeight;
            var chosen = Areas[nav.Area];
            int count = chosen.Links.Length;
            bool race = chosen.Id == "race";

            // Keep the poster slot fixed while hovering. A long menu can omit the
            // two summary lines, but it still needs a view of the selected game.
            bool summary = wide || count < 4;
            bool beside = Narrow && !phone;
            bool gallery = !summary && !Narrow;
            float panelW = stacked ? w : w - mapW;
            float pad = (wide ? 18 : phone ? 12 : slim ? 17 : 23) * u;
            float divide = stacked ? 0 : 2 * u;
            float column = wide ? Math.Clamp(w * .242f, 244 * u, 305 * u) : panelW;
            float linksW = column - 2 * pad - divide;
            float innerW = beside ? (linksW - 14 * u) / 2 : linksW;
            float titleH = (wide ? 57 : phone ? 48 : Stacked ? 55 : Narrow ? 61 : slim ? 59 : 72) * u;
            float artH = wide ? 0 : MathF.Round(innerW * .7f);
            if (phone) artH = Math.Min(artH, 140 * u);
            float infoH = !summary ? 0 : (wide ? (race ? 104 : 94) : phone ? (race ? 98 : 96)
                : beside ? (race ? 111 : 112) : slim ? (race ? 121 : 122) : (race ? 132 : 133)) * u;
            bool twoAcross = Narrow && !beside && WindowWidth > 475;
            int cols = wide ? Math.Min(count, 3) : twoAcross ? 2 : 1;
            int rows = (count + cols - 1) / cols;
            float gapX = (twoAcross ? (phone ? 9 : 10) : 6) * u;
            float gapY = (twoAcross ? 0 : gallery ? 4 : phone ? 5 : 6) * u;
            float rowH = (wide ? (rows == 3 ? 55 : 63) : phone ? 46 : Stacked ? 55 : small ? 57 : slim ? 58 : 63) * u;
            float underArt = !summary && !beside ? 8 * u : 0;
            if (gallery)
            {
                // Share the available height with the list. Never shrink a hit
                // area below a single readable line or stretch the 10:7 picture.
                float room = Math.Max(available, mapH) - titleH - 15 * u - (rows - 1) * gapY - underArt;
                artH = Math.Min(artH, Math.Max(76 * u, MathF.Floor(room - 38 * u * rows)));
                rowH = Math.Clamp(MathF.Floor((room - artH) / rows), 38 * u, rowH);
            }
            float listH = rows * rowH + (rows - 1) * gapY;
            if (race && !stacked)
            {
                // Budget for the full passport and both tickets before fitting the
                // shared track / stable slot. Hovering must never move a ticket.
                float room = Math.Max(available, mapH) - titleH - infoH - listH - 15 * u;
                artH = Math.Min(artH, Math.Max(76 * u, MathF.Floor(room)));
            }
            bool compact = phone || rowH < 50 * u;
            float contentH = titleH + artH + underArt + infoH;
            float minH = (wide ? Math.Max(contentH, listH) : beside ? Math.Max(contentH, titleH + listH)
                : contentH + listH) + (phone ? 12 : wide ? 17 : 15) * u;
            float sideH = Narrow ? minH : wide ? Math.Max(minH, available - mapH) : Math.Max(minH, Math.Max(mapH, available));
            // Keep the links at the same Y when the scroll bar appears.
            float slotHeight = Narrow ? MathF.Round((WindowWidth - 2) * u * .7f) : mapH;
            var mapArea = new Vector2(mapW, stacked ? Math.Max(mapH, slotHeight) : sideH);
            Solid(start, mapArea, finish.Low);
            float frameGap = MathF.Floor((mapArea.Y - mapH) / 2);
            if (frameGap > 0)
            {
                DotPaper(start, new(mapW, frameGap));
                DotPaper(start + new Vector2(0, frameGap + mapH), new(mapW, frameGap));
            }
            Map(start + new Vector2(0, frameGap), new(mapW, mapH), palette, wide);
            var panel = start + (stacked ? new Vector2(0, mapArea.Y) : new Vector2(mapW, 0));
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
            var title = left + new Vector2(0, (phone ? 26 : titleH / u * .5f) * u);
            Gem(title - new Vector2(0, 8 * u));
            float labelScale = (Stacked ? 19f : 24f) / 16;
            string name = mapW < 23 * Em ? $"{nav.Area + 1}  {chosen.Name}" : chosen.Name;
            Print(title + new Vector2(19 * u, -Em * labelScale / 2), Ellipsis(name, (linksW - 19 * u) / labelScale), finish.Sun, labelScale);
            var artAt = left + new Vector2(0, titleH);
            void Summary(Vector2 pos)
            {
                void Pair(float dy, string a, string b, uint c1, uint c2, float scale, float leading = 0)
                {
                    float inset = race ? 0 : 11 * u;
                    var row = pos + new Vector2(inset, u * dy);
                    if (!race) Solid(row - new Vector2(inset, (wide ? 8 : 13) * u),
                        new(innerW, (wide ? 31 : phone ? 40 : 44) * u), finish.Low);
                    float room = innerW - 2 * inset;
                    var value = Ellipsis(b, room * .65f / scale);
                    var valueWidth = FaceWidth(value, scale);
                    Print(row + new Vector2(leading, 0), Ellipsis(a, (room - valueWidth - 7 * u - leading) / scale), c1, scale, false);
                    Print(row + new Vector2(room - valueWidth, 0), value, c2, scale, false);
                }
                if (!race)
                {
                    var note = describe(chosen.Id);
                    float top = wide ? 16 : phone ? 13 : slim ? 26 : 30;
                    float scale = (phone ? 13f : wide ? 15f : 16f) / 16;
                    Pair(top, note.First, note.Value, finish.Sub, finish.Aqua, scale);
                    Pair(top + (wide ? 39 : phone ? 46 : 54), note.Other, note.Detail, finish.Sub, finish.Aqua, scale);
                }
                else
                {
                    var bird = getBird();
                    float first = phone ? 2 : wide ? 3 : slim ? 16 : 20;
                    if (bird.Colour is { } color)
                    {
                        var square = pos + new Vector2(0, (first - 2) * u);
                        Solid(square, new(19 * u), color);
                        Border(square, new(19 * u), u, finish.Rail);
                    }
                    Pair(first, bird.Coat, bird.Rank, Ink, Ink, (phone ? 13f : 15f) / 16, bird.Colour.HasValue ? 26 * u : 0);
                    if (bird.Experience.Length > 0)
                    {
                        Pair(first + (phone ? 27 : 30), "等级经验", bird.Experience, Ink, finish.Sun, .875f);
                        Gauge(pos + new Vector2(0, u * (first + (phone ? 46 : 50))), new(innerW, 13 * u), ExperienceMeter, bird.Done * 100);
                        Pair(first + (phone ? 67 : 76), bird.Division, bird.Training, finish.Sub, finish.Sub, .875f);
                    }
                }
            }
            float cellW = ((wide ? w - column - 2 * pad : innerW) - gapX * (cols - 1)) / cols;
            var from = wide ? panel + new Vector2(column + pad, (sideH - listH) / 2)
                : beside ? left + new Vector2(innerW + 14 * u, titleH) : left + new Vector2(0, contentH);
            if (wide)
            {
                var rule = panel + new Vector2(column, pad);
                for (float j = 0; j < sideH - 2 * pad; j += 10 * u)
                    Solid(rule + new Vector2(0, j), new(u, 5 * u), finish.Rail);
            }
            NavItem? preview = null;
            for (int i = 0; i < count; ++i)
            {
                var link = chosen.Links[i];
                var entry = StarNavigation.Find(link.Key);
                var pos = Vector2.Round(from + new Vector2((i % cols) * (cellW + gapX), (i / cols) * (rowH + gapY)));
                float width = twoAcross && i == count - 1 && i % 2 == 0 ? innerW : cellW;
                float starWidth = Math.Min((Stacked ? 33 : 37) * u, width * .2f);
                var size = new Vector2(width - starWidth, rowH);
                var target = pos;
                if (ButtonHit("Place" + link.Key, ref pos, size, out bool over)) nav.Requested = link.Key;
                if (over) preview = link.Key;
                float shift = SeatOffset(chosen.Id, i);
                if (ImGui.IsItemVisible())
                {
                    pos.X += shift;
                    var bounds = new Vector2(width, rowH);
                    bool on = enabled(link.Key);
                    Ticket(pos, bounds, over, on);
                    float offset = wide && count == 1 ? MathF.Round((rowH - 6 * u) * 10 / 7) + 2 * u : 0;
                    if (offset > 0)
                        Painting(chosen.Scene, pos + new Vector2(2, 3) * u, new(offset - 2 * u, rowH - 6 * u), StageFrame);
                    var iconPos = pos + new Vector2(offset, 0);
                    bool tiny = width < 236 * u;
                    float icon = (phone ? 29 : compact ? 30 : tiny ? 31 : 40) * u;
                    float indent = icon + (Stacked ? 11 : tiny ? 13 : small ? 19 : 24) * u;
                    var logo = iconPos + new Vector2((Stacked ? 6 : tiny ? 7 : small ? 9 : 12) * u, (rowH - icon) * .5f);
                    HoverArt(StarNavigation.Symbol(entry), logo, new(icon), over);
                    float room = size.X - offset - indent - 4 * u;
                    float textScale = (Stacked ? 14f : tiny ? 15f : small ? 16f : 17f) / 16;
                    float hintScale = (Stacked ? 12f : tiny || Narrow ? 13f : 14f) / 16;
                    string main = Ellipsis(entry.Label, room / textScale);
                    bool automatic = armed?.Invoke(link.Key) == true;
                    string tip = automatic ? "到场自动执行 · 已开启" : link.Tip;
                    Print(iconPos + new Vector2(indent, rowH * .5f - (compact ? Em * textScale / 2 : 19 * u)), main, over ? finish.Sun : Ink, textScale);
                    bool explained = false;
                    if (!compact)
                    {
                        string hint = Ellipsis(tip, room / hintScale);
                        Print(iconPos + new Vector2(indent, rowH * .5f + 6 * u), hint, finish.Sub, hintScale);
                        explained = hint == tip;
                    }
                    else if (automatic || tip.Length <= 5)
                    {
                        string tag = automatic ? "自动" : tip;
                        float tagWidth = FaceWidth(tag, hintScale);
                        if (tagWidth + FaceWidth(main, textScale) + 16 * u <= room)
                        {
                            Print(pos + new Vector2(size.X - tagWidth - 9 * u, (rowH - Em * hintScale) / 2),
                                tag, automatic ? finish.Aqua : finish.Sub, hintScale);
                            explained = !automatic;
                        }
                    }
                    if (over && (!explained || main != entry.Label))
                    {
                        // Long descriptions can use the empty end of the heading.
                        // A floating tip here would cover the adjacent ticket.
                        float hintWidth = FaceWidth(tip, hintScale);
                        if (compact && main == entry.Label && hintWidth + FaceWidth(name, labelScale) + 30 * u <= linksW)
                            Print(title + new Vector2(linksW - hintWidth, -Em * hintScale / 2), tip, finish.Sub, hintScale);
                        else ImGui.SetTooltip($"{entry.Label}   {tip}");
                    }
                }
                PinButton(entry, pins, target + new Vector2(size.X, u), new(starWidth, rowH - 2 * u), false, shift);
            }
            // Draw after hit testing so the poster follows the pointer on the
            // very same frame. In panorama mode borrow the summary slot only
            // while inspecting a multi-entry district.
            bool inspecting = wide && count > 1 && preview.HasValue;
            if (!wide || inspecting)
            {
                float height = inspecting ? infoH : artH;
                if (race && preview != NavItem.ChocoboBreeding)
                    RaceStrip(artAt, new(innerW, height), false);
                else
                {
                    float width = Math.Min(innerW, MathF.Round(height * 10 / 7));
                    var corner = artAt + new Vector2(MathF.Round((innerW - width) / 2), 0);
                    if (preview is { } key) Painting(key, corner, new(width, height));
                    else Painting(chosen.Scene, corner, new(width, height), StageFrame);
                }
            }
            if (summary && !inspecting) Summary(artAt + new Vector2(0, artH));
            float total = (stacked ? mapArea.Y : 0) + sideH;
            stackedOverflow = InlineFooter && total > available;
            if (available > total)
                Solid(start + new Vector2(0, total), new(w, available - total), finish.Low);
            JoinBelow(origin, savedHeight + Math.Max(total, available));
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
            bool click = ButtonHit(id, ref at, size, out bool hover);
            float scale = Math.Min(LinkFont / 16f, size.X / (Measure(label) + 4 * Unit));
            Print(at + (size - new Vector2(FaceWidth(label, scale), Em * scale)) * .5f, label, hover ? finish.Aqua : Ink, scale);
            return click;
        }

        private bool GoldKey(string id, string label, Vector2 at, Vector2 size, bool stop, bool enabled = true)
        {
            bool click = ButtonHit(id, ref at, size, out bool hover, enabled);
            float u = Unit;
            Solid(at + new Vector2(0, 3 * u), size, finish.Dark);
            Solid(at, size, stop ? (hover ? 0xA73953u : 0x742D42u) : hover ? 0xFFE998u : finish.Sun);
            Solid(at + new Vector2(0, .5f * size.Y), new(size.X, .5f * size.Y), stop ? 0x69273Bu : hover ? 0xFFD678u : 0xF1BC68);
            Solid(at, new(size.X, 2 * u), stop ? 0xFF9791u : hover ? 0xFFFBD9u : 0xFFF0AFu);
            Solid(at, new(2 * u, size.Y - 4 * u), stop ? 0xFF9791u : hover ? 0xFFFBD9u : 0xFFF0AFu);
            Solid(at + new Vector2(0, size.Y - 4 * u), new(size.X, 4 * u), stop ? 0x49202Du : hover ? 0xD8944Cu : finish.Edge);
            Solid(at + new Vector2(size.X - 2 * u, 2 * u), new(2 * u, size.Y - 6 * u), stop ? 0x49202Du : 0xD89D54);
            float scale = Math.Min((Stacked ? 14 : 17) / 16f, (size.X - 8 * u) / Math.Max(1, Measure(label)));
            Print(at + (size - new Vector2(FaceWidth(label, scale), Em * scale)) / 2 - new Vector2(0, u), label,
                stop ? Ink : hover ? 0x231430u : 0x321B30u, scale, false);
            return click;
        }

        public void GuideFooter(string heading, string name, string remaining, bool running)
        {
            if (!InlineFooter) ImGui.SetCursorScreenPos(footerAt);
            float u = Unit, w = Width, h = InlineFooter ? FooterHeight : ImGui.GetContentRegionAvail().Y;
            var start = Cursor;
            bool wrapped = WindowWidth <= 590;
            Solid(start, new(w, h), finish.Inner);
            Solid(start, new(w, 2 * u), finish.Rim);
            Solid(start + new Vector2(0, 2 * u), new(w, 3 * u), finish.Trim);
            Solid(start + new Vector2(0, h - 3 * u), new(w, 3 * u), finish.Base);
            float pad = (wrapped ? 12 : 18) * u;
            float factor = MathF.Min(u, (w - 2 * pad) / 283);
            float primaryWidth = Narrow ? 94 : 122;
            float x = wrapped ? pad : w - (Narrow ? 19 : 26) * u - (161 + primaryWidth) * factor;
            float actionH = (wrapped ? 34 : 41) * u;
            float inset = (wrapped ? 136 : 161) * factor;
            float actionW = wrapped ? w - x - inset - 26 * u : primaryWidth * factor;
            var keys = start + new Vector2(x, h - actionH - (wrapped ? 9 : Narrow ? 11 : 13) * u);
            if (TextLink("Schedule", "时间表", keys, new(56 * factor, actionH))) nav.Requested = NavItem.Timeline;
            if (TextLink("Plan", "巡回安排", keys + new Vector2((wrapped ? 61 : 72) * factor, 0), new((wrapped ? 68 : 73) * factor, actionH)))
                nav.Requested = NavItem.GateRunner;
            if (GoldKey("Tour", running ? "停止巡回" : "开始巡回", keys + new Vector2(inset, 0),
                new(actionW, actionH), running)) nav.ToggleTour = true;

            var center = start + new Vector2(pad, (wrapped ? 24 : 33.5f) * u);
            Art("clock", center - new Vector2(0, 13 * u), new(26 * u));
            var p = center + new Vector2(38 * u, 0);
            var room = start.X + (wrapped ? w - pad : x - 8 * u) - p.X;
            float clockScale = wrapped ? 15f / 16 : 1.25f;
            float clockWidth = FaceWidth(remaining, clockScale);
            bool caption = room >= (Measure(heading) + 76 * u + clockWidth);
            if (caption)
            {
                Print(p - new Vector2(0, 7.5f * u), heading, finish.Sub, .9375f, false);
                float used = FaceWidth(heading, .9375f) + 12 * u;
                p.X += used;
                room -= used;
            }
            string title = Ellipsis(name, room - clockWidth - 12 * u);
            Print(p - new Vector2(0, (wrapped ? 7 : 8) * u), title, Ink, wrapped ? 14f / 16 : 1);
            if (title != name && ImGui.IsMouseHoveringRect(center - new Vector2(0, 15 * u), p + new Vector2(room, 16 * u)))
                ImGui.SetTooltip(heading + "  " + name);
            float clockX = wrapped ? room - clockWidth - 14 * u : Measure(title) + 12 * u;
            Print(p + new Vector2(clockX, -8 * clockScale * u), remaining, finish.Sun, clockScale);
            if (!stackedOverflow) Corners(start, new(w, h), 14 * u, 3 * u, top: false);
            JoinBelow(start, h);
        }
    }
}
