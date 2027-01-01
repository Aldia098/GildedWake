using Dalamud.Bindings.ImGui;
using System;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private sealed partial class StarryView
    {
        // Keep the dotted paper fixed behind the scrollable contents. All widths and
        // hit targets below are relative to the same child as the live controls.
        private Vector2 pageOrigin;
        private float pageBottom;
        private bool stackedOverflow;
        public bool InlineFooter => Narrow;

        public ImGuiWindowFlags PageFlags => nav.Library ? ImGuiWindowFlags.NoInputs : ImGuiWindowFlags.None;

        public Vector2 PageSpace(NavItem key)
        {
            pageOrigin = Cursor;
            var size = ImGui.GetContentRegionAvail();
            // Wide guides have a fixed footer. The stacked guide scrolls the
            // footer with the map and leaves the resize corner clear on overflow.
            if (key == NavItem.Home)
            {
                footerAt = pageOrigin + new Vector2(0, Math.Max(1, MathF.Floor(size.Y - FooterHeight)));
                if (!InlineFooter) return new(0, footerAt.Y - pageOrigin.Y);
                return new(0, stackedOverflow ? Math.Clamp(pageBottom - pageOrigin.Y, 1, Math.Max(1, size.Y)) : size.Y);
            }
            size.Y = Math.Clamp(pageBottom - pageOrigin.Y, 1, Math.Max(1, size.Y));
            var at = pageOrigin;
            DotPaper(at, size);
            float margin = MathF.Round((size.X > 715 * Unit ? 14 : 9) * Unit);
            // Reserve the gutter without forcing a scrollbar. ImGui measures
            // height from content and keeps the same card width at either size.
            float rail = Math.Min(margin, ImGui.GetStyle().ScrollbarSize);
            float width = Math.Max(1, MathF.Floor(size.X - margin * 2));
            ImGui.SetCursorScreenPos(at + new Vector2(margin, 0));
            ImGui.SetNextWindowContentSize(new(width, 0));
            return new(width + rail, size.Y);
        }

        private void Caption(Vector2 at, string text, float width)
        {
            Gem(at + new Vector2(0, 2 * Unit));
            float scale = (Stacked ? 17f : 19f) / 16;
            Print(at + new Vector2(21 * Unit, Stacked ? 2 * Unit : Unit),
                Ellipsis(text, (width - 21 * Unit) / (scale * 1.04f)), Ink, scale, tracking: .04f);
        }

        public void Detail(NavItem key, Func<NavItem, bool> enabled, int palette)
        {
            if (lastSheet != key)
            {
                openRows.Clear();
                openFiller = null;
                activeDialog = pendingDialog = null;
                lastSheet = key;
            }
            meterPalette = palette;
            float u = Unit, w = Width;
            var origin = Cursor;
            var entry = StarNavigation.Find(key);
            int area = StarNavigation.AreaOf(key);
            string label = area < 0 ? entry.Label : Areas[area].Name;
            var adjacent = StarNavigation.Nearby(key);
            bool gate = entry.Group == "机遇任务";
            bool arcade = entry.Group == "街机";
            bool single = gate && key is not (NavItem.Timeline or NavItem.GateRunner);
            int tabs = gate ? 3 : arcade ? 0 : adjacent.Length;
            bool compact = WindowWidth <= 700;
            bool tiny = WindowWidth <= 531;
            int tabSize = Stacked ? 14 : 15;
            float tabPad = tiny ? 16 : compact ? 22 : WindowWidth <= 1024 ? 34 : 48;
            string TabTitle(int index) => gate && index == 2 ? "单项设置" : StarNavigation.StarName(adjacent[index].Key);
            float TabWidth(int index) => FaceWidth(TabTitle(index), tabSize / 16f) + tabPad * u;
            float tabBar = 5 * u;
            for (int i = 0; i < tabs; i++) tabBar += TabWidth(i) + 3 * u;

            float headingX = (WindowWidth <= 395 ? 66 : tiny ? 72 : compact ? 89 : 102) * u;
            float scale = (Stacked ? 19f : 22f) / 16;
            float occupied = headingX + FaceWidth(label, scale) * 1.04f + 8 * u;
            bool stacked = tabs > 0 && (gate && tiny || w < occupied + tabBar);
            float rowH = (stacked ? 48 : compact ? tabs > 0 ? 58 : 56 : Narrow ? 62 : 63) * u;
            float buttonWidth = Math.Min(75 * u, headingX - 5 * u);
            var back = origin + new Vector2(0, (rowH - 32 * u) * .5f);
            if (Hit("Back", back, new Vector2(buttonWidth, 32 * u), out bool hover)) nav.Requested = NavItem.Home;
            float backScale = (WindowWidth <= 395 ? 13f : compact ? 14f : 15f) / 16;
            Print(back + new Vector2(4, 8) * u, "‹ 导览图", hover ? finish.Sun : finish.Aqua, backScale);
            if (!tiny) Solid(back + new Vector2(headingX - 17 * u, 6 * u), new(u, 20 * u), finish.Rail);
            float headingW = w - headingX - (!stacked && tabs > 0 ? tabBar + 6 * u : 0);
            Print(origin + new Vector2(headingX, (rowH - 16 * u * scale) * .5f),
                Ellipsis(label, headingW / (scale * 1.03f)), Ink, scale, tracking: .03f);

            float offset = rowH;
            if (tabs > 0)
            {
                float tw = stacked ? w : tabBar;
                var stripAt = origin + new Vector2(w - tw, stacked ? 45 * u : (rowH - 42 * u) / 2);
                var stripSize = new Vector2(tw, 42 * u);
                Solid(stripAt, stripSize, finish.Low);
                Border(stripAt, stripSize, u, finish.Rail);
                float x = 4 * u;
                for (int i = 0; i < tabs; ++i)
                {
                    bool events = gate && i == 2;
                    var item = events ? nav.LastEvent : adjacent[i].Key;
                    bool selected = events ? single : item == key;
                    float width = stacked ? (tw - (5 + tabs * 3) * u) / tabs : TabWidth(i);
                    var at = stripAt + new Vector2(x, 4 * u);
                    var size = new Vector2(width, 34 * u);
                    if (Hit(events ? "SingleEvents" : "Near" + item, at, size, out bool over)) nav.Requested = item;
                    Tile(at, size, over, selected);
                    string title = TabTitle(i);
                    LineText(at, size, title, selected ? finish.Aqua : over ? finish.Sun : finish.Sub, tabSize, .5f);
                    if (over && FaceWidth(title, tabSize / 16f) > width - 6 * u) ImGui.SetTooltip(title);
                    if (enabled(item)) Solid(at + new Vector2(5 * u), new(5 * u), finish.Sun);
                    x += width + 3 * u;
                }
                if (stacked) offset = 95 * u;
            }
            if (arcade || single)
                offset += Destinations(origin + new Vector2(0, offset), w, key, single, single ? StarNavigation.Events : adjacent, enabled);
            JoinBelow(origin, offset);
        }

        private float Destinations(Vector2 start, float w, NavItem key, bool gate, StarEntry[] items, Func<NavItem, bool> enabled)
        {
            float u = Unit;
            float pad = gate ? SheetPad * u : 0;
            float gap = (!gate && Stacked ? 9 : 12) * u;
            float inner = w - pad * 2;
            int cols = gate ? WindowWidth < 950 ? 2 : 5 : WindowWidth < 615 ? 2 : WindowWidth <= 1024 ? 3 : 6;
            int rows = (items.Length + cols - 1) / cols;
            bool across = gate && (cols == 2 || (inner - gap * 4) / (5 * u) >= 224);
            float h = (gate ? across ? Stacked ? 80 : 90 : 113
                : Stacked ? 94 : Narrow ? 112 : cols == 3 ? 136 : 139) * u;
            float head = gate ? (SheetPad + RowGap + 32) * u : 0;
            float height = head + h * rows + gap * (rows - 1) + pad;
            if (gate)
            {
                PanelFrame(start, new(w, height));
                Caption(start + new Vector2(pad, pad + 6 * u), "单项活动", inner);
                if (inner > 221 * u && TextLink("EventsSchedule", "时间表  ›", start + new Vector2(w - pad - 92 * u, 0),
                        new(92 * u, head))) nav.Requested = NavItem.Timeline;
            }
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                int n = Math.Min(cols, items.Length - (i / cols) * cols);
                float width = (inner + gap) / n - gap;
                var size = new Vector2(width, h);
                var at = start + new Vector2(pad + (width + gap) * (i % cols), head + (h + gap) * (i / cols));
                bool selected = item.Key == key;
                if (Hit("Near" + item.Key, at, size, out bool over)) nav.Requested = item.Key;
                if (!ImGui.IsItemVisible()) continue;
                if (gate) Tile(at, size, over, selected);
                else
                {
                    Solid(at, size, selected || over ? finish.Inner : finish.Card);
                    DotPaper(at, size);
                    if (selected) Fill(at, size, finish.Aqua, 20);
                    Border(at, size, 2 * u, over ? finish.Sun : selected ? finish.Aqua : finish.Rail);
                    if (selected)
                    {
                        Solid(at + new Vector2(6 * u), new(9 * u, 3 * u), finish.Aqua);
                        Solid(at + new Vector2(6 * u), new(3 * u, 9 * u), finish.Aqua);
                    }
                }
                int font = Stacked ? 14 : WindowWidth < 950 ? 15 : 17;
                uint tint = selected ? finish.Aqua : over ? finish.Sun : Ink;
                float icon = (gate ? Stacked ? 48 : cols == 2 ? 51 : 64 : Stacked ? 48 : Narrow ? 64 : 88) * u;
                bool vertical = !across || width < 155 * u;
                if (vertical)
                {
                    if (gate && across) icon = 38 * u;
                    float top = gate ? across ? 5 : 9 : 10;
                    HoverArt(StarNavigation.Symbol(item), at + new Vector2((width - icon) / 2, top * u), new(icon), over, !gate);
                    var textPos = at + new Vector2(4 * u, top * u + icon);
                    LineText(textPos, new(width - 8 * u, h - top * u - icon - 3 * u), item.Label, tint, font, .5f);
                }
                else
                {
                    float padX = (width > 255 * u ? 12 : 4) * u;
                    HoverArt(StarNavigation.Symbol(item), at + new Vector2(padX, (h - icon) / 2), new(icon), over, !gate);
                    float textLeft = icon + padX + 6 * u;
                    float room = width - textLeft - padX;
                    var lines = Wrap(item.Label, room / u, font);
                    WriteLines(at + new Vector2(textLeft, 0), new(room, h), lines, font, font + 4, tint);
                }
                if (over && (vertical ? width < 152 * u : width < 203 * u)) ImGui.SetTooltip(item.Label);
                if (enabled(item.Key)) Solid(at + new Vector2(width - 12 * u, 6 * u), new(6 * u), finish.Sun);
            }
            return height + PageGap * u;
        }
    }
}
