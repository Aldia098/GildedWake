using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Saucy;

public partial class PluginUI
{
    // Progress comes from the session or its clock, never the art loop.
    private readonly record struct RibbonStatus(NavItem Item, string Detail, string Readout,
        float? Progress = null, string Extra = "", int? Place = null, float? Stamina = null,
        bool Training = false, bool East = false, bool Waiting = false, bool Won = false, bool Held = false,
        string MeterHint = "")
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
        public int Land(bool narrow) => Art switch
        {
            "axe" => 2,
            "gate" => 3,
            "pick" => 4,
            "punch" => 5,
            "mahjong" => 6,
            "leap" => 7,
            "egg" or "train" => 8,
            "rescue" => 9,
            "colossus" => 10,
            "lotto" => narrow ? 26 : 11,
            "hammer" => 12,
            "toss" => 13,
            "claw" => 14,
            "slice" => 15,
            "wind" => 16,
            "air" => 17,
            "card" => 18,
            "keys" => 19,
            "scratch" => narrow ? 27 : 20,
            "deck" => 21,
            "compass" => 22,
            "flags" => 23,
            "cup" => 24,
            "home" => 25,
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

        private float RibbonHeader(RibbonStatus state, int balance, Vector2 p, float w, float h)
        {
            float u = Unit, logical = w / u;
            bool slim = logical <= 635, tiny = logical <= 315;
            float gap = (tiny ? 3 : logical <= 385 ? 4 : logical <= 473 ? 6 :
                         slim ? 7 : logical <= 800 ? 9 : 12) * u;
            var key = Vector2.Round((slim ? new Vector2(26) : new Vector2(32, 30)) * u);
            float cy = p.Y + h / 2, left = p.X + (slim ? 3 : 9) * u;
            var close = new Vector2(p.X + w - key.X - (slim ? 3 : 5) * u, cy - u - key.Y / 2);
            var restore = close - new Vector2(key.X + gap, 0);
            float right = restore.X - gap;
            Solid(p, new(w, h), finish.Inner);
            Solid(p, new(w, 2 * u), finish.High);
            Solid(p + new Vector2(0, h - 2 * u), new(w, 2 * u), finish.Rail);
            if (logical > 385)
            {
                string art = state.Item == NavItem.Home ? "seal" : StarNavigation.Find(state.Item).Art;
                float side = (slim ? 22 : 29) * u;
                Art(art, new(left, cy - side / 2), new(side));
                left += side + gap;
            }

            float titleScale = (tiny ? 13 : slim ? 15 : 17) / 16f;
            float numberScale = (tiny ? 13 : slim ? 15 : 18) / 16f;
            var label = tiny ? state.Item switch
            {
                NavItem.LeapOfFaith => "跳跳乐",
                NavItem.Cliffhanger => "营救",
                NavItem.GateRunner => "巡回",
                NavItem.ChocoboRacing => "竞赛",
                _ => state.Name
            } : state.Name;
            float titleSpace = Math.Min(FaceWidth(label, titleScale), (tiny ? 3 : 5) * Em * titleScale);
            // Account balance is independent of the activity and its HUD.
            string amount = $"{balance:N0} 金碟币";
            float amountW = FaceWidth(amount, numberScale);
            right -= amountW;
            Print(new(right, cy - Em * numberScale / 2), amount, finish.Sun, numberScale);
            right -= gap;

            void Stat(string text, uint tint, bool important = false, bool heart = false)
            {
                if (string.IsNullOrEmpty(text)) return;
                float scale = important ? numberScale : titleScale;
                float icon = heart ? 21 * u : 0;
                float room = right - left - gap - titleSpace - icon;
                if (FaceWidth(text, scale) > room)
                {
                    if (!important) return;
                    text = Fit(text, room, scale);
                }
                if (text.Length == 0) return;
                right -= FaceWidth(text, scale);
                Print(new(right, cy - Em * scale / 2), text, tint, scale);
                right -= icon;
                if (heart) Heart(new(right, cy - Em / 2), Em, tint,
                    !Calm && !state.Held && state.Stamina <= 15 ? Pulse() : 1);
                right -= gap;
            }
            string progress = tiny ? state.Readout.Replace(" / ", "/").Replace(" 跳", "跳") : state.Readout;
            float beforeProgress = right;
            Stat(progress, finish.Sun, true);
            if (state.Place.HasValue && beforeProgress > right && right - left > titleSpace + 3 * gap)
            {
                Solid(new(right - u, cy - 10 * u), new(2 * u, 20 * u), finish.Rail);
                right -= gap;
            }
            if (state.Stamina is float stamina && !tiny)
                Stat($"{stamina:0}%", stamina <= 15 ? 0xFF887Cu : finish.Aqua, heart: true);
            if (state.Place is int rank) Stat($"第 {rank} 名", finish.Aqua);
            if (logical > 473) Stat(state.Extra, finish.Aqua);
            float tracking = slim ? 0 : 1 / 17f;
            string title = Fit(label, right - left - label.Length * tracking * 17 * u, titleScale);
            Print(new(left, cy - Em * titleScale / 2), title, Ink, titleScale, tracking: tracking);
            left += FaceWidth(title, titleScale) + title.Length * tracking * 17 * u + gap;
            float detailScale = slim ? 14f / 16 : 1;
            if (logical > 315 && right - left > Em * 3.6f && state.Detail.Length > 0)
            {
                float bullet = logical > 473 ? 18 * u : 0;
                float room = right - left - bullet;
                string detail = state.Item == NavItem.ChocoboRacing && FaceWidth(state.Detail, detailScale) > room
                    ? state.Won && FaceWidth("已冲线", detailScale) <= room ? "已冲线" : ""
                    : Fit(state.Detail, room, detailScale);
                if (detail.Length > 0)
                {
                    if (bullet > 0)
                    {
                        Solid(new(left + 2 * u, cy - 2 * u), new(8 * u, 4 * u), finish.Sun);
                        Solid(new(left + 4 * u, cy - 4 * u), new(4 * u, 8 * u), finish.Sun);
                    }
                    left += bullet;
                    Print(new(left, cy - Em * detailScale / 2), detail,
                        state.Won ? finish.Sun : state.Held ? 0xFF9FD6u : finish.Sub, detailScale);
                    left += FaceWidth(detail, detailScale) + gap;
                }
            }
            if (!slim)
                for (float x = left; x <= right - 3 * u; x += 7 * u)
                    Solid(new(x, cy - 2 * u), new(3 * u, 4 * u), finish.Trim);
            if (WindowKey("Restore", restore, key)) nav.Minimized = false;
            WindowKey("CloseWindow", close, key);
            return MathF.Floor(restore.X - p.X - 1);

            string Fit(string text, float room, float scale)
            {
                if (FaceWidth(text, scale) <= room) return text;
                if (room < FaceWidth("…", scale)) return "";
                int n = text.Length;
                while (n > 0 && FaceWidth(text[..n] + "…", scale) > room) --n;
                return text[..n] + "…";
            }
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
            var canvas = GuidePixels.Grid.Canvas(new(width, height), Unit).Extent;
            // The final column may fall outside the CSS canvas at a fractional scale.
            float visible = Math.Min(width, MathF.Floor(canvas.X));
            clip.PushClipRect(p, p + new Vector2(visible, height), true);
            try
            {
                int w = Math.Clamp((int)MathF.Round(canvas.X * 64 / canvas.Y), 176, 480);
                float dx = canvas.X / w, dy = canvas.Y / 64;
                // Round both ends in screen coordinates so two tiles never leave a seam.
                void Draw(string id, int frame, int x, int y, int sw, int sh)
                {
                    var local = new Vector2(x * dx, y * dy);
                    var a = FloorPoint(local + new Vector2(.5f));
                    var b = FloorPoint(new Vector2((x + sw) * dx, (y + sh) * dy) + new Vector2(.5f));
                    Art(id, p + a, b - a, frame: frame, grid: new(local - a, new(sw * dx, sh * dy)));
                }
                string art = state.Art;
                bool race = art == "bird";
                bool narrow = w < 336;
                int land = race ? Race.Scene : state.Land(narrow);
                int f = state.Held ? 0 : StageFrame;
                float ratio = state.Fraction;
                int sx = (int)MathF.Round((w - 480) * (race ? Race.Anchor / 480f : .5f));
                // A race uses the same scenery, animation frame and focal point as the guide.
                Draw(race ? $"road{land}" : $"mini-land{land}", -1, sx, 0, 480, 64);
                // Sparse light planes share the guide's 24-position clock.
                string light = race ? $"breeze{land}" : land switch
                {
                    3 or 19 or 25 => "mini-night",
                    7 or 8 => "mini-sky",
                    _ => $"mini-light{land}"
                };
                Draw(light, f, sx, 0, 480, 64);
                if (art == "axe")
                {
                    // Match drawClearing. Narrow windows show just the end
                    // of the limb so the hanging lights clear the pointer.
                    if (w >= 430) Draw("mini-bower", f, 0, 0, 144, 64);
                    else if (w >= 284) Draw("mini-bower-short", f, 0, 0, 92, 64);
                    else if (w >= 248) Draw("mini-bower", f, w / 2 - 210, -2, 144, 64);
                    else Draw("mini-bower", f, Math.Min(-103, w / 2 - 206), -6, 144, 64);
                    if (w < 316) Draw("mini-hut", f, w - 56, 0, 56, 64);
                    else Draw("mini-lodge", f, w - 112, 0, 112, 64);
                }
                if (art == "keys" && w >= 388)
                {
                    int margin = Math.Min(8, (w - 380) / 4);
                    Draw("mini-phonograph", -1, margin, 10, 48, 46);
                    Draw("mini-pipes", -1, w - 48 - margin, 10, 48, 46);
                }
                if (race)
                {
                    // Round only once, in screen pixels. Moving a whole source texel
                    // at a time jumps 3–4 screen pixels and changes the sprite width.
                    void Moving(string id, int frame, float x, int y, int sw, int sh)
                    {
                        float top = MathF.Round(y * dy);
                        Art(id, p + new Vector2(x, top),
                            new(MathF.Round(sw * dx), MathF.Round((y + sh) * dy) - top), frame: frame);
                    }
                    void Rail(string id, float speed)
                    {
                        float tile = MathF.Max(1, MathF.Round(240 * dx));
                        float offset = Calm ? 0 : MathF.Round(ratio * speed * tile / 240) % tile;
                        for (float x = -offset; x < visible; x += tile) Moving(id, -1, x, 0, 240, 64);
                    }
                    if (!Race.Random) Rail($"mini-rail{land}", 624);
                    Rail("mini-floor", 1440);
                    Draw($"start-flag{land}", f, 0, 0, 40, 64);
                    Draw($"finish-flag{land}", f, w - 40, 0, 40, 64);
                    float x = MathF.Round(GuideRace.Left(w, 78, ratio * 100, w - 40 + 40 * GuideRace.MastOffset, 40) * dx);
                    int stride = StrideFrame;
                    if (!Calm && Race.Running && ratio is > .58f and < 1) Moving("mini-dust", stride, x - MathF.Round(52 * dx), 0, 92, 64);
                    Moving("runner", stride, x, 2, 78, 58);
                }
                else if (art is "leap" or "rescue" or "colossus")
                {
                    int mode = art == "leap" ? 0 : art == "rescue" ? 1 : 2;
                    float v = Platform(mode, state), q = v - Math.Min(7, (int)v);
                    int k = Math.Min(7, (int)v);
                    float scale = Math.Min(1, (w - 36) / 297f);
                    int islandWidth = (int)MathF.Round(40 * scale);
                    int rim = (int)MathF.Round(21 * scale);
                    int walker = (int)MathF.Round(32 * Math.Max(.70f, scale));
                    float X(float i) => 21 + i * (w - 42) / 8;
                    int Y(int i) => DeckHeight(i, mode);
                    for (int i = 0; i <= 8; i++)
                    {
                        int pose = i == 8 ? 16 + f % 8 : mode > 0 ?
                            state.Waiting && i == Math.Min(7, k + 1) ? f % 8 : 8 + f % 8 :
                            i <= v ? 8 + (f + i) % 8 : (f + i) % 8;
                        Draw($"mini-island{mode}", pose, (int)MathF.Round(X(i)) - (int)MathF.Round(20 * scale),
                            Y(i) - rim, islandWidth, 2 * rim);
                    }
                    float y = Y(k) + (Y(k + 1) - Y(k)) * q;
                    float arc = Math.Clamp(y - 31, 0, 13);
                    int walk = q is > .02f and < .97f && !state.Waiting ? f % 12 : 12 + f % 12;
                    Draw("mini-walker", walk, (int)MathF.Round(X(v) - walker / 2f - Math.Max(0, v - 7) * 14 * scale),
                        (int)MathF.Round(y - walker + 2 - (Calm ? 0 : MathF.Sin(q * MathF.PI) * arc)), walker, walker);
                }
                else if (land == 8) Draw("mini-" + art, f, (w - 160) / 2, 0, 160, 64);
                else
                {
                    int pose = Calm || state.Held ? 0 : (int)(SceneClock / 46 % 48);
                    string prefix = narrow ? "mini-fit-" : "mini-";
                    if ((pose & 1) != 0) prefix += "half-";
                    Draw(prefix + art, pose / 2, narrow ? sx + 72 : sx, 0, narrow ? 336 : 480, 64);
                    if (art == "air")
                    {
                        // Keep the moving brass and silver targets intact at every width.
                        int limit = narrow ? 78 : 158, room = w / 2 - limit;
                        int count = Math.Min(2, room / 37);
                        for (int i = 0; i < count; i++)
                        {
                            int distance = limit + (int)MathF.Round(room * (i + .5f) / count, MidpointRounding.AwayFromZero);
                            int left = (w + 1) / 2 - distance - 17;
                            int right = (w + 1) / 2 + distance - 17;
                            Draw("mini-target", i % 2 * 12 + (f + 5 * i) % 12, left, 0, 34, 44);
                            Draw("mini-target", (i + 1) % 2 * 12 + (f + 5 * i + 4) % 12, right, 0, 34, 44);
                        }
                    }
                    if (art == "claw")
                    {
                        Draw("mini-jamb", -1, 0, 0, 8, 64);
                        Draw("mini-jamb", -1, w - 8, 0, 8, 64);
                    }
                }
                if (state.Won && !Calm) Draw("mini-pop", f, w - 180, 0, 180, 64);
            }
            finally { clip.PopClipRect(); }
        }

        // The mini viewport is independent of the saved size of the full guide.
        public static Vector2 RibbonSize(float requested, float available)
        {
            var w = Math.Min(Math.Clamp(requested, 280, 976), Math.Max(240, available - 6));
            var content = w - 14;
            return new(w, 14 + (content <= 635 ? 32 : 38) + Math.Clamp(content * .13333f, 64, 128) + 6);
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

        private float RibbonContent(RibbonStatus state, int balance, Vector2 p, float w, float h, float top, float bar)
        {
            var scene = p + new Vector2(0, top);
            Fill(p, new(w, h), Night);
            float dragWidth = RibbonHeader(state, balance, p, w, top);
            var sceneHeight = Math.Max(1, h - top - bar);
            if (state.Art == "bird")
                state = state with { Progress = RaceDistance(state.Fraction, state.Held) };
            RibbonScene(state, scene, w, sceneHeight);
            var baseLine = p + new Vector2(0, h - bar);
            float u = Unit;
            // Shared 6px progress rail under the stage. Keep the separators even
            // when idle and never suggest a completed task without a live fraction.
            float shadow = MathF.Floor(u);
            Solid(baseLine - new Vector2(0, shadow), new(w, shadow), 0x090816);
            if (shadow < u)
                Fill(baseLine - new Vector2(0, shadow + 1), new(w, 1), 0x090816, (byte)MathF.Round(255 * (u - shadow)));
            Solid(baseLine, new(w, bar), 0x131024);
            float filled = MathF.Round(w * state.Fraction);
            if (filled > 0)
            {
                Solid(baseLine, new(filled, bar), 0xECA344);
                Solid(baseLine, new(filled, 2 * u), 0xFFE38D);
                Solid(baseLine + new Vector2(0, bar - u), new(filled, u), 0xB56249);
                Solid(baseLine + new Vector2(Math.Max(0, filled - 6 * u), 0), new(Math.Min(4 * u, filled), bar), 0xFFE789);
                Solid(baseLine + new Vector2(Math.Max(0, filled - 2 * u), -2 * u), new(Math.Min(3 * u, filled), bar + 2 * u), 0xFFF5C8);
            }
            var light = RibbonLight.For(state, SceneClock, Calm);
            if (light.Length > 0)
            {
                float x = MathF.Round(w * light.Start);
                float span = MathF.Round(w * (light.Start + light.Length)) - x;
                for (int n = 0; n < 7; n++)
                {
                    float left = MathF.Round(span * n / 7);
                    float right = MathF.Round(span * (n + 1) / 7);
                    if (right <= left) continue;
                    var atLight = baseLine + new Vector2(x + left, 0);
                    var alpha = (byte)(245 - 55 * Math.Abs(3 - n));
                    Fill(atLight, new(right - left, bar), light.Pending ? 0xF6A342u : 0xFFE17Bu, alpha);
                    Fill(atLight, new(right - left, Math.Min(bar, u * 2)), 0xFFF1A0, alpha);
                }
            }
            if (state.Item is not (NavItem.Home or NavItem.ChocoboRacing) &&
                ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(baseLine - new Vector2(0, 3 * u), baseLine + new Vector2(w, bar)))
            {
                string hint = !string.IsNullOrEmpty(state.MeterHint) ? state.MeterHint :
                    state.Progress != null ? state.Readout : "进行中，尚无可计算的总进度";
                if (!string.IsNullOrEmpty(hint)) ImGui.SetTooltip(hint);
            }
            for (int i = 1; i <= 10; i++)
                Fill(baseLine + new Vector2(MathF.Round(w * i / 10 - 2 * u), 0), new(MathF.Round(2 * u), bar), Shadow, 209);
            var at = ImGui.GetWindowPos();
            var size = ImGui.GetWindowSize();
            var dl = ImGui.GetWindowDrawList();
            dl.PushClipRect(at, at + size, false);
            Border(at, size, 2 * u, state.Won ? finish.Sun : finish.Rim);
            Border(at + new Vector2(2 * u), size - new Vector2(4 * u), 2 * u, finish.Trim);
            Corners(at, size, 13 * u, 3 * u);
            dl.PopClipRect();
            return dragWidth;
        }

        public float Ribbon(RibbonStatus state, int balance, int palette)
        {
            finish = Finishes[Math.Clamp(palette, 0, Finishes.Length - 1)];
            var p = Vector2.Round(Cursor);
            var size = ImGui.GetContentRegionAvail();
            float w = Math.Max(1, MathF.Floor(size.X)), h = Math.Max(1, MathF.Floor(size.Y));
            float top = MathF.Round((w <= 635 * Unit ? 32 : 38) * Unit);
            // Resolve the canvas first. The bottom rail absorbs the fractional CSS pixels.
            float sky = MathF.Round(Math.Clamp(w * .13333f, 64 * Unit, 128 * Unit));
            float bar = Math.Clamp(h - top - sky, MathF.Max(1, 6 * Unit - 2), 6 * Unit + 2);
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
            float dragWidth;
            try { dragWidth = RibbonContent(state, balance, p, w, h, top, bar); }
            finally { if (reveal) ImGui.GetWindowDrawList().PopClipRect(); }

            var widthChange = RibbonHandle(p, w, h);
            // Leave room for both title buttons and the resize handle.
            Hit("RibbonDrag", p, new(dragWidth, h), out bool over);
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
