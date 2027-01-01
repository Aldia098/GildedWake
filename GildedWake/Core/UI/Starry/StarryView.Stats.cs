using Dalamud.Bindings.ImGui;
using System;
using System.Linq;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private sealed record Report(NavItem Page, int Games, long Earnings, (string Title, string Value)[] Details);
    private sealed record Ledger(int Balance, Stats Session, Stats Total, Func<Stats, Report[]> Reports, Action<bool> Reset);
    private sealed partial class StarryView
    {
        private bool lifetime;
        private int moneyTab;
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
                    else c.Info("记录", $"{stats.Ledger.Count} 条");
                });
                Changes(f, stats, 0, false, 5);
            }, accept: new("FullStats", "完整统计与明细", () =>
            {
                Dismiss();
                lifetime = false;
                moneyTab = 0;
                nav.Requested = NavItem.Stats;
            }, true));
        }

        private void Changes(Form f, Stats stats, int filter, bool total, int limit = 100)
        {
            int shown = 0;
            foreach (var change in stats.Ledger)
            {
                if (filter == 1 && change.Mgp <= 0 || filter == 2 && change.Mgp >= 0 && change.Gil >= 0) continue;
                var detail = change.Gil != 0 ? $"{change.Gil:N0} 金币" : $"{(change.Mgp > 0 ? "+" : "")}{change.Mgp:N0} 金碟币";
                string time = change.Time.ToLocalTime().ToString(total ? "MM-dd HH:mm" : "HH:mm:ss");
                f.Info(time + "  " + change.Activity, detail, change.Mgp > 0 ? finish.Aqua : finish.Sun, shown == 0 ? null : 5);
                if (++shown == limit) break;
            }
            if (shown == 0) f.Text(filter == 0 ? "这里还没有记录。结算后可查看最近 100 条收支。" : "当前筛选下没有记录。", note: true);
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
                f.Select("Scope", "统计范围", new(Scopes[scope], Scopes, i => lifetime = i == 1));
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
                const string help = "包含已记录的奖励和培养开销。按住 Ctrl 重置所选统计。";
                bool slim = f.W < 460;
                if (slim) f.Text(help, 14);
                f.Row(32, (p, s) =>
                {
                    float w = (Compact ? 68 : 72) * Unit;
                    if (!slim) LineText(p, new(s.X - w, s.Y), help, finish.Sub, 14, 0, false);
                    if (!slim) p.X += s.X - w;
                    bool allow = ImGui.GetIO().KeyCtrl && (rows.Length > 0 || stats.Ledger.Count > 0);
                    if (ButtonHit("ResetStats", ref p, new(w, s.Y), out bool over, allow)) book.Reset(lifetime);
                    LineText(p, new(w, s.Y), "重置" + Scopes[scope], allow ? over ? finish.Aqua : Ink : finish.Rim, Compact ? 14 : 15, .5f);
                    if (ImGui.IsItemHovered()) ImGui.SetTooltip("按住 Ctrl 点击，只重置" + Scopes[scope] + "统计。");
                }, slim ? 9 : null);
            });

            if (rows.Length > 0) FormSection(f =>
            {
                f.Heading("按项目查看");
                long max = Math.Max(1, rows.Max(r => Math.Abs(r.Earnings)));
                f.Columns(rows.Length, 360, (i, c) =>
                {
                    var row = rows[i];
                    string name = StarNavigation.Find(row.Page).Label;
                    string id = "Report" + row.Page;
                    c.Row(54, (p, s) =>
                    {
                        bool expanded = OpenRow(id);
                        if (ButtonHit(id, ref p, s, out bool over))
                        {
                            if (expanded) openRows.Remove(id);
                            else openRows.Add(id);
                        }
                        var amount = $"{(row.Earnings >= 0 ? "+" : "")}{row.Earnings:N0}";
                        float w = FaceWidth(amount, 1) + 10 * Unit;
                        LineText(p, new(s.X - w, 27 * Unit), (expanded ? "▾ " : "› ") + name + (row.Games > 0 ? $" · {row.Games:N0} 局" : ""), over ? finish.Aqua : Ink);
                        LineText(p + new Vector2(s.X - w, 0), new(w, 27 * Unit), amount, row.Earnings >= 0 ? finish.Aqua : finish.Sun, 16, 1);
                        Gauge(p + new Vector2(0, 32 * Unit), new(s.X, 18 * Unit), row.Earnings < 0 ? ExperienceMeter : TaskMeter,
                            Math.Abs(row.Earnings) * 100f / max);
                    });
                    if (OpenRow(id))
                        foreach (var (title, value) in row.Details) c.Info(title, value, before: 5);
                }, max: 2);
            });
            FormSection(f =>
            {
                f.Row(42, (p, s) =>
                {
                    float width = (Compact ? 105 : 109) * Unit;
                    Caption(p + new Vector2(0, 11 * Unit), "收支明细", s.X - width - 8 * Unit);
                    SelectBox("MoneyTab", "", new(Filters[moneyTab], Filters, i => moneyTab = i),
                        p + new Vector2(s.X - width, 0), new(width, s.Y));
                });
                Changes(f, stats, moneyTab, lifetime);
            });
        }
    }
}
