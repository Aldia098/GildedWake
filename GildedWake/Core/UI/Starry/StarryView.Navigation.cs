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
        public ImGuiWindowFlags PageFlags(NavItem key) => nav.Library
            ? ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse
            : key == NavItem.ChocoboBreeding && Width >= 540 * Unit
                ? ImGuiWindowFlags.AlwaysVerticalScrollbar : ImGuiWindowFlags.None;

        public Vector2 PageSpace(NavItem key)
        {
            // Keep the plugin title bar usable, including minimize and emergency stop.
            if (nav.Library || key == NavItem.Home) return Vector2.Zero;
            var size = ImGui.GetContentRegionAvail();
            var at = Cursor;
            DotPaper(at, size);
            float margin = MathF.Round((size.X >= 540 * Unit ? 14 : 6) * Unit);
            // Place the stable's scrollbar inside the right gutter. The two cards no
            // longer jump sideways as training options open or data finishes loading.
            float rail = PageFlags(key) == ImGuiWindowFlags.AlwaysVerticalScrollbar ? ImGui.GetStyle().ScrollbarSize : 0;
            ImGui.SetCursorScreenPos(at + new Vector2(margin, 0));
            return new(Math.Max(1, size.X - margin * 2 + rail), 0);
        }

        private void Caption(Vector2 at, string text, float width)
        {
            Gem(at + new Vector2(0, 2 * Unit));
            Print(at + new Vector2(21 * Unit, Unit), Ellipsis(text, (width - 21 * Unit) / 1.24f), Ink, 19f / 16, tracking: .04f);
        }

        public void Detail(NavItem key, Func<NavItem, bool> enabled, int palette)
        {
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
            float tabBar = 8 * u;
            string TabTitle(int index) => gate && index == 2 ? "单项设置" : StarNavigation.StarName(adjacent[index].Key);
            float TabWidth(int index) => MathF.Max(79 * u, Measure(TabTitle(index)) + 42 * u);
            for (int i = 0; i < tabs; i++) tabBar += TabWidth(i) + 3 * u;
            bool stacked = tabs > 0 && w < tabBar + Measure(label) * 1.5f + 140 * u;
            var back = origin + new Vector2(0, 10 * u);
            if (Hit("Back", back, new Vector2(75, 43) * u, out bool hover)) nav.Requested = NavItem.Home;
            Print(back + new Vector2(5, 13) * u, "‹ 导览图", hover ? finish.Sun : finish.Aqua);
            Solid(back + new Vector2(85, 12) * u, new(u, 20 * u), finish.Rail);
            float scale = (w < 295 * u ? 19f : 22f) / 16;
            Print(back + new Vector2(102, (44 - 16 * scale) / 2) * u,
                Ellipsis(label, (w - 103 * u) / (scale * 1.03f)), Ink, scale, tracking: .03f);

            float offset = 63 * u;
            if (tabs > 0)
            {
                int columns = stacked && tabs > 3 && w < 510 * u ? 3 : tabs;
                int rows = (tabs + columns - 1) / columns;
                float tw = stacked ? w : tabBar;
                var stripAt = origin + new Vector2(w - tw, (stacked ? 57 : 10) * u);
                var frameSize = new Vector2(tw, (6 + rows * 37) * u);
                Solid(stripAt, frameSize, finish.Low);
                Border(stripAt, frameSize, u, finish.Rail);
                float x = 5 * u;
                for (int i = 0; i < tabs; ++i)
                {
                    bool events = gate && i == 2;
                    var item = events ? nav.LastEvent : adjacent[i].Key;
                    bool selected = events ? single : item == key;
                    if (i % columns == 0) x = 5 * u;
                    int rowColumns = Math.Min(columns, tabs - (i / columns) * columns);
                    float width = stacked ? (tw - (7 + rowColumns * 3) * u) / rowColumns : TabWidth(i);
                    var at = stripAt + new Vector2(x, (5 + (i / columns) * 37) * u);
                    var size = new Vector2(width, 34 * u);
                    if (Hit(events ? "SingleEvents" : "Near" + item, at, size, out bool over)) nav.Requested = item;
                    Tile(at, size, over, selected);
                    string title = TabTitle(i);
                    Center(at, size, title, selected ? finish.Aqua : over ? finish.Sun : finish.Sub);
                    if (over && Measure(title) > width - 6 * u) ImGui.SetTooltip(title);
                    if (enabled(item)) Solid(at + new Vector2(5 * u), new(5 * u), finish.Sun);
                    x += width + 3 * u;
                }
                if (stacked) offset = 68 * u + frameSize.Y;
            }
            if (arcade || single)
                offset += Destinations(origin + new Vector2(0, offset), w, key, single, single ? StarNavigation.Events : adjacent, enabled);
            JoinBelow(origin, offset);
        }

        private float Destinations(Vector2 start, float w, NavItem key, bool gate, StarEntry[] items, Func<NavItem, bool> enabled)
        {
            float u = Unit;
            float pad = gate ? (w > 490 * u ? 21 : 9) * u : 0;
            float gap = (w > 680 * u ? 12 : 6) * u;
            float inner = w - pad * 2;
            int cols = Math.Clamp((int)((inner + gap) / ((gate ? 155 : 121) * u + gap)), 1, items.Length);
            if (items.Length == 6 && cols is 4 or 5) cols = 3;
            if (items.Length == 5 && cols == 4) cols = 3;
            int rows = (items.Length + cols - 1) / cols;
            bool tiny = rows > 1 || ImGui.GetContentRegionAvail().Y < 362 * u;
            float h = (tiny ? 48 : gate ? 113 : 139) * u;
            float head = gate ? (tiny ? 47 : 67) * u : 0;
            float height = head + h * rows + gap * (rows - 1) + pad;
            if (gate)
            {
                PanelFrame(start, new(w, height));
                Caption(start + new Vector2(pad, (head - 18 * u) / 2), "单项活动", inner);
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
                float icon = (tiny ? 31 : gate ? 62 : 88) * u;
                var sprite = tiny ? new Vector2(7, 8) * u : new Vector2((width - icon) / 2, 10 * u);
                Art(StarNavigation.Symbol(item), at + sprite, new(icon));
                float room = width - (tiny ? 49 : 9) * u;
                var title = Ellipsis(item.Label, room);
                Print(at + (tiny ? new Vector2(43, 16) * u : new Vector2((width - Measure(title)) / 2, h - 32 * u)),
                    title, selected ? finish.Aqua : over ? finish.Sun : Ink);
                if (over && title != item.Label) ImGui.SetTooltip(item.Label);
                if (enabled(item.Key)) Solid(at + new Vector2(width - 12 * u, 6 * u), new(6 * u), finish.Sun);
            }
            return height + 16 * u;
        }
    }
}
