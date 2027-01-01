using Dalamud.Bindings.ImGui;
using System;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private sealed partial class StarryView
    {
        // These are the three sets of paint in preview/src/marquee.css. The map, frame
        // and controls switch together. One logical unit is one pixel at a 16 px font.
        private readonly record struct Finish(uint Base, uint Low, uint Card, uint Inner, uint High, uint Thin,
            uint Rail, uint Rim, uint Dark, uint Trim, uint Edge, uint Sun, uint Aqua, uint Sub, uint Spark);
        private static readonly Finish[] Finishes =
        [
            new(0x19152F, Night, Panel, 0x2C254A, 0x38305A, 0x494063, Line, 0xA591C8, Shadow,
                0x59476F, 0xB77951, Gold, Mint, Muted, 0xF7A875),
            new(0x10262B, 0x081C20, 0x193338, 0x1F3F42, 0x245051, 0x335754, 0x638C80, 0x86BE9F, 0x07151D,
                0x436661, 0xA87542, 0xFFD689, 0x95F0BE, 0xBFD7C8, 0xF7A875),
            new(0x1F153C, 0x130C2B, 0x302052, 0x3A265E, 0x49356E, 0x544070, 0x966AC4, 0xBC96F0, Shadow,
                0x70509D, 0xAD6990, 0xFFE3AB, 0xFFA4D6, 0xD6BFEB, 0xEE91CF)
        ];
        private Finish finish = Finishes[0];
        private static readonly string BuildLabel = "v" + typeof(PluginUI).Assembly.GetName().Version;
        private static float Unit => Em / 16f;

        private static Vector2 FloorPoint(Vector2 p) => new(MathF.Floor(p.X), MathF.Floor(p.Y));

        private static void Solid(Vector2 at, Vector2 size, uint color)
        {
            Vector2 a = Vector2.Round(at), b = Vector2.Round(at + size);
            if (b.X > a.X && b.Y > a.Y) Fill(a, b - a, color);
        }

        private static void Border(Vector2 at, Vector2 size, float thickness, uint color)
        {
            float t = MathF.Max(1, MathF.Round(thickness));
            Solid(at, new(size.X, t), color);
            Solid(at, new(t, size.Y), color);
            Solid(at + new Vector2(0, size.Y - t), new(size.X, t), color);
            Solid(at + new Vector2(size.X - t, 0), new(t, size.Y), color);
        }

        private void Corners(Vector2 at, Vector2 size, float length, float stroke, bool top = true, bool bottom = true)
        {
            foreach (int y in Boundary)
            {
                if (y == 0 ? !top : !bottom) continue;
                foreach (int x in Boundary)
                {
                    var corner = at + new Vector2(x * size.X, y * size.Y);
                    Solid(corner - new Vector2(x * length, y * stroke), new(length, stroke), finish.Sun);
                    Solid(corner - new Vector2(x * stroke, y * length), new(stroke, length), finish.Sun);
                }
            }
        }

        private void WindowFrame()
        {
            var origin = ImGui.GetWindowPos();
            var size = ImGui.GetWindowSize();
            float u = MathF.Max(1, (Cursor.X - origin.X) / 10f);
            var dl = ImGui.GetWindowDrawList();
            dl.PushClipRect(origin, origin + size, false);
            void Ring(float indent, float t, uint color)
            {
                var offset = new Vector2(MathF.Round(indent * u));
                Border(origin + offset, size - 2 * offset, t * u, color);
            }
            Solid(origin, size, finish.Dark);
            Ring(2, 2, finish.Trim);
            Ring(4, 3, finish.Inner);
            Ring(7, 2, finish.Rim);
            var inner = Vector2.Round(Cursor - origin);
            var dims = size - 2 * inner;
            Solid(origin + inner, dims, finish.Base);
            float corner = 14 * u;
            Corners(origin + inner, dims, corner, 3 * u);
            // The page child owns the scrollbar and its hit area. End both
            // above the gold corners, even when the window scale is fractional.
            pageBottom = MathF.Floor(origin.Y + size.Y - inner.Y - corner - 1);
            dl.PopClipRect();
        }

        // The browser uses zero gap at the joins between title, guide and footer.
        private static void JoinBelow(Vector2 at, float height)
        {
            Advance(at, height);
            ImGui.SetCursorScreenPos(at + new Vector2(0, height));
        }

        public Func<int, IDisposable?>? UseSize;

        // Draw at the requested size, with a full-font fallback for live game strings
        // (for example a player name containing a glyph outside the display subset).
        private unsafe IDisposable? DisplayFace(string text, float scale)
        {
            if (scale == 1 || UseSize == null) return null;
            int logical = (int)MathF.Round(16 * scale);
            if (MathF.Abs(logical - 16 * scale) > .02f) return null;
            var pushed = UseSize(logical);
            if (pushed == null) return null;
            var font = ImGui.GetFont();
            foreach (char c in text)
                if (font.FindGlyphNoFallback(c) == null)
                {
                    pushed.Dispose();
                    return null;
                }
            return pushed;
        }

        // A native 14px face is 25px at 175%, not 24.5px. Use the actual
        // advances for right-aligned/centred runs, including fallback characters.
        private float FaceWidth(string text, float scale)
        {
            using var font = DisplayFace(text, scale);
            return Measure(text) * (font == null ? scale : 1);
        }

        private void Print(Vector2 at, string text, uint color, float scale = 1, bool relief = true,
            float tracking = 0, bool raised = false)
        {
            if (text.Length == 0) return;
            float u = Unit;
            var shadow = new Vector2(raised ? 2 * u : 0, 2 * u);
            using var face = DisplayFace(text, scale);
            if (face != null) scale = 1;
#if STARRY_TEST
            TraceText?.Invoke(text, at, Em * scale);
#endif
            if (tracking == 0)
            {
                if (relief) Label(at + shadow, text, finish.Dark, scale);
                Label(at, text, color, scale);
                return;
            }
            // Only the short display titles have CSS letter spacing.
            foreach (char c in text)
            {
                string glyph = c.ToString();
                if (relief) Label(at + shadow, glyph, finish.Dark, scale);
                Label(at, glyph, color, scale);
                at.X += (Measure(glyph) + tracking * Em) * scale;
            }
        }

        private void Gem(Vector2 at)
        {
            float u = Unit;
            Solid(at + new Vector2(0, 5) * u, new Vector2(12, 6) * u, finish.Sun);
            Solid(at + new Vector2(2, 3) * u, new Vector2(8, 10) * u, finish.Sun);
            Solid(at + new Vector2(4, 0) * u, new Vector2(4, 16) * u, finish.Sun);
            Solid(at + new Vector2(3, 3) * u, new Vector2(3, 10) * u, 0xFFF5C4);
            Solid(at + new Vector2(4, 0) * u, new Vector2(2, 16) * u, 0xFFF5C4);
            Solid(at + new Vector2(9, 5) * u, new Vector2(3, 6) * u, finish.Spark);
        }

        // Reserve the blank part of the title strip for moving, even with
        // ConfigWindowsMoveFromTitleBarOnly. Never move a pinned window.
        private Vector2? moveTo;
        private Vector2 grabOffset;
        public void MoveWindow(bool pinned)
        {
            if (moveTo is not { } next) return;
            moveTo = null;
            if (!pinned) ImGui.SetNextWindowPos(next, ImGuiCond.Always);
        }

        private void Handle(Vector2 at, Vector2 size)
        {
            if (size.X < 4 * Unit) return;
            ImGui.SetCursorScreenPos(at);
            ImGui.InvisibleButton("###MoveGuide", size);
            if (ImGui.IsItemActivated()) grabOffset = ImGui.GetMousePos() - ImGui.GetWindowPos();
            if (ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left))
                moveTo = Vector2.Round(ImGui.GetMousePos() - grabOffset);
        }

        // Keep the frame, glyph and hit rectangle on the same device pixels.
        private bool WindowKey(string id, Vector2 at, Vector2 size)
        {
            at = Vector2.Round(at);
            size = Vector2.Round(size);
            bool close = id == "CloseWindow", restore = id == "Restore";
            bool clicked = ButtonHit(id, ref at, size, out bool over, travel: 1);
            float u = Unit;
            uint color = over ? close ? 0xFF9E91u : finish.Sun : Ink;
            uint bg = over ? close ? 0x533748u : finish.High : finish.Base;
            Solid(at + new Vector2(0, 2 * u), size, finish.Dark);
            Solid(at, size, bg);
            Solid(at + new Vector2(0, 2 * u), new(size.X, 2 * u), finish.High);
            Border(at, size, 2 * u, over ? color : finish.Rail);

            var middle = at + size * .5f;
            if (close)
            {
                // An odd square grid keeps both diagonals mirrored, even at 125/175%.
                float dot = MathF.Max(1, MathF.Round(2.75f * u));
                var corner = FloorPoint(middle - new Vector2(dot * 2.5f));
                for (int i = 0; i < 5; ++i)
                {
                    Solid(corner + new Vector2(i, i) * dot, new(dot), color);
                    if (i != 2) Solid(corner + new Vector2(4 - i, i) * dot, new(dot), color);
                }
            }
            else if (restore)
            {
                var square = Vector2.Round(new Vector2(14, 12) * u);
                float step = MathF.Max(1, MathF.Round(4 * u));
                var corner = FloorPoint(middle - (square + new Vector2(step)) * .5f);
                var front = corner + new Vector2(step, 0);
                Border(corner + new Vector2(0, step), square, 2 * u, color);
                Solid(front - new Vector2(2 * u), square + new Vector2(4 * u), bg);
                Border(front, square, 2 * u, color);
                Solid(front, new(square.X, 3 * u), color);
            }
            else
            {
                var width = new Vector2(MathF.Round(14 * u), MathF.Max(1, MathF.Round(3 * u)));
                Solid(FloorPoint(middle - width * .5f + new Vector2(0, 4 * u)), width, color);
            }
            if (over) ImGui.SetTooltip(close ? "关闭窗口，任务继续运行" : restore ? "还原窗口" : "最小化为任务小窗");
            if (close && clicked)
            {
                nav.CloseWindow = true;
                nav.Minimized = false;
            }
            return clicked;
        }

        public void Header(int mgp, long extra, bool home, bool active, int palette, string? status = null, Stats? session = null, Func<NavItem>? progressPage = null)
        {
            frameAt = ImGui.GetWindowPos();
            frameSize = ImGui.GetWindowSize();
            if (home) lastSheet = null;
            finish = Finishes[Math.Clamp(palette, 0, Finishes.Length - 1)];
            WindowFrame();
            float u = Unit, w = Width;
            var at = Cursor;
            bool compact = w <= 900 * u, icons = w <= 826 * u, small = w <= 590 * u;
            bool textOnly = w <= 528 * u;
            float h = (small ? 49 : compact ? 54 : 60) * u;
            float margin = (small ? 7 : compact ? 10 : 16) * u;
            float gap = (small ? 5 : compact ? 10 : 16) * u;
            var row = new Vector2(w, h);
            Solid(at, row, finish.Inner);
            Solid(at, new(w, 3 * u), finish.High);
            Solid(at + new Vector2(0, h - 4 * u), new(w, 2 * u), finish.Trim);
            var rail = at + new Vector2(0, h - 2 * u);
            Solid(rail, new(w, 2 * u), finish.Rail);
            foreach (int side in Boundary)
            {
                Solid(rail + new Vector2(side * .75f * w, 0), new(.25f * w, 2 * u), finish.Edge);
                Solid(rail + new Vector2(side * .88f * w, 0), new(.12f * w, 2 * u), finish.Sun);
            }
            Corners(at, row, 14 * u, 3 * u, bottom: false);
            var key = Vector2.Round((small ? new Vector2(26) : new Vector2(32, 30)) * u);
            float right = w - margin - key.X;
            Vector2 Point(float x, float height) => at + new Vector2(x, (h - height) * .5f);
            WindowKey("CloseWindow", Point(right, key.Y), key);
            right -= key.X + (small ? 5 : 10) * u;
            if (WindowKey("Minimize", Point(right, key.Y), key))
            {
                nav.Minimized = true;
                EnterRibbon();
            }

            bool NavKey(string id, string text, string? art, float logicalWidth)
            {
                float width = (icons ? small ? 28 : 34 : logicalWidth) * u;
                right -= gap + width;
                var start = Point(right, 34 * u);
                var origin = start;
                bool clicked = ButtonHit(id, ref start, new(width, 34 * u), out bool over);
                var offset = start - origin;
                uint color = over ? finish.Sun : Ink;
                float iconSize = (art == null ? 16 : 24) * u;
                var sprite = Point(right + (icons ? (width - iconSize) / 2 : 5 * u), iconSize) + offset;
                if (art == null)
                {
                    for (int i = -1; i <= 1; i++)
                        Solid(sprite + new Vector2(0, (7 + 5 * i) * u), new(iconSize, 2 * u), over ? finish.Sun : finish.Sub);
                }
                else HoverArt(art, sprite, new(iconSize), over);
                if (icons)
                {
                    if (over) ImGui.SetTooltip(text);
                }
                else Print(Point(right + 12 * u + iconSize, Em) + offset, text, color);
                return clicked;
            }
            if (NavKey("Settings", "设置", "gear", 74)) nav.Requested = NavItem.Settings;
            if (NavKey("Stats", "统计", "ledger", 74)) nav.Requested = NavItem.Stats;
            if (NavKey("Menu", "全部功能", null, 100))
            {
                if (nav.Library) nav.Close();
                else nav.ShowLibrary();
            }

            float logo = (small ? 30 : 38) * u;
            float brand = (textOnly ? 74 : small ? 122 : 149) * u;
            var homeSize = new Vector2(brand, logo);
            var homeAt = Point(margin, logo);
            if (ButtonHit("Home", ref homeAt, homeSize, out bool homeOver)) nav.Requested = NavItem.Home;
            if (!textOnly) HoverArt("seal", homeAt, new(logo), homeOver);
            float brandX = textOnly ? margin : margin + logo + 11.5f * u;
            Print(Point(brandX, (small ? 18 : 22) * u) + (homeAt - Point(margin, logo)), "金碟夜航", homeOver ? finish.Sun : Ink,
                small ? 18f / 16 : 1.5f, tracking: small ? 0 : .04f, raised: true);
            if (homeOver && !home) ImGui.SetTooltip("返回导览图");
            float left = margin + brand;
            string balance = $"{mgp:N0}";
            float balanceSize = small ? 16 : compact ? 17 : 20;
            float digits = FaceWidth(balance, balanceSize / 16);
            float label = w > u * 715 ? 48 * u : 0;
            float divider = right - gap;
            float coin = divider - digits - label - (small ? 36 : 51) * u;
            if (w > 455 * u && coin >= left + 16 * u)
            {
                Solid(Point(divider, 27 * u), new(MathF.Max(1, u), 27 * u), finish.Rail);
                bool coinOver = false;
                Print(Point(coin + 31 * u, balanceSize * u), balance, finish.Sun, balanceSize / 16);
                if (label > 0) Print(Point(coin + 37 * u + digits, 14 * u), "金碟币", finish.Sub, .875f, false);
                if (session != null)
                {
                    if (Hit("Balance", at + new Vector2(coin, 0), new(divider - coin, h), out coinOver))
                    {
                        nav.Close();
                        Present("Snapshot");
                    }
                    if (coinOver) ImGui.SetTooltip($"本次 {extra:+#,0;-#,0;0} 金碟币　点击查看明细");
                }
                Art("mgp", Point(coin, 25 * u), new(25 * u));
                right = coin;
            }
            else if (homeOver && small) ImGui.SetTooltip($"{balance} 金碟币");
            var tag = new Vector2(FaceWidth(BuildLabel, .75f) + 12 * u, 24 * u);
            if (w > 950 * u && right - left >= tag.X + 65 * u)
            {
                var loc = Point(left + 16 * u, tag.Y);
                Solid(loc, tag, finish.Base);
                Border(loc, tag, u, finish.Aqua);
                Print(loc + new Vector2(6, 6) * u, BuildLabel, finish.Aqua, .75f, false);
            }
            Handle(at + new Vector2(left, 0), new(right - left, h - 4 * u));
            if (active)
            {
                var p = at + new Vector2(0, h);
                Solid(p, new(w, 36 * u), finish.High);
                ActivityLight(p + new Vector2(15, 13) * u);
                bool overTask = false;
                if (progressPage != null && Hit("ShowTask", p, new(w - 104 * u, 36 * u), out overTask))
                    nav.Requested = progressPage();
                Print(p + new Vector2(33, 10) * u, Ellipsis(string.IsNullOrWhiteSpace(status) || status == "空闲" ? "任务进行中" : status,
                    w - 140 * u), overTask ? finish.Aqua : Ink);
                if (overTask) ImGui.SetTooltip("查看当前任务进度");
                var stop = p + new Vector2(w - 98 * u, 1 * u);
                if (ButtonHit("StopAll", ref stop, new(90 * u, 34 * u), out bool hover)) nav.Stop = true;
                Center(stop, new(90 * u, 34 * u), "全部停止", hover ? Ink : 0xFF9E91);
                h += 36 * u;
            }
            if (session != null) Snapshot(session);
            JoinBelow(at, h);
        }
    }
}
