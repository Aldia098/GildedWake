using Dalamud.Bindings.ImGui;
using System;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private sealed record Ledger(int Balance, Stats Session, Stats Total, Func<Stats, Report[]> Reports, Action<bool> Reset);
    private sealed partial class StarryView
    {
        private bool lifetime;
        private int moneyTab;
        private int moneyPage;
        private static readonly string[] Scopes = ["本次", "累计"];
        private static readonly string[] Filters = ["全部记录", "收入", "支出"];

        private void Stat(Form cell, string label, string amount, string? help = null)
        {
            cell.Row(Compact ? 76 : 82, (p, s) =>
            {
                Solid(p, s, finish.Low);
                Border(p, s, Unit, finish.Thin);
                if (help != null && ImGui.IsMouseHoveringRect(p, p + s)) ImGui.SetTooltip(help);
                int font = FaceWidth(amount, 20 / 16f) > s.X - 8 * Unit ? 15 : 20;
                LineText(p + new Vector2(0, 10 * Unit), new(s.X, 36 * Unit), amount, Ink, font, .5f);
                LineText(p + new Vector2(0, 47 * Unit), new(s.X, 23 * Unit), label, finish.Sub, 14, .5f, false);
            });
        }

        private void Snapshot(Stats stats)
        {
            Dialog("Snapshot", "本次统计", f =>
            {
                long delta = stats.Income - stats.SpentMgp;
                f.Columns(2, 248, (i, c) =>
                {
                    if (i == 0) c.Info("金碟币净变化", $"{(delta > 0 ? "+" : "")}{delta:N0} 金碟币");
                    else c.Info("保留明细", $"{stats.Ledger.Count} / {Stats.LedgerLimit} 条");
                });
                Changes(f, stats.ReadPage(0, 0), 0, false);
            }, accept: new("FullStats", "完整统计与明细", () =>
            {
                Dismiss();
                lifetime = false;
                moneyPage = moneyTab = 0;
                nav.Requested = NavItem.Stats;
            }, true));
        }

        private void Changes(Form f, Stats.LedgerPage page, int filter, bool total)
        {
            int shown = 0;
            foreach (var change in page.Rows)
            {
                var detail = change.Gil != 0 ? $"{change.Gil:N0} 金币" : $"{(change.Mgp > 0 ? "+" : "")}{change.Mgp:N0} 金碟币";
                string time = change.Time.ToLocalTime().ToString(total ? "MM-dd HH:mm" : "HH:mm:ss");
                f.Info(time + "  " + change.Activity, detail, change.Mgp > 0 ? finish.Aqua : finish.Sun, shown++ == 0 ? null : 5);
            }
            if (shown == 0) f.Text(filter == 0 ? "这里还没有记录。结算后可查看最近的收支。" : "当前筛选下没有记录。", note: true);
        }

        private void LedgerControls(Form f, Stats.LedgerPage page)
        {
            bool inline = f.W >= 788;
            bool narrow = f.W < 460;
            string summary = page.Count == Stats.LedgerLimit ? $"仅保留最近 {Stats.LedgerLimit} 条" :
                $"共 {page.Count} 条 · 最多保留 {Stats.LedgerLimit} 条";
            void Pager(Vector2 p, Vector2 s)
            {
                if (page.Pages == 1)
                {
                    LineText(p, s, summary, finish.Sub, 14, .5f);
                    return;
                }
                float w = (f.W < 300 ? 43 : 80) * Unit;
                int i = page.Index;
                DrawKey(new("PrevMoney", f.W < 300 ? "‹" : "上一页", i > 0 ? () => moneyPage = i - 1 : null), p, new(w, s.Y));
                DrawKey(new("NextMoney", f.W < 300 ? "›" : "下一页", i + 1 < page.Pages ? () => moneyPage = i + 1 : null),
                    p + new Vector2(s.X - w, 0), new(w, s.Y));
                string label = $"第 {i + 1} / {page.Pages} 页";
                if (!narrow) label += "  ·  " + summary;
                LineText(p + new Vector2(w, 0), new(s.X - 2 * w, s.Y), label, finish.Sub, 14, .5f);
            }
            f.Row(42, (p, s) =>
            {
                float width = 136 * Unit;
                Caption(p + new Vector2(0, 11 * Unit), "收支明细", inline ? width : s.X - width - 8 * Unit);
                if (inline)
                {
                    float span = Math.Min(518 * Unit, s.X - 2 * width - 24 * Unit);
                    Pager(p + new Vector2((s.X - span) / 2, 0), new(span, s.Y));
                }
                SelectBox("MoneyTab", "", new(Filters[moneyTab], Filters, i => { moneyTab = i; moneyPage = 0; }),
                    p + new Vector2(s.X - width, 0), new(width, s.Y));
            });
            if (inline) return;
            if (page.Pages == 1 || narrow) f.Text(summary, 14, note: true);
            if (page.Pages > 1) f.Row(42, Pager);
        }

        public void StatsPage(Ledger book)
        {
            var stats = lifetime ? book.Total : book.Session;
            int scope = lifetime ? 1 : 0;
            long delta = stats.Income - stats.SpentMgp;
            var rows = book.Reports(stats);
            Sheet(NavItem.Stats, "收支与游玩记录", f =>
            {
                f.Row(32, (p, s) =>
                {
                    float right = Math.Min(150 * Unit, s.X * .55f);
                    Caption(p + new Vector2(0, 6 * Unit), Scopes[scope] + "统计", s.X - right);
                    var cash = book.Balance.ToString("N0");
                    var value = cash + (right < 120 * Unit ? "" : " 金碟币");
                    float dx = FaceWidth(value, 1) + 28 * Unit;
                    if (dx <= right) Art("mgp", p + new Vector2(s.X - dx, 5 * Unit), new(21 * Unit));
                    LineText(p + new Vector2(s.X - right, 0), new(right, s.Y), value, finish.Sun, 16, 1);
                });
                f.Select("Scope", "统计范围", new(Scopes[scope], Scopes, i => { lifetime = i == 1; moneyPage = 0; }));
                f.Columns(4, 110, (i, c) =>
                {
                    var (label, amount) = i switch
                    {
                        0 => ("获得金碟币", stats.Income.ToString("N0")),
                        1 => ("花费金碟币", stats.SpentMgp.ToString("N0")),
                        2 => ("金碟币净变化", $"{(delta >= 0 ? "+" : "")}{delta:N0}"),
                        _ => ("花费金币", stats.SpentGil.ToString("N0"))
                    };
                    Stat(c, label, amount);
                }, gutter: Compact ? 6 : 12, max: f.W < 480 ? 2 : 4);
                const string help = "旧明细移除后仍计入总额。按住 Ctrl 重置所选统计。";
                bool slim = f.W < 460;
                if (slim) f.Text(help, 14);
                f.Row(32, (p, s) =>
                {
                    float w = (Compact ? 68 : 72) * Unit;
                    if (!slim) LineText(p, new(s.X - w, s.Y), help, finish.Sub, 14, 0, false);
                    if (!slim) p.X += s.X - w;
                    bool allow = ImGui.GetIO().KeyCtrl && (rows.Length > 0 || stats.Ledger.Count > 0);
                    if (ButtonHit("ResetStats", ref p, new(w, s.Y), out bool over, allow))
                    {
                        moneyPage = moneyTab = 0;
                        book.Reset(lifetime);
                    }
                    LineText(p, new(w, s.Y), "重置" + Scopes[scope], allow ? over ? finish.Aqua : Ink : finish.Rim, Compact ? 14 : 15, .5f);
                    if (ImGui.IsItemHovered()) ImGui.SetTooltip("按住 Ctrl 点击，只重置" + Scopes[scope] + "统计。");
                }, slim ? 9 : null);
            });

            if (rows.Length > 0) FormSection(f =>
            {
                f.Heading("按项目查看");
                long income = stats.Income;
                f.Columns(rows.Length, 360, (i, c) =>
                {
                    var row = rows[i];
                    string name = row.Name + (row.Games > 0 ? $" · {row.Games:N0} {row.CountUnit}" : "");
                    string amount = row.Amount;
                    bool stack = FaceWidth("› " + name + amount, 1) > (c.W - 14) * Unit;
                    bool share = income > 0 && row.Earnings > 0;
                    int head = stack ? 51 : 27;
                    c.Row(head + (share ? 30 : 4), (p, s) =>
                    {
                        bool expanded = OpenRow(row.Id);
                        if (ButtonHit(row.Id, ref p, s, out bool over))
                        {
                            if (expanded) openRows.Remove(row.Id);
                            else openRows.Add(row.Id);
                        }
                        float w = stack ? s.X : FaceWidth(amount, 1) + 10 * Unit;
                        LineText(p, new(stack ? s.X : s.X - w, 27 * Unit), (expanded ? "▾ " : "› ") + name, over ? finish.Aqua : Ink);
                        var color = share ? finish.Aqua : row.Fees > 0 || row.Gil > 0 ? finish.Sun : finish.Sub;
                        LineText(p + new Vector2(s.X - w, (head - 27) * Unit), new(w, 27 * Unit), amount, color, 16, 1);
                        if (!share) return;
                        double percent = row.Share(income);
                        string text = "占总收入 " + (percent < .05 ? "<0.1%" : $"{percent:0.#}%");
                        float label = FaceWidth(text, 14 / 16f);
                        float track = s.X - label - 10 * Unit;
                        p.Y += (head + 5) * Unit;
                        if (track >= 76 * Unit) Gauge(p, new(track, 18 * Unit), TaskMeter, (float)percent);
                        LineText(p, new(s.X, 18 * Unit), text, finish.Sub, 14, 1, false);
                    });
                    if (OpenRow(row.Id))
                        foreach (var (title, value) in row.Details) c.Info(title, value, before: 5);
                }, gutter: 20, max: 2);
            });
            FormSection(f =>
            {
                var page = stats.ReadPage(moneyTab, moneyPage);
                moneyPage = page.Index;
                LedgerControls(f, page);
                Changes(f, page, moneyTab, lifetime);
            });
        }
    }
}
