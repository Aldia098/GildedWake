// SPDX-License-Identifier: AGPL-3.0-or-later
using Dalamud.Bindings.ImGui;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private sealed record Registration(uint First, uint Last, string Prefix, string Suffix,
        Func<IReadOnlyList<(uint Id, string Text)>> Words, Action<bool, uint> Set);
    private readonly record struct Plumage(byte Id, string Name, uint Tint, bool Owned);
    private sealed record Feathers(byte Current, string Name, uint? Tint, Func<Plumage[]> List, Action<byte> Set);
    private readonly record struct InheritedSkill(byte Id, string Name, bool Available);
    private sealed record Heredity(byte Current, string Name, Func<InheritedSkill[]> List, Action<byte> Set);

    private sealed partial class StarryView
    {
        private readonly GuideNameBook nameList = new();
        private string wordQuery = "", featherQuery = "";
        private bool prefix;
        private bool ownedOnly;
        private string skillQuery = "";
        private bool availableSkills;
        private bool selectLearned;
        private void NameFields(Form f, Registration tag)
        {
            void Choose(bool first)
            {
                prefix = first;
                nameList.Open(tag.Words(), first ? tag.First : tag.Last);
                wordQuery = "";
                Present("RegisterName");
            }
            f.Columns(2, 180, (i, c) =>
            {
                if (i == 0) c.LinkField("NameFirst", "名字前半", tag.First == 0 ? "随机" : tag.Prefix, () => Choose(true), true);
                else c.LinkField("NameLast", "名字后半", tag.Last == 0 ? "不加后半" : tag.Suffix, tag.First == 0 ? null : () => Choose(false), true);
            });
            f.Info("登记名预览", tag.First == 0 ? "随机" : tag.Prefix + (tag.Last == 0 ? "" : tag.Suffix));
        }

        private void FilterRow(Form f, string id, string prompt, string query, Action<string> update, Key clear)
        {
            f.Row(42, (p, s) =>
            {
                float button = Math.Min(s.X * .45f, FaceWidth(clear.Label, 1) + 28 * Unit);
                if (ImGui.IsWindowAppearing()) ImGui.SetKeyboardFocusHere();
                EditBox(id, prompt, query, 64, v => { update(v); resetDialogScroll = true; }, p, new(s.X - button - 12 * Unit, s.Y));
                DrawKey(clear, p + new Vector2(s.X - button, 0), new(button, s.Y));
            });
        }

        private void ChoiceTile(string id, string label, bool chosen, Action action, Vector2 p, Vector2 s, uint? color = null)
        {
            bool hit = ButtonHit(id, ref p, s, out bool over);
            Tile(p, s, over, chosen);
            if (color is { } tint)
            {
                var pos = p + new Vector2(9 * Unit, (s.Y - 18 * Unit) / 2);
                Solid(pos, new(18 * Unit), tint);
                Border(pos, new(18 * Unit), Unit, finish.Rail);
                p.X += 34 * Unit;
                s.X -= 42 * Unit;
            }
            else { p.X += 4 * Unit; s.X -= 8 * Unit; }
            LineText(p, s, label, chosen || over ? finish.Aqua : Ink, color == null ? 16 : 15, color == null ? .5f : 0);
            if (over && Measure(label) > s.X) ImGui.SetTooltip(label);
            if (hit) action();
        }

        public void NameDialog(Registration tag)
        {
            void PickWord(uint id)
            {
                tag.Set(prefix, id);
                Dismiss();
            }
            void JumpTo(int page)
            {
                nameList.Jump(page);
                resetDialogScroll = true;
            }
            Dialog("RegisterName", prefix ? "名字前半" : "名字后半", f =>
            {
                if (nameList.Matches.Count == 0) { f.Text("没有匹配的词条。可输入中文或拼音首字母。", note: true); return; }
                f.Columns(nameList.End - nameList.Start, 100, (i, c) =>
                {
                    var row = nameList.Matches[i + nameList.Start];
                    c.Row(36, (p, s) => ChoiceTile("Word" + row.Id, row.Text, row.Id == (prefix ? tag.First : tag.Last),
                        () => PickWord(row.Id), p, s));
                }, gutter: 7, max: 5);
            }, 720, header: f =>
            {
                FilterRow(f, "Words", "中文词条或拼音首字母", wordQuery, q => { wordQuery = q; nameList.Search(q); },
                    new("RandomWord", prefix ? "随机" : "不加后半", () => PickWord(0)));
                f.Row(18, (p, s) => LineText(p, s, nameList.Pages == 0 ? "0 个词条" :
                    $"{nameList.Start + 1:N0} – {nameList.End:N0} / {nameList.Matches.Count:N0} 个词条", finish.Sub, 14, shadow: false));
            }, footer: f =>
            {
                f.Row(42, (p, s) =>
                {
                    int i = nameList.Page;
                    bool narrow = f.W < 365;
                    float width = (narrow ? 38 : 76) * Unit, gap = (narrow ? 4 : 8) * Unit;
                    DrawKey(new("PrevWord", narrow ? "‹" : "上一页", i > 0 ? () => JumpTo(i - 1) : null), p, new(width, s.Y));
                    DrawKey(new("NextWord", narrow ? "›" : "下一页", i + 1 < nameList.Pages ? () => JumpTo(i + 1) : null),
                        p + new Vector2(s.X - width, 0), new(width, s.Y));
                    var center = p + new Vector2(width + gap, 0);
                    var mid = new Vector2(s.X - 2 * (width + gap), s.Y);
                    SelectBox("WordPage", "", new(nameList.Pages == 0 ? "—" : nameList.PageLabel(i), nameList.Labels, JumpTo), center, mid, centered: true);
                });
            }, fixedHeight: 592, padding: frameSize.X < 660 * Unit ? new(13, 16) : new(23, 21), titleGap: 11);
        }

        private void OpenHeredity(bool learned)
        {
            selectLearned = learned;
            skillQuery = "";
            availableSkills = false;
            Present("Heredity");
        }

        private void HeredityDialog(Heredity selection)
        {
            if (activeDialog != "Heredity" && pendingDialog != "Heredity") return;
            void Select(byte id) { selection.Set(id); Dismiss(); }
            var query = skillQuery.Trim();
            var matches = Array.FindAll(selection.List(), s => (!availableSkills || s.Available) &&
                s.Name.Contains(query, StringComparison.OrdinalIgnoreCase));
            Dialog("Heredity", selectLearned ? "选择后天技能" : "选择先天技能", f =>
            {
                if (matches.Length == 0) f.Text("没有匹配的技能。", note: true);
                f.Columns(matches.Length, 154, (i, c) =>
                {
                    var skill = matches[i];
                    c.Row(40, (p, s) => ChoiceTile("Skill" + skill.Id, skill.Name, skill.Id == selection.Current, () => Select(skill.Id), p, s));
                }, gutter: 8, max: 4);
            }, 780, header: f =>
            {
                FilterRow(f, "Skills", "搜索技能名称", skillQuery, q => skillQuery = q, new("FreeSkill", "不限技能", () => Select(0)));
                f.Check("OwnedSkill", selectLearned ? "只看当前已学或背包中有教材的技能" : "只看当前赛鸟或证书已有的技能", new(availableSkills,
                    v => { availableSkills = v; resetDialogScroll = true; }), small: true, height: 26);
                f.Text(selectLearned ? "羽色、星级和先天达标后才学。已排除与先天同类的技能。" :
                    "按技能等级精确匹配。已排除与后天同类的技能。", 14);
            }, withButtons: false, listHeight: MathF.Round(frameSize.Y / Unit * .47f));
        }

        private void OpenColours()
        {
            featherQuery = "";
            ownedOnly = false;
            Present("Colours");
        }

        private void FeatherDialog(Feathers selection)
        {
            if (activeDialog != "Colours" && pendingDialog != "Colours") return;
            var rows = selection.List();
            var owned = Array.FindAll(rows, r => r.Owned);
            bool showOwned = featherQuery.Length == 0 && !ownedOnly && owned.Length > 0;
            void Select(byte id) { selection.Set(id); Dismiss(); }
            void Grid(Form f, string key, Plumage[] entries)
            {
                f.Columns(entries.Length, 108, (i, c) =>
                {
                    var dye = entries[i];
                    c.Row(42, (p, s) => ChoiceTile(key + dye.Id, dye.Name, dye.Id == selection.Current, () => Select(dye.Id), p, s, dye.Tint));
                }, gutter: 8, max: 6);
            }
            var matches = Array.FindAll(rows, r => (r.Owned || !ownedOnly) && r.Name.Contains(featherQuery.Trim(), StringComparison.OrdinalIgnoreCase));
            // Like #all-colors in the preview, only the list of results scrolls.
            // Size it against the plugin frame, independently of game resolution.
            Dialog("Colours", "选择目标羽色", f =>
            {
                if (matches.Length > 0) Grid(f, "Colour", matches);
                else f.Text("没有匹配的羽色。", note: true);
            }, 800, header: f =>
            {
                FilterRow(f, "Dyes", "搜索羽色", featherQuery, q => featherQuery = q, new("FreeColour", "不限羽色", () => Select(0)));
                f.Columns(2, 145, (i, line) =>
                {
                    if (i == 0) line.Text(showOwned ? "现有赛鸟或证书中的羽色" : "按羽色筛选", 14);
                    else line.Check("OwnedOnly", "只显示已有羽色", new(ownedOnly, v => { ownedOnly = v; resetDialogScroll = true; }), small: true, height: 24);
                }, before: 15, center: true);
                f.Gap = 15;
                if (showOwned) Grid(f, "OwnedColour", owned);
                f.Text((ownedOnly ? "已有羽色" : featherQuery.Length == 0 ? "全部羽色" : "搜索结果") + " · " + matches.Length, 14, before: 15);
            }, withButtons: false, listHeight: MathF.Round(frameSize.Y / Unit * .47f));
        }
    }
}
