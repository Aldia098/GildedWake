using System;
using System.Collections.Generic;
using System.Linq;

namespace Saucy;

public unsafe partial class PluginUI
{
    // Indices belong to the filtered view only. Values sent to the game are sheet row IDs.
    private sealed class GuideNameBook
    {
        internal const int PageSize = 40;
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
        internal string[] Labels => labels;
    }
}
