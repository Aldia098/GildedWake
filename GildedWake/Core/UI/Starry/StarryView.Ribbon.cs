using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Saucy;

public partial class PluginUI
{
    // A snapshot from the same sessions used by the full panels. No timers drive progress.
    private readonly record struct RibbonStatus(NavItem Item, string Detail, string Readout,
        float? Progress = null, string Extra = "", int? Place = null, float? Stamina = null,
        bool Training = false, bool East = false, bool Waiting = false, bool Won = false, bool Held = false)
    {
        public float Fraction => Progress is float p && float.IsFinite(p) ? Math.Clamp(p, 0, 1) : 0;
        public string Art => Item switch
        {
            NavItem.Home => "home",
            NavItem.ChocoboBreeding when Training => "train",
            NavItem.Cliffhanger when East => "colossus",
            _ => StarNavigation.Find(Item).Art
        };
        public string Name => Item switch
        {
            NavItem.Home => "金碟夜航",
            NavItem.ChocoboBreeding when Training => "赛鸟训练",
            _ => StarNavigation.Find(Item).Label
        };
        public int Land => Art switch
        {
            "axe" => 2,
            "pick" => 4,
            "punch" or "hammer" or "toss" or "claw" or "keys" => 5,
            "slice" or "mahjong" => 6,
            "air" or "leap" or "wind" => 7,
            "egg" or "train" => 8,
            "rescue" => 9,
            "colossus" => 10,
            "card" or "scratch" or "lotto" or "deck" or "flags" or "cup" => 11,
            _ => 3
        };

        public static RibbonStatus RaceStrip(GuideRace race, int? place, float? stamina, string stage)
        {
            // Retain the previous distance when the HUD drops a sample. Keep provisional stats blank.
            bool visible = race.InRace;
            return new(NavItem.ChocoboRacing, race.Ended ? "已冲线 · " + race.Title : race.Title,
                visible ? race.DistanceLabel : stage, race.Percent / 100,
                Place: visible && place is >= 1 and <= 8 ? place : null,
                Stamina: visible && stamina is >= 0 and <= 100 ? stamina : null, Won: race.Ended);
        }
    }

    private sealed partial class StarryView
    {
        private bool WindowKey(Vector2 at, float side, bool restore)
        {
            var size = new Vector2(side);
            var clicked = Hit(restore ? "Restore" : "Minimize", at, size, out bool over);
            uint ink = over ? Gold : Ink;
            Fill(at, size, over ? Ocean : Night);
            Inlay(at, size, over ? Gold : Line, false);
            float u = Math.Max(1, MathF.Round(side / 16));
            var p = Vector2.Round(at + size * .5f);
            if (restore)
            {
                Fill(p + new Vector2(-5, -2) * u, new Vector2(9, 7) * u, ink);
                Fill(p + new Vector2(-4, -1) * u, new Vector2(7, 5) * u, Night);
                Fill(p + new Vector2(-3, -4) * u, new Vector2(9, 7) * u, ink);
                Fill(p + new Vector2(-2, -2) * u, new Vector2(7, 4) * u, Night);
            }
            else Fill(p + new Vector2(-4, 2) * u, new Vector2(8, 2) * u, ink);
            if (over) ImGui.SetTooltip(restore ? "还原窗口" : "最小化为任务小窗");
            return clicked;
        }

        private void CloseKey(Vector2 at, float side)
        {
            var size = new Vector2(side);
            if (Hit("CloseWindow", at, size, out bool over))
            {
                nav.CloseWindow = true;
                nav.Minimized = false;
            }
            uint color = over ? 0xFF9588u : Ink;
            Fill(at, size, over ? 0x522838u : Night);
            Inlay(at, size, over ? color : Line, false);
            float dot = Math.Max(1, MathF.Round(side / 16));
            var middle = Vector2.Round(at + size * .5f);
            for (int i = -3; i <= 3; i++)
            {
                Fill(middle + new Vector2(i - .5f, i - .5f) * dot, new Vector2(dot), color);
                if (i != 0) Fill(middle + new Vector2(i - .5f, -i - .5f) * dot, new Vector2(dot), color);
            }
            if (over) ImGui.SetTooltip("关闭窗口，任务继续运行");
        }

        private static void Heart(Vector2 at, float size, uint color, float scale)
        {
            float d = MathF.Round(Math.Max(1, MathF.Floor(size / 8)) * 8 * scale) / 8;
            var p = Vector2.Round(at + (new Vector2(size) - new Vector2(8, 7) * d) * .5f);
            Fill(p + new Vector2(1, 0) * d, new Vector2(2, 1) * d, color);
            Fill(p + new Vector2(5, 0) * d, new Vector2(2, 1) * d, color);
            Fill(p + new Vector2(0, d), new Vector2(8, 3) * d, color);
            for (int i = 1; i <= 3; i++)
                Fill(p + new Vector2(i, i + 3) * d, new Vector2(8 - i * 2, 1) * d, color);
        }

        private void RibbonHeader(RibbonStatus state, Vector2 p, float w, float h)
        {
            float e = Em, gap = e * (w < 24 * e ? .36f : .82f);
            float key = h - 6, right = p.X + w - 2 * key - 6, y = p.Y + (h - e) * .5f;
            Fill(p, new(w, h), 0x2D264A);
            Fill(p, new(w, 2), Ocean);
            Fill(p + new Vector2(0, h - 2), new(w, 2), Line);
            var left = p.X + gap;
            if (w >= e * 19)
            {
                var art = state.Item == NavItem.Home ? "seal" : StarNavigation.Find(state.Item).Art;
                Art(art, new(left, p.Y + 4), new(h - 8));
                left += h - 8 + gap;
            }
            float keep = Math.Min(Measure(state.Name), e * 5);
            void Stat(string text, uint tint, bool important = false, bool heart = false)
            {
                if (string.IsNullOrEmpty(text)) return;
                float room = Math.Max(0, right - left - gap - keep);
                float icon = heart ? e + gap * .42f : 0;
                if (!important && Measure(text) + icon > room) return;
                var str = Ellipsis(text, room - icon);
                if (str.Length == 0) return;
                right -= Measure(str) + gap;
                Label(new(right, y), str, tint);
                right -= icon;
                if (heart) Heart(new(right, y), e, tint, !Calm && !state.Held && state.Stamina <= 15 ? Pulse() : 1);
            }
            Stat(state.Readout, Gold, true);
            if (state.Stamina is float stamina)
                Stat($"{stamina:0}%", stamina <= 15 ? 0xFF887Cu : Mint, heart: true);
            if (state.Place is int rank) Stat($"第 {rank} 名", Mint);
            Stat(state.Extra, Mint);
            string title = Ellipsis(state.Name, right - left - gap);
            Label(new(left, y), title);
            left += Measure(title) + gap;
            if (right - left > e * 3.6f && state.Detail.Length > 0)
            {
                var room = right - left - gap - e * .85f;
                var detail = state.Item == NavItem.ChocoboRacing && Measure(state.Detail) > room
                    ? state.Won && Measure("已冲线") <= room ? "已冲线" : ""
                    : Ellipsis(state.Detail, room);
                if (detail.Length > 0)
                {
                    Fill(new(left, y + e * .40f), new(e * .4f, e * .2f), Gold);
                    Fill(new(left + e * .1f, y + e * .30f), new(e * .2f, e * .4f), Gold);
                    left += e * .85f;
                    Label(new(left, y), detail, state.Won ? Gold : state.Held ? 0xFF9FD6u : Muted);
                    left += Measure(detail) + gap;
                }
            }
            for (float x = left; x < right - gap - 4; x += 7) Fill(new(x, y + e * .42f), new(3, 4), Ocean);
            if (WindowKey(p + new Vector2(w - 2 * key - 6, 3), key, true)) nav.Minimized = false;
            CloseKey(p + new Vector2(w - key - 3, 3), key);
        }

        private long _openedRibbonAt = -500;
        private long _lastLandingAt;
        private long _lastWalkFrame = -1000;
        private int _lastRamp = -1, _lastPlatform, _previousPlatform;

        public void EnterRibbon()
        {
            _openedRibbonAt = Clock;
            _lastRamp = -1;
        }

        // There are eight spans of scenery even when the route has more jumps.
        // Animate only confirmed landings. A stationary traveller must rest on a ledge.
        private float Platform(int mode, RibbonStatus status)
        {
            long now = Clock;
            int next = status.Fraction >= 1 ? 8 : Math.Min(7, (int)MathF.Round(status.Fraction * 8));
            if (_lastRamp != mode || now - _lastWalkFrame > 450 || Calm || status.Held || status.Waiting)
            {
                _lastRamp = mode;
                _previousPlatform = _lastPlatform = next;
            }
            else if (next != _lastPlatform)
            {
                _previousPlatform = next == _lastPlatform + 1 ? _lastPlatform : next;
                _lastLandingAt = now;
                _lastPlatform = next;
            }
            _lastWalkFrame = now;
            return _previousPlatform + (_lastPlatform - _previousPlatform) * Math.Clamp((now - _lastLandingAt) / 285f, 0f, 1f);
        }

        private static int DeckHeight(int i, int mode)
        {
            ReadOnlySpan<int> floating = [51,43,36,46,40,34,45,39,33];
            ReadOnlySpan<int> climb = [55,52,49,46,44,41,38,35,32];
            return mode == 0 ? floating[i] : climb[i];
        }

        private void RibbonScene(RibbonStatus state, Vector2 p, float width, float height)
        {
            var clip = ImGui.GetWindowDrawList();
            clip.PushClipRect(p, p + new Vector2(width, height), true);
            try
            {
                int w = Math.Clamp((int)MathF.Round(width * 64 / height), 160, 480);
                float dx = width / w, dy = height / 64;
                // Round both ends in screen coordinates so two tiles never leave a seam.
                void Draw(string id, int frame, int x, int y, int sw, int sh)
                {
                    var a = Vector2.Round(p + new Vector2(x * dx, y * dy));
                    var b = Vector2.Round(p + new Vector2((x + sw) * dx, (y + sh) * dy));
                    Art(id, a, b - a, frame: frame);
                }
                string art = state.Art;
                bool race = art == "bird";
                int land = race ? Race.Scene : state.Land;
                int f = state.Held ? 0 : StageFrame;
                float ratio = state.Fraction;
                int sx = (int)MathF.Round((w - 480) * (race ? Race.Anchor / 480f : .5f));
                // A race uses the same scenery, animation frame and focal point as the guide.
                Draw(race ? $"road{land}" : $"mini-land{land}", -1, sx, 0, 480, 64);
                Draw(race ? $"breeze{land}" : land is 3 or 5 or 6 or 11 ? "mini-night" : "mini-sky", f, sx, 0, 480, 64);
                if (race)
                {
                    void Rail(string id, float speed)
                    {
                        int offset = Calm ? 0 : (int)MathF.Round(ratio * speed % 240);
                        for (int x = -offset; x < w; x += 240) Draw(id, -1, x, 0, 240, 64);
                    }
                    if (!Race.Random) Rail($"mini-rail{land}", 624);
                    Rail("mini-floor", 1440);
                    Draw($"start-flag{land}", f, 0, 0, 40, 64);
                    Draw($"finish-flag{land}", f, w - 40, 0, 40, 64);
                    int x = (int)GuideRace.Left(w, 78, ratio * 100, w - 40 + 40 * GuideRace.MastOffset, 40);
                    int stride = StrideFrame;
                    if (!Calm && Race.Running && ratio is > .58f and < 1) Draw("mini-dust", stride, x - 52, 0, 92, 64);
                    Draw("runner", stride, x, 2, 78, 58);
                }
                else if (art is "leap" or "rescue" or "colossus")
                {
                    int mode = art == "leap" ? 0 : art == "rescue" ? 1 : 2;
                    float v = Platform(mode, state), q = v - Math.Min(7, (int)v);
                    int k = Math.Min(7, (int)v);
                    float scale = Math.Min(1, (w - 36) / 297f);
                    float X(float i) => 21 + i * (w - 42) / 8;
                    int Y(int i) => DeckHeight(i, mode);
                    for (int i = 0; i <= 8; i++)
                    {
                        int pose = i == 8 ? 16 + f % 8 : mode > 0 ?
                            state.Waiting && i == Math.Min(7, k + 1) ? f % 8 : 8 + f % 8 :
                            i <= v ? 8 + (f + i) % 8 : (f + i) % 8;
                        Draw($"mini-island{mode}", pose, (int)MathF.Round(X(i)) - (int)MathF.Round(20 * scale),
                            Y(i) - 21, (int)MathF.Round(40 * scale), 42);
                    }
                    float y = Y(k) + (Y(k + 1) - Y(k)) * q;
                    float arc = Math.Clamp(y - 31, 0, 13);
                    int walk = q is > .02f and < .97f && !state.Waiting ? f % 12 : 12 + f % 12;
                    Draw("mini-walker", walk, (int)MathF.Round(X(v) - 16 - Math.Max(0, v - 7) * 14 * scale),
                        (int)MathF.Round(y - 30 - (Calm ? 0 : MathF.Sin(q * MathF.PI) * arc)), 32, 32);
                }
                else Draw("mini-" + art, f, (w - 160) / 2, 0, 160, 64);
                if (state.Won && !Calm) Draw("mini-pop", f, w - 180, 0, 180, 64);
            }
            finally { clip.PopClipRect(); }
        }

        // The mini viewport is independent of the saved size of the full guide.
        public static Vector2 RibbonSize(float requested, float available)
        {
            var w = Math.Min(Math.Clamp(requested, 280, 976), Math.Max(240, available - 6));
            return new(w, 62 + MathF.Round(Math.Clamp(w * .132f, 64, 128)));
        }

        private float RibbonHandle(Vector2 p, float w, float h)
        {
            float side = Math.Min(Em * 1.18f, 22);
            var corner = p + new Vector2(w, h);
            Hit("RibbonSize", corner - new Vector2(side), new(side), out var hover);
            bool held = ImGui.IsItemActive();
            if (held || hover) ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeEw);
            if (hover && !held) ImGui.SetTooltip("拖动调整大小");
            return held ? ImGui.GetIO().MouseDelta.X : 0;
        }

        private void RibbonContent(RibbonStatus state, Vector2 p, float w, float h, float top, float bar)
        {
            var scene = p + new Vector2(0, top);
            Fill(p, new(w, h), Night);
            RibbonHeader(state, p, w, top);
            var sceneHeight = Math.Max(1, h - top - bar);
            RibbonScene(state, scene, w, sceneHeight);
            var baseLine = p + new Vector2(0, h - bar);
            if (state.Progress.HasValue)
            {
                float filled = MathF.Round(w * state.Fraction);
                if (filled > 0)
                {
                    Fill(baseLine, new(filled, bar), 0xECA344);
                    Fill(baseLine, new(filled, 2), 0xFFE38D);
                    Fill(baseLine + new Vector2(Math.Max(0, filled - 3), -1), new(Math.Min(3, filled), bar + 1), 0xFFF5C8);
                }
                for (int i = 1; i < 10; i++) Fill(baseLine + new Vector2(MathF.Round(w * i / 10), 0), new(2, bar), Night, 205);
            }
            Inlay(p - new Vector2(3), new(w + 6, h + 6), state.Won ? Gold : Line, true);
        }

        public float Ribbon(RibbonStatus state)
        {
            var p = Vector2.Round(Cursor);
            var size = ImGui.GetContentRegionAvail();
            float w = Math.Max(1, MathF.Floor(size.X)), h = Math.Max(1, MathF.Floor(size.Y));
            float bar = MathF.Max(4, MathF.Round(Em * .375f));
            float top = MathF.Round(Math.Min(Em * 2.4f, h * .35f));
            long age = Clock - _openedRibbonAt;
            bool reveal = !Calm && age is >= 0 and < 210;
            if (reveal)
            {
                // Six steps reveal the drawing without moving the title buttons.
                float t = Steps(age, 210, 6);
                float x = Math.Max(0, w * .04f * (1 - t) - 8 * Unit * t);
                float bottom = Math.Max(0, h * .8f * (1 - t) - 8 * Unit * t);
                ImGui.GetWindowDrawList().PushClipRect(p + new Vector2(x, 0), p + new Vector2(w - x, h - bottom), true);
            }
            try { RibbonContent(state, p, w, h, top, bar); }
            finally { if (reveal) ImGui.GetWindowDrawList().PopClipRect(); }

            var widthChange = RibbonHandle(p, w, h);
            // Leave room for both title buttons and the resize handle.
            Hit("RibbonDrag", p, new(w - 2 * top, h), out bool over);
            if (over) ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
            if (over && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left)) nav.Minimized = false;
            var vp = ImGui.GetWindowViewport();
            var source = ImGui.GetWindowPos();
            var dest = source;
            if (ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left))
                dest += ImGui.GetIO().MouseDelta;
            dest = Vector2.Clamp(dest, vp.WorkPos, vp.WorkPos + Vector2.Max(Vector2.Zero, vp.WorkSize - ImGui.GetWindowSize()));
            Advance(p, h);
            if (source != dest) ImGui.SetWindowPos(dest);
            return widthChange;
        }
    }
}
