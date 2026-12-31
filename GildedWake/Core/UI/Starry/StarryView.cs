using Dalamud.Bindings.ImGui;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
namespace Saucy;

public partial class PluginUI
{
    // Share the exact same font coverage with the offline renderer, including arrows and both stars.
    internal static ReadOnlySpan<ushort> GuideFontRanges =>
        [0x20,0x024f, 0x2000,0x27ff, 0x3000,0x30ff, 0x4e00,0x9fff, 0xff01,0xffee, 0];

    // All positions are in text-relative units. Art is decorative, and every hit area has a label.
    private sealed partial class StarryView(StarNavigation nav, Action<string, Vector2, Vector2, uint, Vector2, Vector2> paint)
    {
        private const uint Ink = 0xFFF5DF, Mint = 0x7FEDD8, Gold = 0xFFD77C, Muted = 0xCEC2E1;
        private const uint Night = 0x100E24, Panel = 0x25203F, Ocean = 0x403560, Line = 0x756590, Shadow = 0x0A081A;
        private static float Em => ImGui.GetFontSize();
        private static float Width => Math.Max(1, ImGui.GetContentRegionAvail().X);
        private static Vector2 Cursor => ImGui.GetCursorScreenPos();
        private static uint Shade(uint rgb, byte alpha = 255) =>
            ((uint)alpha << 24) | ((rgb & 0xff) << 16) | (rgb & 0xff00) | (rgb >> 16);
        private static float Measure(string text) => ImGui.CalcTextSize(text).X;
        private static void Fill(Vector2 at, Vector2 size, uint color, byte alpha = 255) =>
            ImGui.GetWindowDrawList().AddRectFilled(at, at + size, Shade(color, alpha));
        private static void Box(Vector2 at, Vector2 size, uint color) =>
            ImGui.GetWindowDrawList().AddRect(at, at + size, Shade(color));
        private static void Label(Vector2 at, string text, uint color = Ink, float scale = 1)
        {
            var dl = ImGui.GetWindowDrawList();
            at = new(MathF.Round(at.X), MathF.Round(at.Y));
            if (scale == 1) dl.AddText(at, Shade(color), text);
            else dl.AddText(ImGui.GetFont(), Em * scale, at, Shade(color), text);
        }
        private static string Ellipsis(string text, float room)
        {
            if (Measure(text) <= room) return text;
            int left = 0, right = text.Length;
            while (left < right)
            {
                int count = (left + right + 1) / 2;
                if (Measure(text[..count] + "…") <= room) left = count;
                else right = count - 1;
            }
            return left == 0 ? "" : text[..left] + "…";
        }
        private static void Center(Vector2 at, Vector2 size, string label, uint color = Ink)
        {
            string clipped = Ellipsis(label, size.X - Em * .35f);
            Label(at + (size - new Vector2(Measure(clipped), Em)) * .5f, clipped, color);
        }

#if STARRY_TEST
        public Action<string, Vector2, Vector2>? Trace;
#endif
        private bool Hit(string id, Vector2 at, Vector2 size, out bool hovered)
        {
            ImGui.SetCursorScreenPos(at);
            var clicked = ImGui.InvisibleButton("###Star" + id, size);
            hovered = ImGui.IsItemHovered();
            if (hovered) ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
#if STARRY_TEST
            Trace?.Invoke(id, at, size);
#endif
            return clicked;
        }

        private bool ActionButton(string id, Vector2 at, Vector2 size, string text, bool primary = false, bool danger = false)
        {
            var clicked = Hit(id, at, size, out bool hover);
            Fill(at, size, danger ? (hover ? 0x923A51u : 0x522838u) : primary ? (hover ? 0xFFE396u : Gold) : hover ? Ocean : Panel);
            Inlay(at, size, danger ? 0xAB6073u : primary ? 0xFFE5A0u : hover ? Mint : Line, false);
            Fill(at + new Vector2(0, size.Y - 2), new(size.X, 2), primary ? 0xD78438u : Night);
            Center(at, size, text, primary ? 0x381D12u : danger ? 0xFFAFC1u : Ink);
            return clicked;
        }
        private static void Advance(Vector2 start, float height)
        {
            ImGui.SetCursorScreenPos(start);
            ImGui.Dummy(new(1, height));
        }
        private void Art(string id, Vector2 at, Vector2 size, byte opacity = 255, int frame = -1)
        {
            var (uvMin, uvMax) = UV(frame);
            paint(id, at, at + size, Shade(0xFFFFFF, opacity), uvMin, uvMax);
        }

        public void Header(int mgp, long extra, bool home, bool active)
        {
            float e = Em, w = Width, h = e * 2, g = e * .4f;
            var origin = Cursor;
            Fill(origin, new(w, e * 2.37f), 0x2D264A);
            bool compact = w < e * (active ? 40 : 34);
            var logo = new Vector2(2.3f * e, 2.3f * e);
            var homeSize = new Vector2((compact ? 2.3f : 9.3f) * e, logo.Y);
            if (Hit("Home", origin, homeSize, out var homeOver)) nav.Requested = NavItem.Home;
            Art("seal", origin + new Vector2(0, .11f * e), new(logo.X, logo.Y));
            if (!compact) Label(origin + new Vector2(2.6f, .55f) * e, home ? "金碟夜航" : "返回导览", homeOver ? Mint : Ink, 1.12f);
            if (homeOver) ImGui.SetTooltip("返回导览");
            var offset = origin + new Vector2(homeSize.X + g, e * .15f);
            if (ActionButton("Menu", offset, new(5.3f * e, h), nav.Library ? "收起菜单" : "全部功能"))
            {
                if (nav.Library) nav.Close();
                else nav.ShowLibrary();
            }
            string balance = $"{mgp:N0}";
            var moneyWidth = Measure(balance) + e * 1.95f;
            var menuWidth = offset.X - origin.X + e * 5.3f;
            var buttonWidth = (active ? 11.7f : 6.4f) * e + g * (active ? 3 : 2);
            var foldWidth = 2 * (h + g);
            var fold = origin + new Vector2(w - 2 * h - g, e * .15f);
            CloseKey(fold + new Vector2(h + g, 0), h);
            if (WindowKey(fold, h, false))
            {
                nav.Minimized = true;
                EnterRibbon();
            }
            var twoRows = w < menuWidth + moneyWidth + buttonWidth + foldWidth + g * 2;
            float y = twoRows ? e * 2.45f : .15f * e;
            var right = origin + new Vector2(twoRows ? w : w - foldWidth, y);
            void PageButton(string key, string label, NavItem? item, float length)
            {
                var size = new Vector2(length * e, h);
                right.X -= size.X;
                if (ActionButton(key, right, size, label, false, item == null))
                {
                    if (item.HasValue) nav.Requested = item.Value;
                    else nav.Stop = true;
                }
                right.X -= g;
            }
            if (active) PageButton("StopAll", "全部停止", null, 5.3f);
            PageButton("Settings", "设置", NavItem.Settings, 3.2f);
            PageButton("Stats", "统计", NavItem.Stats, 3.2f);
            var text = balance;
            if (!twoRows && w > menuWidth + moneyWidth + buttonWidth + foldWidth + 4.5f * e) text += " 金碟币";
            var width = Measure(text);
            var coin = new Vector2((twoRows ? origin.X + w - foldWidth : right.X - g) - width - 1.9f * e, origin.Y + .35f * e);
            if (coin.X >= origin.X + menuWidth + .1f * e)
            {
                Art("mgp", coin, new(e * 1.55f));
                Label(coin + new Vector2(1.8f, .27f) * e, text, Gold);
                if (ImGui.IsMouseHoveringRect(coin, coin + new Vector2(width + e * 2, 1.6f * e)))
                    ImGui.SetTooltip($"金碟币 {balance}    本次 {extra:+#,0;-#,0;0}");
            }
            Fill(origin + new Vector2(0, y + h + g), new(w, 2), Line);
            Fill(origin + new Vector2(0, y + h + g), new(w * .22f, 2), Gold);
            Advance(origin, y + h + g * 1.1f);
        }
        // The map and directory share a key, but a star never activates its neighbouring entry.
        private void PinButton(StarEntry entry, List<string> pins, Vector2 at, Vector2 size, bool directory)
        {
            string id = entry.Key.ToString();
            if (Hit((directory ? "MenuStar" : "MapStar") + id, at, size, out bool over))
            {
                pins.RemoveAll(key => !StarNavigation.TryPin(key, out _));
                if (pins.RemoveAll(key => key == id) == 0) pins.Add(id);
                nav.PinsChanged = true;
            }
            if (!ImGui.IsItemVisible()) return;
            bool saved = pins.Contains(id);
            if (directory || over) Fill(at, size, over ? Ocean : Panel);
            if (directory || over) Inlay(at, size, over ? Gold : Line, false);
            else Fill(at + new Vector2(0, size.Y * .26f), new(1, size.Y * .48f), Line);
            PinStar(at + size / 2, saved, over);
            if (over) ImGui.SetTooltip((saved ? "取消收藏" : "收藏") + entry.Label);
        }

        private float PinBar(List<string> pins, Vector2 start, float w, bool directory)
        {
            float e = Em, gap = e * .35f, h = e * 1.9f;
            var pos = start;
            float left = 0;
            for (int i = 0; i < pins.Count; ++i)
            {
                string id = pins[i];
                if (!StarNavigation.TryPin(id, out var entry) || pins.IndexOf(id) != i) continue;
                if (left == 0)
                {
                    PinStar(pos + new Vector2(.85f * e, h * .5f), true, false);
                    Label(pos + new Vector2(1.75f, .47f) * e, "我的收藏", Gold);
                    left = 6.45f * e;
                }
                float length = Math.Min(w, Measure(entry.Label) + 1.40f * e);
                if (left + length > w) { left = 0; pos.Y += h + gap; }
                var at = pos + new Vector2(left, 0);
                var size = new Vector2(length, h);
                if (Hit((directory ? "Pinned" : "HomePin") + id, at, size, out bool over))
                    nav.Requested = entry.Key;
                Fill(at, size, over ? Ocean : Panel);
                Inlay(at, size, over ? Mint : Line, false);
                Center(at, size, entry.Label, over ? Mint : Ink);
                left += length + gap;
            }
            return left == 0 ? 0 : pos.Y - start.Y + h + gap;
        }

        public void Directory(bool debug, Func<NavItem, bool> enabled, List<string> pins)
        {
            ImGui.SetNextItemWidth(-1);
            if (nav.Focus)
            {
                nav.Focus = false;
                ImGui.SetKeyboardFocusHere();
            }
            bool enter = ImGui.InputTextWithHint("###FindStar", "搜索游戏、设置或原版名称", ref nav.Query, 128, ImGuiInputTextFlags.EnterReturnsTrue);
            if (ImGui.IsItemFocused() && ImGui.IsKeyPressed(ImGuiKey.Escape)) nav.Close();
            float e = Em, w = Width, gap = e * .34f;
            int cols = Math.Clamp((int)((w + gap) / (e * 13.35f + gap)), 1, 4), index = 0;
            string? group = null;
            float h = e * 2.34f, cw = (w - (cols - 1) * gap) / cols;
            var start = Cursor;
            var pos = start;
            if (string.IsNullOrWhiteSpace(nav.Query)) pos.Y += PinBar(pins, start, w, true);
            foreach (var entry in StarNavigation.Menu)
            {
                if (!StarNavigation.Match(entry, nav.Query, debug)) continue;
                if (group == null && enter) nav.Requested = entry.Key;
                if (group != StarNavigation.Section(entry))
                {
                    if (index > 0) pos.Y += h + gap;
                    group = StarNavigation.Section(entry);
                    Label(pos + new Vector2(0, e * .3f), group, Mint);
                    Fill(pos + new Vector2(Measure(group) + .72f * e, e * .86f), new(Math.Max(0, w - Measure(group) - .72f * e), 1), Line);
                    pos.Y += 1.68f * e;
                    index = 0;
                }
                var at = pos + new Vector2(index * (cw + gap), 0);
                bool running = enabled(entry.Key);
                float extra = StarNavigation.AreaOf(entry.Key) >= 0 ? Math.Min(e * 2.02f, cw * .22f) : 0;
                var dims = new Vector2(cw - extra, h);
                if (Hit("Entry" + entry.Key, at, dims, out bool hover))
                    nav.Requested = entry.Key;
                if (ImGui.IsItemVisible())
                {
                    Fill(at, dims, hover ? Ocean : Panel);
                    Inlay(at, dims, hover ? Mint : Line, false);
                    Art(StarNavigation.Symbol(entry), at + new Vector2(.32f, .16f) * e, new(e * 1.96f));
                    var text = Ellipsis(entry.Label, dims.X - (running ? 3.60f : 2.94f) * e);
                    Label(at + new Vector2(2.66f, .71f) * e, text);
                    if (hover && text != entry.Label) ImGui.SetTooltip(entry.Label);
                    if (running) Fill(at + new Vector2(dims.X - .7f * e, e), new(.44f * e), Mint);
                }
                if (extra > 0) PinButton(entry, pins, at + new Vector2(dims.X, 0), new(extra, h), true);
                if (++index == cols) { index = 0; pos.Y += h + gap; }
            }
            if (index > 0) pos.Y += h + gap;
            if (group == null)
            {
                Label(pos + new Vector2(0, e * .5f), Ellipsis("没有匹配项，试试“培养”或“投篮”。", w), Muted);
                pos.Y += e * 2;
            }
            Advance(start, pos.Y - start.Y);
        }

        public void Detail(NavItem key, Func<NavItem, bool> enabled, int palette)
        {
            meterPalette = palette;
            float w = Width, e = Em;
            float gutter = MathF.Round(e * .30f);
            var start = Cursor + new Vector2(0, gutter);
            var entry = StarNavigation.Find(key);
            var size = new Vector2(w, 3.4f * e);
            Fill(start, size, Night);
            DotPaper(start, size);
            Inlay(start, size, palette switch { 1 => Mint, 2 => 0xBE9CFF, _ => Line });
            Art(StarNavigation.Symbol(entry), start + new Vector2(.58f * e), new(2.2f * e));
            Label(start + new Vector2(3.65f * e, (size.Y - 1.16f * e) * .5f), Ellipsis(entry.Label, (w - e * 4) / 1.16f), Ink, 1.16f);
            Fill(start + new Vector2(0, size.Y), new(w, 1), Line);
            Advance(start, size.Y + gutter);
            var menu = StarNavigation.Nearby(key);
            if (menu.Length > 0)
            {
                var anchor = Cursor;
                float g = .36f * e, h = 1.98f * e;
                int cols = Math.Clamp((int)((w + g) / (8.4f * e + g)), 1, menu.Length);
                if (menu.Length == 6 && cols is 4 or 5) cols = 3;
                float colW = (w - (cols - 1) * g) / cols;
                for (int i = 0; i < menu.Length; i++)
                {
                    var child = menu[i];
                    var at = anchor + new Vector2((i % cols) * (colW + g), (i / cols) * (h + g));
                    if (Hit("Near" + child.Key, at, new(colW, h), out bool hover)) nav.Requested = child.Key;
                    bool selected = key == child.Key;
                    Fill(at, new(colW, h), hover || selected ? Ocean : Panel);
                    Inlay(at, new(colW, h), selected ? Mint : hover ? Gold : Line, false);
                    string title = StarNavigation.StarName(child.Key);
                    Center(at, new(colW, h), title, selected ? Mint : Ink);
                    if (hover && Measure(title) >= colW - e * .35f) ImGui.SetTooltip(child.Label);
                    if (selected) Fill(at + new Vector2(0, h - 2), new(colW, 2), Mint);
                    if (enabled(child.Key)) Fill(at + new Vector2(colW - .48f * e, .2f * e), new(.3f * e), Gold);
                }
                Advance(anchor, ((menu.Length + cols - 1) / cols) * (h + g));
            }
        }
    }
}
