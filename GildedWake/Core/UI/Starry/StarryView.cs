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

    // Only the handful of display glyphs should be rasterized twice. Keep the atlas
    // small even when Dalamud scales both fonts for a high-DPI monitor.
    internal static ushort[] HeadingRanges => ("金碟夜航全部功能大厅与设置0123456789 …" +
        string.Concat(Areas.Select(a => a.Name)) + string.Concat(StarIndex.Select(s => s.Label)))
        .Distinct().Order().SelectMany(c => new ushort[] { c, c }).Append((ushort)0).ToArray();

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
            if (over) Solid(at, size, finish.Trim);
            Solid(at + new Vector2(0, size.Y * .26f), new(Unit, size.Y * .48f), finish.Rail);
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

    }
}
