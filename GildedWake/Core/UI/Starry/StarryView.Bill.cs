// SPDX-License-Identifier: AGPL-3.0-or-later
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private sealed record BillDetails(StablePrice[] Lines, string Limits, bool Travel)
    {
        // ReviewRetirement binds approval to all line items, even if totals match.
        public override string ToString() => string.Join<StablePrice>("/", Lines) + "/" + Limits;
    }

    // A cap is a spending guard, never another line item. Null gil means no pair
    // can be priced yet. Zero gil means the current bird can be kept.
    private static StablePrice BreedingBill(int? gil, int permits, int maxGil, int maxPermits, StablePrice[] items)
    {
        var lines = new List<StablePrice>();
        if (gil != 0) lines.Add(new("配种", Gil: gil));
        if (permits > 0) lines.Add(new("补证", Mgp: permits));
        lines.AddRange(items);
        var limits = new List<string>();
        if (maxGil > 0) limits.Add($"配种 {maxGil:N0} 金币");
        if (maxPermits > 0) limits.Add($"补证 {maxPermits:N0} 金碟币");
        var details = new BillDetails([.. lines], string.Join(" · ", limits), gil != 0);
        return new("预计花费", gil, permits + items.Sum(item => item.Mgp ?? 0), Details: details);
    }

    private sealed partial class StarryView
    {
#if STARRY_TEST
        public (Vector2 At, Vector2 Size, BillDetails? Hovered) BillTrace;
        public (Vector2 At, Vector2 Size) BillPopup;
#endif
        private void DrawBill(Form f, StablePrice price)
        {
            float u = Unit;
            string gil = price.Gil > 0 ? $"{price.Gil:N0} 金币" : "";
            string mgp = price.Mgp > 0 ? $"{price.Mgp:N0} 金碟币" :
                gil.Length > 0 ? "" : price.Gil == null ? "待配对" : "无需购买";
            float Width(string text) => text.Length == 0 ? 0 : Measure(text) / u + 2;
            float first = Width(gil), second = Width(mgp);
            float amounts = first + second + (first > 0 && second > 0 ? 28 : 0);
            float label = 28 + Width(price.Label) + 26;
            bool wrap = label + 36 + amounts > f.W;
            bool stack = amounts + 24 > f.W;
            f.Row(stack ? 96 : wrap ? 70 : 44, (p, s) =>
            {
                bool hover = ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(p, p + s);
                Solid(p, s, hover ? finish.High : finish.Low);
                Border(p, s, u, hover ? finish.Aqua : finish.Thin);
                var at = p + new Vector2(12, 12) * u;
                Art("mgp", at, new(20 * u));
                LineText(at + new Vector2(28 * u, 0), new(Width(price.Label) * u, 20 * u), price.Label, Ink, 16);
                var help = at + new Vector2((label - 17) * u, u);
                Border(help, new(17 * u, 18 * u), u, hover ? finish.Aqua : finish.Thin);
                LineText(help, new(17 * u, 18 * u), "?", finish.Aqua, 14, .5f, false);

                float right = p.X + s.X - 12 * u;
                float y = at.Y + (wrap ? 26 * u : 0);
                if (first > 0)
                {
                    float x = right - (stack ? first : amounts) * u;
                    LineText(new(x, y), new(first * u, 20 * u), gil, 0xFF9588u, 16);
                    if (second > 0 && !stack)
                        Solid(new(x + (first + 14) * u, y + 2 * u), new(u, 16 * u), finish.Thin);
                }
                if (second > 0)
                    LineText(new(right - second * u, y + (stack ? 26 * u : 0)), new(second * u, 20 * u), mgp, finish.Sun, 16);
                if (hover) ShowBill(p, s, price.Details!);
#if STARRY_TEST
                BillTrace = (p, s, hover ? price.Details : null);
#endif
            });
        }

        private void ShowBill(Vector2 p, Vector2 s, BillDetails details)
        {
            float u = Unit;
            float w = MathF.Min(440, frameSize.X / u - 16);
            float available = w - 28;
            var rows = details.Lines.Select(line =>
            {
                string text = line.Gil != null ? $"{line.Gil:N0} 金币" : line.Mgp == null ? "待配对" :
                    line.Mgp == 0 ? "使用背包道具" : $"{line.Mgp:N0} 金碟币";
                float valueWidth = FaceWidth(text, 15 / 16f) / u + 2;
                float labelWidth = available - valueWidth - 12;
                var label = Wrap(line.Label, labelWidth, 15);
                // On the narrow layout keep the rank suffix with the ability.
                if (label.Length > 1 && line.Label.Contains(" · "))
                    label = Wrap(line.Label.Replace(" · ", "\n"), labelWidth, 15);
                var note = line.Note == null ? [] : Wrap(line.Note, available, 13);
                return (label, note, text, valueWidth, ink: line.Gil != null ? 0xFF9588u : finish.Sun);
            }).ToArray();
            string[] limits = details.Limits.Length == 0 ? [] : Wrap("本轮上限　" + details.Limits, available, 13);
            if (limits.Length > 1) limits = Wrap("本轮上限　" + details.Limits.Replace(" · ", "\n　　　　　"), available, 13);
            float above = p.Y - frameAt.Y, below = frameAt.Y + frameSize.Y - p.Y - s.Y;
            float roomHeight = MathF.Max(above, below) / u - 12;
            int fixedHeight = 50 + rows.Sum(row => row.label.Length * 19) + (limits.Length > 0 ? 10 + limits.Length * 18 : 0);
            int notes = rows.Sum(row => row.note.Length * 17);
            bool showNotes = fixedHeight + notes + 2 * rows.Length <= roomHeight;
            int content = fixedHeight + (showNotes ? notes : 0);
            int gap = Math.Clamp((int)(roomHeight - content) / Math.Max(1, rows.Length), 2, 8);
            float h = content + gap * rows.Length;
            var size = new Vector2(MathF.Ceiling(w * u), MathF.Ceiling(h * u));
            float y = above >= size.Y + 12 * u || above >= below ? p.Y - size.Y - 6 * u : p.Y + s.Y + 6 * u;
            var desired = new Vector2(ImGui.GetMousePos().X - size.X / 2, y);
            var margin = new Vector2(6 * u);
            var at = FloorPoint(Vector2.Clamp(desired, frameAt + margin, frameAt + frameSize - margin - size));
            ImGui.SetNextWindowPos(at);
            ImGui.SetNextWindowSize(size);
            using var style = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, Vector2.Zero)
                .Push(ImGuiStyleVar.WindowBorderSize, 0f).Push(ImGuiStyleVar.PopupBorderSize, 0f);
            ImGui.BeginTooltip();
            try
            {
                at = ImGui.GetWindowPos();
                Solid(at, size, finish.Low);
                Border(at, size, u, finish.Rail);
                var cursor = at + new Vector2(14, 9) * u;
                var room = new Vector2(available, 20) * u;
                LineText(cursor, room, "费用明细", finish.Aqua, 15);
                if (details.Travel) LineText(cursor, room, "不含传送费", finish.Sub, 13, 1, false);
                cursor.Y += 25 * u;
                Solid(cursor, new(available * u, u), finish.Thin);
                cursor.Y += 5 * u;
                foreach (var row in rows)
                {
                    float labelHeight = row.label.Length * 19 + gap;
                    WriteLines(cursor, new((available - row.valueWidth - 12) * u, labelHeight * u), row.label, 15, 19, Ink);
                    LineText(cursor, new(available * u, (19 + gap) * u), row.text, row.ink, 15, 1, false);
                    cursor.Y += labelHeight * u;
                    if (showNotes && row.note.Length > 0)
                    {
                        float noteHeight = row.note.Length * 17 * u;
                        WriteLines(cursor - new Vector2(0, gap * .4f * u), new(available * u, noteHeight), row.note, 13, 17, finish.Sub);
                        cursor.Y += noteHeight;
                    }
                }
                if (limits.Length > 0)
                {
                    cursor.Y += 4 * u;
                    Solid(cursor, new(available * u, u), finish.Thin);
                    WriteLines(cursor + new Vector2(0, 6 * u), new(available * u, limits.Length * 18 * u), limits, 13, 18, finish.Sub);
                }
#if STARRY_TEST
                BillPopup = (at, size);
#endif
            }
            finally { ImGui.EndTooltip(); }
        }
    }
}
