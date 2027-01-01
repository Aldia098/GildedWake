using Dalamud.Bindings.ImGui;
using System;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private sealed partial class StarryView
    {
        private static readonly (string Owner, string Repo, string Detail)[] WakeCredits =
        [
            ("PunishXIV", "Saucy", "金碟玩法基础"),
            ("extrant", "SirenBox", "Siren · 跳跳乐引擎与 27 关路线"),
            ("rooroodev", "ffxivgateschedule", "机遇任务时间推算"),
            ("PunishXIV", "PunishLib", "早期界面组件"),
            ("Kagekazu", "Genesis", "主题与控件"),
            ("NightmareXIV", "ECommons", "插件公共库"),
            ("OhKannaDuh", "Ocelot", "早期 Genesis 控件原型"),
            ("naudio", "NAudio", "提示音播放"),
            ("PunishXIV", "WrathCombo", "早期 Genesis 缓动效果"),
            ("TakWolf", "fusion-pixel-font", "像素字体"),
            ("PunishXIV", "MappingTheRealm", "内置寻路与跨区路线"),
            ("awgil", "ffxiv_navmesh", "寻路组件的早期基础"),
            ("oleg-st", "ZstdSharp", "地图缓存压缩"),
            ("awgil", "ffxiv_bossmod", "快刀斩魔 · 危险范围参考"),
            ("PunishXIV", "AutoRetainer", "雇员探险 · 传唤铃交互参考"),
            ("PunishXIV", "Questionable", "幻卡与配种 · 任务路线"),
            ("PunishXIV", "YesAlready", "确认框冲突处理")
        ];

        private static readonly (string Art, string Title, string Copy)[] Highlights =
        [
            ("clock", "机遇巡回", "按时参加五种机遇，空档玩小游戏。"),
            ("bird", "赛鸟培养", "挑选配对、喂养训练，参赛升到 50 级。"),
            ("card", "幻卡与街机", "收集缺卡、参加锦标赛，挑战六种机台。"),
            ("lotto", "更多玩法", "魔光键影、多玛方城战、仙人彩与统计。")
        ];

        private void CreditTitle(Form f, string title)
        {
            f.Row(27, (p, s) =>
            {
                float u = Unit;
                Solid(p + new Vector2(0, 6 * u), new(6 * u, 16 * u), finish.Rim);
                Solid(p + new Vector2(0, 9 * u), new(6 * u, 10 * u), finish.Sun);
                LineText(p + new Vector2(19 * u, 0), s, title, finish.Sun, 18);
                for (float x = 32 * u + FaceWidth(title, 18 / 16f); x + 6 * u < s.X; x += 11 * u)
                    Solid(p + new Vector2(x, 13 * u), new(6 * u, 2 * u), finish.Rim);
            });
        }

        private void CreditGrid(Form f, int start, int count, Action<string> visit)
        {
            float u = Unit;
            int cols = Math.Clamp((int)((f.W + 12) / 246), 1, count);
            float cw = (f.W + 12) / cols - 12;
            for (int i = start; i < start + count; i += cols)
            {
                int index = i, n = Math.Min(cols, start + count - i);
                var names = new string[n][];
                var details = new string[n][];
                float height = 0;
                for (int j = 0; j < n; j++)
                {
                    var (owner, repo, detail) = WakeCredits[i + j];
                    names[j] = FaceWidth(owner + " / " + repo, 17 / 16f) > (cw - 26) * u ? [owner + " /", repo] : [owner + " / " + repo];
                    details[j] = Wrap(detail, cw - 26, 14);
                    height = Math.Max(height, 24 + 22.4f * names[j].Length + 21 * details[j].Length);
                }
                f.Row(height, (p, s) =>
                {
                    for (int j = 0; j < n; j++)
                    {
                        var (owner, repo, detail) = WakeCredits[index + j];
                        var at = p + new Vector2(j * (cw + 12) * u, 0);
                        var size = new Vector2(cw * u, s.Y);
                        string url = $"https://github.com/{owner}/{repo}";
                        if (Hit("Credit" + repo, at, size, out bool over)) visit(url);
                        Solid(at, size, over ? finish.High : finish.Low);
                        Border(at, size, (over ? 2 : 1) * u, over ? finish.Aqua : finish.Rim);
                        at += new Vector2(13 * u, (s.Y - (22.4f * names[j].Length + 4 + 21 * details[j].Length) * u) / 2);
                        var line = new Vector2((cw - 26) * u, 22.4f * u);
                        LineText(at, line, owner + " /", Ink, 17, shadow: false);
                        var offset = names[j].Length == 1 ? new Vector2(FaceWidth(owner + " / ", 17 / 16f), 0) : new Vector2(0, line.Y);
                        LineText(at + offset, new(line.X - offset.X, line.Y), repo, finish.Aqua, 17, shadow: false);
                        at.Y += line.Y * names[j].Length + 4 * u;
                        WriteLines(at, new(line.X, 21 * details[j].Length * u), details[j], 14, 21, finish.Sub);
                        if (over) ImGui.SetTooltip($"{owner} / {repo}\n{detail}\n{url}");
                    }
                }, i == start ? (start == 0 ? null : 0) : 8);
            }
        }

        public void About(Action<string> visit)
        {
            Sheet(NavItem.About, "像素导览  ·  " + BuildLabel, f =>
            {
                bool slim = f.W <= 530;
                float u = Unit, icon = f.W <= 290 ? 42 : slim ? 56 : 72, left = icon + (slim ? 10 : 16);
                f.Gap = 12;
                var author = Wrap("FF14 金碟游乐场助手　·　Aldia098 维护", f.W - left, slim ? 14 : 15);
                float byline = (slim ? 20 : 24) * author.Length;
                bool wrap = f.W - left < (slim ? 195 : 235);
                float h = (wrap ? 53 : 38) + byline;
                f.Row(Math.Max(h, icon), (p, s) =>
                {
                    Art("insignia", p + new Vector2(0, (s.Y - icon * u) * .5f), new(icon * u));
                    p += new Vector2(left * u, (s.Y - h * u) * .5f);
                    var line = new Vector2(s.X - left * u, (wrap ? 29 : 38) * u);
                    LineText(p, line, "金碟夜航", finish.Sun, slim ? 21 : 25);
                    var indent = wrap ? new Vector2(0, line.Y) : new Vector2((slim ? 94 : 114) * u, 0);
                    LineText(p + indent, new(line.X - indent.X, wrap ? 24 * u : line.Y), "GildedWake", finish.Aqua, slim ? 16 : 18);
                    WriteLines(p + new Vector2(0, (h - byline) * u), new(line.X, byline * u), author, slim ? 14 : 15, slim ? 20 : 24, finish.Sub);
                });
                CreditTitle(f, "玩法一览");
                foreach (var (art, title, copy) in Highlights)
                {
                    int x = slim ? 40 : 143;
                    var lines = Wrap(copy, f.W - x, 15);
                    f.Row(Math.Max(30, lines.Length * 23 + (slim ? 25 : 0)), (p, s) =>
                    {
                        Art(art, p + new Vector2(0, (s.Y - 30 * u) * .5f), new(30 * u));
                        LineText(p + new Vector2((slim ? 40 : 42) * u, 0), new(90 * u, slim ? 25 * u : s.Y), title, Ink, FieldFont);
                        WriteLines(p + new Vector2(x * u, slim ? 25 * u : 0), new(s.X - x * u, slim ? s.Y - 25 * u : s.Y), lines, 15, 23, finish.Sub);
                    }, art == "clock" ? null : 7);
                }
                CreditTitle(f, "致谢");
                CreditGrid(f, 0, 2, visit);
                const string more = "MoreCredits";
                f.Row(30, (p, s) =>
                {
                    var box = new Vector2(Math.Min(145 * u, s.X), s.Y);
                    if (Hit(more, p, box, out bool over))
                    {
                        if (!openRows.Add(more)) openRows.Remove(more);
                    }
                    LineText(p, box, OpenRow(more) ? "▾" : "›", finish.Aqua, 18);
                    LineText(p + new Vector2(19 * u, 0), box, "其他项目与组件", over ? finish.Aqua : finish.Sub, 15);
                });
                if (OpenRow(more)) CreditGrid(f, 2, WakeCredits.Length - 2, visit);
                var note = Wrap("这是非官方项目，使用本项目无需购买激活码。请留意冒名收费。", f.W - 101, 15);
                var source = Wrap("游戏中可用 /gwake stop 停止全部任务。代码与素材的来源及许可见仓库说明。", f.W - 30, 14);
                f.Row(20 + note.Length * 24 + source.Length * 21, (p, s) =>
                {
                    Solid(p, s, finish.Low);
                    Solid(p, new(3 * u, s.Y), finish.Sun);
                    p += new Vector2(16 * u, 10 * u);
                    LineText(p, new(68 * u, 24 * u), "免费提供", finish.Sun, 15);
                    WriteLines(p + new Vector2(72 * u, 0), new(s.X - 101 * u, note.Length * 24 * u), note, 15, 24, Ink);
                    WriteLines(p + new Vector2(0, note.Length * 24 * u), new(s.X - 30 * u, source.Length * 21 * u), source, 14, 21, finish.Sub);
                });
                f.Actions(new("Help", "使用说明", () => Present("GuideHelp")), new("BackToMap", "返回导览图", () => nav.Requested = NavItem.Home, true), before: f.Gap);
            }, title: "金碟夜航");
            Dialog("GuideHelp", "使用说明", f =>
            {
                f.Text("从导览图选择玩法，点星星收藏。执行任务时，点顶部任务名查看进度。", 16, Ink);
                f.Text("自行进场可开启「到场自动执行」。连续游玩可用「巡回安排」。用 /gwake 显示或收起窗口，用 /gwake stop 停止全部任务。", 16, Ink);
            }, accept: new("BackToAbout", "关于金碟夜航", Dismiss, true));
        }
    }
}
