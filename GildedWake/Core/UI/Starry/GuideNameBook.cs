using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace Saucy;

public unsafe partial class PluginUI
{
    // Indices belong to the filtered view only. Values sent to the game are sheet row IDs.
    private sealed class GuideNameBook
    {
        internal const int PageSize = 40;
        private string query = string.Empty;
        private bool goTop;
        private IReadOnlyList<(uint Id, string Text)> source = [];
        private IReadOnlyList<(uint Id, string Text)> all = [];
        internal static bool IsChineseWord(string word) => word.Length != 0 &&
            word.All(c => c is >= '\u3400' and <= '\u4dbf' or >= '\u4e00' and <= '\u9fff' or >= '\uf900' and <= '\ufaff');
        internal IReadOnlyList<(uint Id, string Text)> Matches { get; private set; } = [];
        internal int Page { get; private set; }
        internal int Pages => (Matches.Count + PageSize - 1) / PageSize;
        internal int Start => Page * PageSize;
        internal int End => Math.Min(Start + PageSize, Matches.Count);

        internal void Open(IReadOnlyList<(uint Id, string Text)> words, uint current)
        {
            if (!ReferenceEquals(source, words))
            {
                source = words;
                all = words.Where(row => IsChineseWord(row.Text)).ToArray();
            }
            Search(string.Empty);
            for (int i = 0; current != 0 && i < Matches.Count; i++)
                if (Matches[i].Id == current) { Jump(i / PageSize); break; }
        }

        internal void Search(string value)
        {
            query = value;
            string part = value.Trim().ToUpperInvariant();
            Matches = part.Length == 0 ? all
                : all.Where(x => x.Text.Contains(part, StringComparison.Ordinal)
                    || (part.Length == 1 && part[0] is >= 'A' and <= 'Z' && Initial(x.Text) == part[0])).ToArray();
            labels = Enumerable.Range(0, Pages).Select(BuildLabel).ToArray();
            Jump(0);
        }

        internal void Jump(int page)
        {
            Page = Math.Clamp(page, 0, Math.Max(0, Pages - 1));
            goTop = true;
        }

        // Derive the displayed range from the visible rows, including filtered results.
        private static readonly Dictionary<char, char> HanInitial = NameInitials
            .SelectMany(group => group.Characters.Select(c => (Character: c, group.Letter)))
            .ToDictionary(x => x.Character, x => x.Letter);
        private string[] labels = [];

        private static char Initial(string name) => HanInitial.GetValueOrDefault(name[0], '#');

        private string BuildLabel(int page)
        {
            int from = page * PageSize, end = Math.Min(from + PageSize, Matches.Count);
            char lo = Initial(Matches[from].Text), hi = lo;
            for (int i = from + 1; i < end; ++i)
            {
                char next = Initial(Matches[i].Text);
                if (next < lo) lo = next;
                if (next > hi) hi = next;
            }
            string range = lo == hi ? lo.ToString() : $"{lo}-{hi}";
            return $"{page + 1} / {Pages}    {range}";
        }

        internal string PageLabel(int page) => labels[page];

#if STARRY_TEST
        internal Action<string, Vector2, Vector2>? Trace;
#endif
        private bool Button(string id, string text, float width, bool selected = false)
        {
            bool clicked = ImGui.Button($"{(selected ? "◆ " : "")}{text}###{id}", new Vector2(width, 0));
            if (ImGui.IsItemHovered() && ImGui.CalcTextSize(text).X + ImGui.GetFontSize() > width)
                ImGui.SetTooltip(text);
#if STARRY_TEST
            Trace?.Invoke(id, ImGui.GetItemRectMin(), ImGui.GetItemRectSize());
#endif
            return clicked;
        }

        internal uint? Draw(bool first, uint current, string caption, string emptyLabel, float width,
            IReadOnlyList<(uint Id, string Text)> words)
        {
            string role = first ? "First" : "Second";
            string popup = "###GuideNameBook" + role;
            float e = ImGui.GetFontSize();
            if (current != 0 && !IsChineseWord(caption)) caption = "重新选择";
            if (Button("OpenName" + role, caption, width))
            {
                Open(words, current);
                ImGui.OpenPopup(popup);
            }
            if (!ImGui.IsPopupOpen(popup)) return null;
            var viewport = ImGui.GetWindowViewport();
            var style = ImGui.GetStyle();
            float desiredHeight = 2 * style.WindowPadding.Y + 11 * ImGui.GetFrameHeightWithSpacing()
                + ImGui.GetTextLineHeightWithSpacing() + 12;
            var size = Vector2.Min(viewport.WorkSize - new Vector2(18), new Vector2(42 * e, desiredHeight));
            using var background = ImRaii.PushColor(ImGuiCol.PopupBg, 0xFF3F2025u);
            using var border = ImRaii.PushColor(ImGuiCol.Border, 0xFF905675u);
            using var text = ImRaii.PushColor(ImGuiCol.Text, 0xFFDFF5FFu);
            using var tile = ImRaii.PushColor(ImGuiCol.Button, 0xFF604040u);
            using var hover = ImRaii.PushColor(ImGuiCol.ButtonHovered, 0xFF694B33u);
            using var press = ImRaii.PushColor(ImGuiCol.ButtonActive, 0xFF7D6340u);
            ImGui.SetNextWindowSize(size);
            ImGui.SetNextWindowPos(viewport.WorkPos + (viewport.WorkSize - size) * .5f, ImGuiCond.Appearing);
            if (!ImGui.BeginPopup(popup, ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoResize)) return null;
            try
            {
                bool appearing = ImGui.IsWindowAppearing();
                if (appearing || !ReferenceEquals(source, words)) Open(words, current);
                float space = ImGui.GetContentRegionAvail().X;
                float gap = ImGui.GetStyle().ItemSpacing.X;
                float key = Math.Min(space * .26f, 5.3f * e);
                ImGui.TextColored(new Vector4(1f,.84f,.49f,1f), first ? "名字前半" : "名字后半");
                ImGui.SameLine();
                ImGui.TextDisabled(Matches.Count == 0 ? "没有匹配的词条" : $"{Start + 1:N0} – {End:N0} / {Matches.Count:N0} 个词条");
                if (space >= 21 * e)
                {
                    ImGui.SameLine(space - 2.4f * e);
                    if (ImGui.SmallButton("关闭")) ImGui.CloseCurrentPopup();
                }
                if (appearing) ImGui.SetKeyboardFocusHere();
                ImGui.SetNextItemWidth(Math.Max(e, space - key - gap));
                if (ImGui.InputTextWithHint("###GuideWordFilter", "中文词条或拼音首字母", ref query, 64)) Search(query);
                ImGui.SameLine();
                uint? result = Button("EmptyName", emptyLabel, key) ? 0u : null;
                if (Matches.Count == 0)
                {
                    if (Button("ClearWords", "查看全部", space)) Search(string.Empty);
                }
                else
                {
                    if (ImGui.IsWindowFocused())
                    {
                        if (ImGui.IsKeyPressed(ImGuiKey.PageUp)) Jump(Page - 1);
                        if (ImGui.IsKeyPressed(ImGuiKey.PageDown)) Jump(Page + 1);
                    }
                    using (ImRaii.Disabled(Page == 0))
                        if (Button("PrevPage", "上一页", key)) Jump(Page - 1);
                    ImGui.SameLine();
                    ImGui.SetNextItemWidth(Math.Max(e, space - 2 * (key + gap)));
                    using (var pages = ImRaii.Combo("###GuideWordPage", PageLabel(Page)))
                    {
                        if (pages)
                        {
                            for (int i = 0; i < Pages; i++)
                            {
                                if (ImGui.Selectable(PageLabel(i), Page == i)) Jump(i);
                                if (Page == i) ImGui.SetItemDefaultFocus();
                            }
                        }
                    }
                    ImGui.SameLine();
                    using (ImRaii.Disabled(Page + 1 >= Pages))
                        if (Button("NextPage", "下一页", key)) Jump(Page + 1);
                    using var list = ImRaii.Child("###GuideWords", Vector2.Zero, false);
                    if (list)
                    {
                        bool reveal = goTop;
                        if (goTop) { ImGui.SetScrollY(0); goTop = false; }
                        float row = ImGui.GetContentRegionAvail().X;
                        float longest = 7.1f * e;
                        for (int i = Start; i < End; i++)
                            longest = Math.Max(longest, ImGui.CalcTextSize(Matches[i].Text).X + 2.6f * e);
                        int columns = Math.Clamp((int)((row + gap) / (longest + gap)), 1, 5);
                        float cell = (row - (columns - 1) * gap) / columns;
                        for (int i = Start; i < End; i++)
                        {
                            if ((i - Start) % columns != 0) ImGui.SameLine();
                            var word = Matches[i];
                            if (Button("Word" + word.Id, word.Text, cell, word.Id == current)) result = word.Id;
                            if (reveal && word.Id == current) ImGui.SetScrollHereY(.5f);
                        }
                    }
                }
                if (result.HasValue) ImGui.CloseCurrentPopup();
                return result;
            }
            finally { ImGui.EndPopup(); }
        }
    }
}
