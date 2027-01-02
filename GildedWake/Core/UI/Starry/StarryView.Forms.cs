using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    // Live bindings are deliberately separate from the geometry. Read the configuration
    // once, measure the rows, then invoke the handler exactly once on an actual click.
    private readonly record struct Flag(bool On, Action<bool>? Set, string? Hint = null);
    private readonly record struct Pick(string Current, string[] Labels, Action<int>? Select, string? Hint = null);
    private readonly record struct Count(int Value, int Min, int Max, Action<int>? Set, int Step = 1)
    {
        public void Save(long next)
        {
            int adjusted = (int)Math.Clamp(next, Min, Max);
            if (adjusted != Value) Set?.Invoke(adjusted);
        }
    }
    private readonly record struct Key(string Id, string Label, Action? Press, bool Primary = false,
        bool Stop = false, string? Hint = null, bool Link = false);

    private sealed partial class StarryView
    {
        private Vector2 frameAt, frameSize;
        private readonly HashSet<string> openRows = [];
        private string? pendingDialog;
        private string? activeDialog;
        private bool resetDialogScroll;
        private NavItem? lastSheet;
        private float WindowWidth => frameSize.X / Unit - 20;
        private bool Narrow => WindowWidth <= 900;
        private bool Stacked => WindowWidth <= 740;
        private bool Compact => WindowWidth <= 700;
        private int FieldFont => Stacked ? 15 : 16;
        private int LinkFont => Stacked ? 14 : 15;
        private float FieldLabel(string text) => FaceWidth(text, FieldFont / 16f) + (Compact ? 9 : 12) * Unit;
        // gallery.css switches panel padding at 790px, independently of the 900px header.
        private bool SmallPanel => WindowWidth <= 790;
        private float SheetPad => SmallPanel ? 15 : 21;
        private float RowGap => SmallPanel ? 12 : 14;
        private float PageGap => Stacked ? 12 : 16;
        public void Present(string id) => pendingDialog = id;
        public void Dismiss()
        {
            ImGui.CloseCurrentPopup();
            activeDialog = pendingDialog = null;
        }
        private bool OpenRow(string id) => openRows.Contains(id);

        // A single list of rows supplies both the measurements and the drawing. No
        // fixed-height inner child for collapsed controls or a second scrollable form.
        private sealed class Form(StarryView view, float width, float gap = 14)
        {
            private readonly List<(float Y, float H, int Space, Action<Vector2, Vector2> Paint)> rows = [];
            private int spaces;
            // An elastic gap between groups takes one share of any extra height.
            public void Space() => spaces++;
            public bool HasSpaces => spaces > 0;
            public float W { get; } = MathF.Max(1, width);
            public float H { get; private set; }
            public float Gap = gap;
            public void Row(float height, Action<Vector2, Vector2> draw, float? before = null)
            {
                if (rows.Count > 0) H += before ?? Gap;
                rows.Add((H, height, spaces, draw));
                H += height;
            }
            public void Draw(Vector2 at, float extraHeight = 0)
            {
                float u = Unit;
                float each = spaces > 0 ? Math.Max(0, extraHeight) / spaces : 0;
                foreach (var row in rows)
                    row.Paint(at + new Vector2(0, (row.Y + each * row.Space) * u), new(W * u, row.H * u));
            }
            public void Columns(int count, int minWidth, Action<int, Form> build, float gutter = 12, float? before = null, int? max = null, bool center = false, bool end = false)
            {
                if (count <= 0) return;
                int cols = Math.Clamp((int)((W + gutter) / (minWidth + gutter)), 1, Math.Min(count, max ?? count));
                float width = (W - gutter * (cols - 1)) / cols;
                for (int offset = 0; offset < count; offset += cols)
                {
                    var items = new Form[Math.Min(cols, count - offset)];
                    float h = 0;
                    for (int i = 0; i < items.Length; ++i)
                    {
                        build(offset + i, items[i] = new(view, width, Gap));
                        h = Math.Max(h, items[i].H);
                    }
                    Row(h, (p, _) =>
                    {
                        for (int i = 0; i < items.Length; ++i)
                            items[i].Draw(p + new Vector2(i * (width + gutter) * Unit, end ? (h - items[i].H) * Unit : center ? (h - items[i].H) * .5f * Unit : 0));
                    }, offset == 0 ? before : gutter);
                }
            }
            public void Heading(string title, Key? link = null, string? badge = null, bool arrow = true)
            {
                Row(32, (p, s) =>
                {
                    float right = link is { } key ? Math.Min(.53f * s.X, view.FaceWidth(key.Label, view.LinkFont / 16f) + (arrow ? 29 : 12) * Unit)
                        : badge != null ? Math.Min(s.X * .55f, Measure(badge) + 4 * Unit) : 0;
                    view.Caption(p + new Vector2(0, 6 * Unit), title, s.X - right);
                    var edge = p + new Vector2(s.X - right, 0);
                    if (link is { } button) view.LinkButton(button, edge, new(right, s.Y), arrow);
                    else if (badge != null) view.LineText(edge, new(right, s.Y), badge, view.finish.Aqua, 16, 1);
                });
            }
            public void Info(string label, string value, uint? tint = null, float? before = null)
            {
                bool stack = Measure(label) + Measure(value) > (W - 44) * Unit;
                int font = view.WindowWidth <= 531 ? 13 : 16;
                Row(stack ? 68 : font == 13 ? 40 : 44, (p, s) =>
                {
                    float u = Unit;
                    Solid(p, s, view.finish.Low);
                    Border(p, s, u, view.finish.Thin);
                    p.X += 14 * u;
                    s.X -= 28 * u;
                    var labelBox = new Vector2(stack ? s.X : Math.Min(s.X, Measure(label) + 3 * u), stack ? 30 * u : s.Y);
                    view.LineText(p, labelBox, label, view.finish.Sub, font, 0, false);
                    var delta = stack ? new Vector2(0, 30 * u) : new Vector2(labelBox.X + 6 * u, 0);
                    view.LineText(p + delta, s - delta, value, tint ?? view.finish.Aqua, font, stack ? 0 : 1);
                }, before);
            }
            public void Check(string id, string text, Flag flag, float? before = null, bool small = false, int height = 32)
            {
                int size = small ? 14 : view.FieldFont;
                var lines = view.Wrap(text, Math.Max(1, W - 31), size);
                Row(Math.Max(height, lines.Length * (size + 6)), (p, s) =>
                {
                    if (view.Hit(id, p, s, out bool over, flag.Set != null) && flag.Set != null) flag.Set(!flag.On);
                    view.CheckMark(p + new Vector2(0, s.Y / 2 - 10 * Unit), flag.On);
                    view.WriteLines(p + new Vector2(30 * Unit, 0), s, lines, size, size + 6,
                        flag.Set == null ? view.finish.Sub : Ink);
                    if (over && flag.Hint != null) ImGui.SetTooltip(flag.Hint);
                }, before);
            }
            public void Text(string text, int size = 15, uint? color = null, float? before = null, bool note = false, string? hint = null)
            {
                if (string.IsNullOrWhiteSpace(text)) return;
                var lines = view.Wrap(text, W - (note ? 34 : 0), size);
                int step = (int)MathF.Round(size * 1.5f);
                Row(lines.Length * step + (note ? 21 : 0), (p, s) =>
                {
                    if (note)
                    {
                        Solid(p, s, view.finish.Low);
                        Border(p, s, Unit, view.finish.Thin);
                        Solid(p, new(3 * Unit, s.Y), view.finish.Rail);
                        p.X += 17 * Unit;
                    }
                    view.WriteLines(p, s, lines, size, step, color ?? view.finish.Sub);
                    if (hint != null && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(p, p + s)) ImGui.SetTooltip(hint);
                }, before);
            }
            public void Select(string id, string label, Pick choice, bool stacked = false, float? before = null)
            {
                if (label.Length > 0 && (stacked || W - Measure(label) / Unit < 148))
                {
                    Text(label, view.FieldFont, before: before);
                    before = view.Stacked ? 6 : 4;
                    label = "";
                }
                Row(42, (p, s) => view.SelectBox(id, label, choice, p, s), before);
            }
            public void Number(string id, string label, Count value, bool stacked = false, float? before = null)
            {
                if (label.Length > 0 && (stacked || W - Measure(label) / Unit < 184))
                {
                    Text(label, view.FieldFont, before: before);
                    before = view.Stacked ? 6 : 4;
                    label = "";
                }
                Row(42, (p, s) => view.Stepper(id, label, value, p, s), before);
            }
            // Numeric settings use direct entry, unlike the round and ticket counters.
            public void NumericField(string id, string label, Count value, bool stacked = false)
            {
                float field = MathF.Max(86, W * .32f);
                if (stacked || W - field < 12 + Measure(label) / Unit)
                {
                    Text(label, view.FieldFont);
                    Row(41, (p, s) => view.EditCount(id, value, p, s), view.Stacked ? 6 : 4);
                }
                else Row(42, (p, s) =>
                {
                    float left = (W - field) * Unit;
                    view.LineText(p, new(left, s.Y), label, view.finish.Sub, view.FieldFont, shadow: false);
                    view.EditCount(id, value, p + new Vector2(left, 0), new(s.X - left, s.Y));
                });
            }
            public void LinkField(string id, string label, string value, Action? open, bool stacked = false, uint? chip = null, string? hint = null)
            {
                bool stack = stacked || W - Measure(label) / Unit < 138;
                if (stack) Text(label, view.FieldFont, hint: hint);
                Row(42, (p, s) =>
                {
                    float u = Unit;
                    float left = stack ? 0 : view.FieldLabel(label);
                    if (!stack) view.LineText(p, new(left, s.Y), label, view.finish.Sub, view.FieldFont, shadow: false);
                    p.X += left;
                    s.X -= left;
                    if (view.ButtonHit(id, ref p, s, out bool over, open != null)) open?.Invoke();
                    view.Tile(p, s, over);
                    float offset = 13;
                    if (chip is { } color)
                    {
                        Solid(p + new Vector2(13 * u, 12 * u), new(18 * u), color);
                        Border(p + new Vector2(13 * u, 12 * u), new(18 * u), u, view.finish.Rail);
                        offset += 25;
                    }
                    view.LineText(p + new Vector2(offset * u, 0), s - new Vector2((31 + offset) * u, 0), value,
                        open == null ? view.finish.Sub : over ? view.finish.Aqua : Ink, view.Stacked ? 14 : 16);
                    view.LineText(p + new Vector2(s.X - 28 * u, 0), new(15 * u, s.Y), "›", view.finish.Aqua, 20, .5f);
                    if (open == null) Fill(p, s, view.finish.Low, 121);
                    if (over && hint != null) ImGui.SetTooltip(hint);
                }, stack ? (view.Stacked ? 6 : 4) : null);
            }
            public void Button(Key key, float? before = null)
                => Row(key.Primary || key.Stop ? 46 : 42, (p, s) => view.DrawKey(key, p, s), before);
            public void Actions(Key first, Key? second = null, float? before = null)
            {
                before ??= Gap + 20;
                float h = first.Primary || first.Stop || second is { Primary: true } or { Stop: true } ? 46 : 42;
                if (second is not { } other)
                    Row(h, (p, s) => view.DrawKey(first, p, s), before);
                else if (W < 264 || Math.Max(Measure(first.Label), Measure(other.Label)) > (W - 45) * .5f * Unit)
                {
                    Button(first, before);
                    Button(other, 10);
                }
                else Row(h, (p, s) =>
                {
                    float gap = (view.Compact ? 9 : 14) * Unit;
                    s.X = (s.X - gap) * .5f;
                    view.DrawKey(first, p, s);
                    view.DrawKey(other, p + new Vector2(s.X + gap, 0), s);
                }, before);
            }
            public void Foldout(string id, string label, string detail, Action<Form> contents, float? before = null)
            {
                bool open = view.OpenRow(id);
                Row(42, (p, s) =>
                {
                    float u = Unit;
                    var shown = Ellipsis(label, s.X - 48 * u);
                    if (view.Fold(id, shown, open, p, s.X))
                    {
                        if (open) view.openRows.Remove(id);
                        else view.openRows.Add(id);
                    }
                    float room = s.X - Measure(shown) - 65 * u;
                    if (room > 50 * u)
                        view.LineText(p + new Vector2(s.X - room - 13 * u, 0), new(room, s.Y), detail, view.finish.Sub, view.WindowWidth <= 531 ? 13 : 14, 1, false);
                }, before);
                if (!open) return;
                float pad = W < 365 ? 10 : 15;
                var inner = new Form(view, W - pad * 2, 15);
                contents(inner);
                Row(inner.H + pad * 2, (p, s) =>
                {
                    Solid(p, s, view.finish.Base);
                    Border(p, s, Unit, view.finish.Thin);
                    inner.Draw(p + new Vector2(pad * Unit));
                }, 4);
            }
        }

        private string[] Wrap(string text, float width, int px)
        {
            float room = MathF.Max(1, width) * Unit;
            float scale = px / 16f;
            var lines = new List<string>();
            foreach (string paragraph in text.Split('\n'))
            {
                string rest = paragraph;
                while (rest.Length > 1 && FaceWidth(rest, scale) > room)
                {
                    int lo = 1, hi = rest.Length;
                    while (lo + 1 < hi)
                    {
                        int mid = (lo + hi) / 2;
                        if (FaceWidth(rest[..mid], scale) <= room) lo = mid;
                        else hi = mid;
                    }
                    if (lo > 1 && char.IsHighSurrogate(rest[lo - 1])) --lo;
                    lines.Add(rest[..lo]);
                    rest = rest[lo..].TrimStart();
                }
                lines.Add(rest);
            }
            return lines.ToArray();
        }

        private void WriteLines(Vector2 at, Vector2 size, string[] lines, int font, int step, uint tint)
        {
            float u = Unit;
            at.Y += (size.Y - ((lines.Length - 1) * step + font) * u) / 2;
            foreach (string line in lines)
            {
                Print(at, line, tint, font / 16f, false);
                at.Y += step * u;
            }
        }

        private void LineText(Vector2 at, Vector2 size, string label, uint tint, int font = 16,
            float align = 0, bool shadow = true)
        {
            if (size.X <= 0 || string.IsNullOrEmpty(label)) return;
            float scale = font / 16f;
            float width = FaceWidth(label, scale);
            if (width > size.X + .25f)
            {
                var full = label;
                label = Ellipsis(label, size.X / scale);
                width = FaceWidth(label, scale);
                while (label.Length > 1 && width > size.X + 1)
                {
                    label = label[..^2] + "…";
                    width = FaceWidth(label, scale);
                }
                if (ImGui.IsMouseHoveringRect(at, at + size)) ImGui.SetTooltip(full);
            }
            Print(at + new Vector2((size.X - width) * align, (size.Y - font * Unit) / 2), label, tint, scale, shadow);
        }

        private void LinkButton(Key action, Vector2 p, Vector2 size, bool arrow = true, int? font = null)
        {
            bool hit = ButtonHit(action.Id, ref p, size, out bool hover, action.Press != null);
            if (action.Link)
            {
                float span = Math.Min(size.X, FaceWidth(action.Label, LinkFont / 16f) + 20 * Unit);
                p.X += (size.X - span) / 2;
                size.X = span;
            }
            float mark = (size.X < 44 * Unit ? 12 : 15) * Unit;
            var box = size - new Vector2(arrow ? mark : 0, 0);
            LineText(p, box, action.Label, hover ? finish.Aqua : finish.Sub, font ?? LinkFont, arrow ? 1 : .5f);
            if (arrow) LineText(p + new Vector2(box.X, 0), new(mark, size.Y), "›", finish.Sun, Compact ? 16 : 20, .8f);
            if (hover && action.Hint != null) ImGui.SetTooltip(action.Hint);
            if (hit) action.Press?.Invoke();
        }
        private void DrawKey(Key key, Vector2 at, Vector2 size)
        {
            if (key.Link)
            {
                LinkButton(key, at, size);
                return;
            }
            bool hit = key.Primary || key.Stop ? GoldKey(key.Id, key.Label, at, size, key.Stop, key.Press != null) :
                FlatKey(key.Id, key.Label, at, size, key.Press != null);
            if (key.Press == null) Fill(at, size, finish.Low, 121);
            if (ImGui.IsItemHovered() && key.Hint != null) ImGui.SetTooltip(key.Hint);
            if (hit) key.Press?.Invoke();
        }

        private void SelectBox(string id, string label, Pick choice, Vector2 p, Vector2 s, bool centered = false)
        {
            float u = Unit;
            if (label.Length > 0)
            {
                float left = FieldLabel(label);
                LineText(p, new(left, s.Y), label, finish.Sub, FieldFont, shadow: false);
                p.X += left;
                s.X -= left;
            }
            string popup = "###EveningList" + id;
            bool enabled = choice.Select != null && choice.Labels.Length > 0;
            if (Hit(id, p, s, out bool over, enabled)) ImGui.OpenPopup(popup);
            if (over) Tile(p, s, true);
            else
            {
                Solid(p, s, finish.Low);
                Border(p, s, 2 * u, finish.Rail);
            }
            if (centered)
                LineText(p, s, choice.Current, enabled ? finish.Aqua : finish.Sub, 16, .5f, false);
            else
            {
                LineText(p + new Vector2(13 * u, 0), s - new Vector2(48 * u, 0), choice.Current, !enabled ? finish.Sub : over ? finish.Aqua : Ink);
                for (int i = 0; i < 4; ++i)
                    Solid(p + new Vector2(s.X + (i * 1.5f - 26) * u, (18 + 2 * i) * u), new((13 - 3 * i) * u, 2 * u), finish.Aqua);
            }
            if (over && choice.Hint != null) ImGui.SetTooltip(choice.Hint);
            using var colors = DeskColors();
            using var styles = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, new Vector2(13 * u, 5 * u))
                .Push(ImGuiStyleVar.SelectableTextAlign, new Vector2(0, .5f))
                .Push(ImGuiStyleVar.ItemSpacing, new Vector2(0, 3 * u))
                .Push(ImGuiStyleVar.PopupRounding, 0f);
            float w = Math.Max(100 * u, s.X);
            float max = Math.Min(408 * u, frameSize.Y * .68f);
            float h = Math.Min(max, (7 + 35 * choice.Labels.Length) * u);
            var viewport = ImGui.GetWindowViewport();
            float below = viewport.WorkPos.Y + viewport.WorkSize.Y - p.Y - s.Y;
            float y = below < h && p.Y - viewport.WorkPos.Y > below ? p.Y - h : p.Y + s.Y;
            ImGui.SetNextWindowSize(new(w, h));
            ImGui.SetNextWindowPos(Vector2.Max(viewport.WorkPos, Vector2.Min(new(p.X, y),
                viewport.WorkPos + viewport.WorkSize - new Vector2(w, h))));
            if (!ImGui.BeginPopup(popup, ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoResize)) return;
            try
            {
                if (ImGui.IsKeyPressed(ImGuiKey.Escape)) ImGui.CloseCurrentPopup();
                for (int i = 0; i < choice.Labels.Length; i++)
                {
                    string name = choice.Labels[i];
                    bool picked = choice.Current == name;
                    using var text = ImRaii.PushColor(ImGuiCol.Text, Shade(picked ? finish.Aqua : Ink));
                    bool choose = ImGui.Selectable(name + "###Pick" + i, picked, ImGuiSelectableFlags.None, new(0, 32 * u));
#if STARRY_TEST
                    if (Trace != null && ImGui.IsItemVisible())
                        Trace(id+"Option"+i, ImGui.GetItemRectMin(), ImGui.GetItemRectSize());
#endif
                    if (picked && ImGui.IsWindowAppearing()) ImGui.SetScrollHereY(.5f);
                    if (choose && enabled) choice.Select?.Invoke(i);
                    if (ImGui.IsItemHovered() && Measure(name) > ImGui.GetItemRectSize().X) ImGui.SetTooltip(name);
                }
            }
            finally { ImGui.EndPopup(); }
        }

        private IDisposable DeskColors() => ImRaii.PushColor(ImGuiCol.Text, Shade(Ink))
            .Push(ImGuiCol.TextDisabled, Shade(finish.Sub)).Push(ImGuiCol.FrameBg, Shade(finish.Low))
            .Push(ImGuiCol.FrameBgHovered, Shade(finish.Inner)).Push(ImGuiCol.FrameBgActive, Shade(finish.Low))
            .Push(ImGuiCol.Header, Shade(finish.High)).Push(ImGuiCol.HeaderHovered, Shade(finish.Trim))
            .Push(ImGuiCol.HeaderActive, Shade(finish.Rail)).Push(ImGuiCol.CheckMark, Shade(finish.Aqua))
            .Push(ImGuiCol.Button, Shade(finish.High)).Push(ImGuiCol.ButtonHovered, Shade(finish.Trim))
            .Push(ImGuiCol.ButtonActive, Shade(finish.Rail)).Push(ImGuiCol.Separator, Shade(finish.Thin))
            .Push(ImGuiCol.Border, Shade(finish.Rail)).Push(ImGuiCol.PopupBg, Shade(finish.Card));

        private void Stepper(string id, string label, Count count, Vector2 p, Vector2 s)
        {
            float u = Unit;
            if (label.Length > 0)
            {
                // Inline counters are 42 + 7 + 60 + 7 + 42px. Counters on their
                // own row use the full column and leave the centre editable.
                float left = Math.Max(s.X - 158 * u, Measure(label) + 12 * u);
                LineText(p, new(left, s.Y), label, finish.Sub, FieldFont, shadow: false);
                p.X += left;
                s.X -= left;
            }
            float key = MathF.Min(42 * u, s.X * .28f);
            float gap = MathF.Min(7 * u, s.X * .045f);
            Solid(p, s, finish.Low);
            Border(p, s, 2 * u, finish.Rail);
            DrawKey(new("Less" + id, "−", count.Set != null && count.Value > count.Min ? () => count.Save((long)count.Value - count.Step) : null),
                p, new(key, s.Y));
            DrawKey(new("More" + id, "+", count.Set != null && count.Value < count.Max ? () => count.Save((long)count.Value + count.Step) : null),
                p + new Vector2(s.X - key, 0), new(key, s.Y));
            p.X += key + gap;
            s.X -= 2 * (key + gap);
            EditCount(id, count, p, s, centered: true);
        }

        private void EditCount(string id, Count count, Vector2 p, Vector2 s, bool centered = false)
        {
            float u = Unit;
            int n = count.Value;
#if STARRY_TEST
            Trace?.Invoke("Edit" + id, p, s);
#endif
            if (count.Set == null)
            {
                Solid(p, s, finish.Low);
                LineText(p, s, n.ToString(), finish.Sub, 16, .5f);
                return;
            }
            using var colors = DeskColors();
            using var styles = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(6 * u, (s.Y - 16 * u) / 2))
                .Push(ImGuiStyleVar.FrameBorderSize, 0f).Push(ImGuiStyleVar.FrameRounding, 0f);
            ImGui.SetCursorScreenPos(p);
            ImGui.SetNextItemWidth(s.X);
            if (ImGui.InputInt("###Edit" + id, ref n, 0, 0, "%d", ImGuiInputTextFlags.AutoSelectAll)) count.Save(n);
            if (ImGui.IsItemActive()) Border(p, s, 2 * u, finish.Sun);
            else if (centered)
            {
                Solid(p, new(s.X, 2 * u), finish.Rail);
                Solid(p + new Vector2(0, s.Y - 2 * u), new(s.X, 2 * u), finish.Rail);
            }
            else Border(p, s, 2 * u, finish.Rail);
            if (!ImGui.IsItemActive())
            {
                Solid(p + new Vector2(2 * u), s - new Vector2(4 * u), finish.Low);
                if (!centered) s.X -= 14 * u;
                LineText(p, s, count.Value.ToString(), Ink, 16, centered ? .5f : 1f);
            }
        }

        // Put the gap *between* sections. ImGui excludes ItemSpacing after the
        // final item, so the page ends at its shadow, above the corner gutter.
        private void EndPanel(Vector2 origin, float height)
        {
            const int shadow = 4;
            float spacing = (PageGap - shadow) * Unit;
            using var gap = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, new Vector2(0, spacing));
            // Truncating a negative screen Y after scrolling would otherwise
            // round a fractional row differently above and below the viewport.
            Advance(Vector2.Round(origin), MathF.Round(height + PageGap * Unit) - spacing);
        }

        private void FormSection(Action<Form> build)
        {
            float u = Unit;
            var at = Cursor;
            float pad = SheetPad, w = Width;
            var f = new Form(this, w / u - 2 * pad, RowGap);
            build(f);
            float h = (f.H + 2 * pad) * u;
            PanelFrame(at, new(w, h));
            f.Draw(at + new Vector2(pad * u));
            EndPanel(at, h);
        }

        // .game-sheet, .play-poster and .print-slot from the approved guide. Heights
        // follow the taller column. The poster never forces a nested settings scroll.
        private void Sheet(NavItem item, string subtitle, Action<Form> build, Action<Form>? ticket = null,
            string? title = null, bool top = false)
        {
            float u = Unit, w = Width / u, gap = SmallPanel ? 10 : 16;
            var at = Cursor;
            float pad = SheetPad, inset = Narrow ? 11 : 14;
            float left = WindowWidth > 1024 ? .29f * w : Math.Max(180, .27f * w);
            if (item == NavItem.GateRunner && WindowWidth > 1024)
                left = Math.Clamp(frameSize.Y / u - 525, 232, Math.Max(232, left));
            left = Stacked ? w : MathF.Round(left * u) / u;
            float inner = left - 2 * inset;
            float pic = Stacked ? Math.Max(110, inner * .36f) : inner;
            float imageHeight = MathF.Round(pic * .7f * u) / u;
            string name = title ?? StarNavigation.Find(item).Label;
            var slot = new Form(this, inner, 7);
            ticket?.Invoke(slot);
            float tw = Stacked ? inner - pic - 12 : inner;
            int font = Narrow || tw < 195 ? 17 : 20;
            int line = font == 17 ? 23 : 27;
            float room = tw - (Stacked ? 0 : Narrow ? 56 : 66);
            var titleLines = Wrap(name, room, font);
            var subtitleLines = subtitle.Length == 0 ? Array.Empty<string>() : Wrap(subtitle, tw, LinkFont);
            int words = titleLines.Length * line + (subtitleLines.Length > 0 ? 3 + subtitleLines.Length * 21 : 0);
            float captionH = Stacked ? Math.Max(imageHeight, words) : Math.Max(88, words + 15);
            float artHeight = Stacked ? captionH : imageHeight + captionH;
            float poster = inset * 2 + artHeight + (slot.H > 0 ? 21 + slot.H : 0);
            float right = Stacked ? w : w - left - gap;
            var form = new Form(this, right - 2 * pad, RowGap);
            build(form);
            float h = form.H + pad * 2;
            var posterAt = at;
            if (!Stacked)
            {
                h = Math.Max(h, poster);
                // The timetable has a fixed filter ticket and a growing night sky.
                // Measure both columns from the same rows, including after filtering.
                if (item == NavItem.Timeline) poster = h;
                else
                {
                    // Other posters follow the viewport until the end of the sheet.
                    poster = Math.Clamp(frameSize.Y / u - 135, poster, h);
                    float roomAbove = ImGui.GetWindowPos().Y + 10 * u - at.Y;
                    if (poster * u + 10 * u <= ImGui.GetWindowHeight())
                        posterAt.Y += Math.Clamp(roomAbove, 0, (h - poster) * u);
                }
            }
            var baseAt = posterAt + new Vector2(inset * u);
            var bounds = new Vector2(left, poster) * u;
            PanelFrame(posterAt, bounds, true);
            Painting(item, baseAt - new Vector2(2), new Vector2(pic, imageHeight) * u + new Vector2(4));
            var captionAt = baseAt + (Stacked ? new Vector2(pic + 12, 0) : new Vector2(0, imageHeight)) * u;
            float y = (captionH - words) / 2 + (Stacked ? 0 : 4);
            float mid = y + titleLines.Length * line / 2f;
            float free = tw * u / 2;
            foreach (string text in titleLines)
            {
                LineText(captionAt + new Vector2(0, y * u), new(tw * u, line * u), text, finish.Sun, font, .5f);
                free = Math.Min(free, (tw * u - FaceWidth(text, font / 16f)) / 2);
                y += line;
            }
            y += 3;
            foreach (string text in subtitleLines)
            {
                LineText(captionAt + new Vector2(0, y * u), new(tw * u, 21 * u), text, finish.Sub, LinkFont, .5f, false);
                y += 21;
            }
            if (free > 30 * u && !Stacked)
                for (int side = -1; side <= 1; side += 2)
                {
                    var a = captionAt + new Vector2(side == -1 ? free - 13 * u : tw * u - free + 13 * u, mid * u);
                    Solid(a - new Vector2(side == 1 ? 0 : 17, 1) * u, new Vector2(17, 2) * u, finish.Trim);
                    Solid(a - new Vector2(1, 5) * u, new Vector2(2, 10) * u, finish.Sun);
                    Solid(a - new Vector2(3, 1) * u, new Vector2(6, 2) * u, finish.Sun);
                }
            if (slot.H > 0)
            {
                var topLeft = baseAt + new Vector2(0, (artHeight + 10) * u);
                for (float x = 0; x + 5 < inner; x += 11)
                    Solid(topLeft + new Vector2(x * u, 0), new(5 * u, 2 * u), finish.Rail);
                slot.Draw(topLeft + new Vector2(0, 11 * u));
            }
            float sky = poster - artHeight - 2 * inset - (slot.H > 0 ? slot.H + 21 : 0) + 8;
#if STARRY_TEST
            SheetSize = (poster, h, sky, inset);
#endif
            if (!Stacked && sky >= 42) Promenade(posterAt, bounds, sky * u, inset);
            var start = Stacked ? at + new Vector2(0, (poster + 13) * u) : at + new Vector2((left + gap) * u, 0);
            PanelFrame(start, new(right * u, h * u));
            float extra = h - 2 * pad - form.H;
            form.Draw(start + new Vector2(pad, pad + (top || form.HasSpaces ? 0 : extra / 2)) * u, extra);
            EndPanel(at, start.Y - at.Y + h * u);
        }

        private Vector2 Centred(Vector2 size) =>
            frameAt + FloorPoint((frameSize - size) * .5f);

        private void ShadePage()
        {
#if STARRY_TEST
            TraceOverlay?.Invoke(true);
#endif
            var backdrop = ImGui.GetWindowDrawList();
            backdrop.PushClipRect(frameAt, frameAt + frameSize, false);
            Fill(frameAt, frameSize, 0x080620, 210);
            backdrop.PopClipRect();
        }

        // Popups are opened in the same page window as their triggers, so closing
        // a detail view never leaves a child trapped behind its parent.
        private void Dialog(string id, string title, Action<Form> build, float width = 660,
            Key? accept = null, Key? back = null, bool withButtons = true,
            Action<Form>? header = null, Action<Form>? footer = null,
            float? fixedHeight = null, Vector2? padding = null, float titleGap = 15, float? listHeight = null)
        {
            string token = "###EveningDialog" + id;
            if (pendingDialog == id)
            {
                openRows.RemoveWhere(key => key.StartsWith(id + ".", StringComparison.Ordinal));
                activeDialog = id;
                resetDialogScroll = true;
                pendingDialog = null;
                ImGui.OpenPopup(token);
            }
            if (activeDialog != id) return;
            if (!ImGui.IsPopupOpen(token)) { activeDialog = null; return; }
            float u = Unit;
            float w = MathF.Min(width, frameSize.X / u - 30);
            var inset = padding ?? new Vector2(w > 500 ? 26 : 14);
            float pad = inset.X;
            float bodyTop = inset.Y + 32 + titleGap;
            float maxH = Math.Max(128, frameSize.Y / u - 36);
            var form = new Form(this, w - pad * 2, 15);
            build(form);
            var buttons = new Form(this, form.W);
            var fixedHeader = new Form(this, form.W, 10);
            header?.Invoke(fixedHeader);
            if (footer != null) footer(buttons);
            else if (withButtons)
            {
                var ok = accept ?? new Key("Accept" + id, "完成", Dismiss, true);
                if (back is { } left) buttons.Actions(left, ok);
                else buttons.Actions(ok);
            }
            float foot = buttons.H > 0 ? buttons.H + (footer == null ? 21 : 12) : 0;
            float top = bodyTop;
            // Always keep the page selector under the list, even if the window
            // is too short for a pinned search field as well.
            bool pinHeader = fixedHeader.H > 0 && maxH - top - inset.Y - foot - fixedHeader.H >= 60;
            if (pinHeader) top += fixedHeader.H + 12;
            else if (fixedHeader.H > 0)
            {
                var rows = build;
                build = f => { header!(f); rows(f); };
                form = new Form(this, form.W, 15);
                build(form);
            }
            float contentHeight = pinHeader && listHeight.HasValue ? listHeight.Value : form.H;
            float h = Math.Min(maxH, fixedHeight ?? (top + contentHeight + foot + inset.Y));
            bool scroll = form.H > h - top - foot - inset.Y + .5f;
            if (scroll)
            {
                form = new Form(this, w - 2 * pad - ImGui.GetStyle().ScrollbarSize / u - 2, 15);
                build(form);
            }
            var size = Vector2.Round(new Vector2(w, h) * u);
            var position = Centred(size);
            using var colors = DeskColors();
            using var styles = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, Vector2.Zero)
                .Push(ImGuiStyleVar.PopupBorderSize, 0f).Push(ImGuiStyleVar.PopupRounding, 0f)
                .Push(ImGuiStyleVar.ItemSpacing, Vector2.Zero);
            ImGui.SetNextWindowPos(position);
            ImGui.SetNextWindowSize(size);
            if (!ImGui.BeginPopup(token, ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoResize |
                ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)) return;
            try
            {
                // Draw above child windows so the whole page dims uniformly.
                ShadePage();
                var at = ImGui.GetWindowPos();
                PanelFrame(at, size, true);
                var bar = at + inset * u;
                LineText(bar, new((w - 2 * pad - 33) * u, 32 * u), title, Ink, 22);
                var x = bar + new Vector2((w - 2 * pad - 28) * u, 0);
                bool close = ButtonHit("Dismiss" + id, ref x, new(28 * u, 32 * u), out bool over);
                if (over || ImGui.IsWindowAppearing())
                    Border(x - new Vector2(3 * u), new Vector2(34, 38) * u, 2 * u, finish.Sun);
                for (int i = -3; i <= 3; i++)
                    for (int d = -1; d <= 1; d += 2)
                        Solid(x + new Vector2(13 + 2 * i, 15 + 2 * d * i) * u, new(2 * u), over ? finish.Aqua : finish.Sub);
                if (pinHeader) fixedHeader.Draw(at + new Vector2(pad, bodyTop) * u);
                var content = at + new Vector2(pad, top) * u;
                ImGui.SetCursorScreenPos(content);
                using (var paper = ImRaii.PushColor(ImGuiCol.ChildBg, Vector4.Zero))
                using (var child = ImRaii.Child("###DialogRows" + id,
                    new Vector2(w - pad * 2, Math.Max(20, h - top - foot - inset.Y)) * u, false,
                    scroll ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoScrollbar))
                {
                    if (child)
                    {
                        if (resetDialogScroll)
                        {
                            ImGui.SetScrollY(0);
                            resetDialogScroll = false;
                        }
                        var start = Cursor;
                        form.Draw(start);
                        Advance(start, MathF.Floor(form.H * u));
                    }
                }
                buttons.Draw(at + new Vector2(pad, h - inset.Y - buttons.H) * u);
                if (close || ImGui.IsKeyPressed(ImGuiKey.Escape) && ImGui.IsWindowFocused(ImGuiFocusedFlags.ChildWindows)) Dismiss();
            }
            finally
            {
#if STARRY_TEST
                TraceOverlay?.Invoke(false);
#endif
                ImGui.EndPopup();
            }
        }
    }
}
