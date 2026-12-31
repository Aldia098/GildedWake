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
            ("PunishXIV", "PunishLib", "界面与通用组件"),
            ("Kagekazu", "Genesis", "主题与控件"),
            ("NightmareXIV", "ECommons", "插件公共库"),
            ("OhKannaDuh", "Ocelot", "Genesis 中部分控件的原型"),
            ("naudio", "NAudio", "提示音播放"),
            ("PunishXIV", "WrathCombo", "Genesis 中的缓动效果"),
            ("TakWolf", "fusion-pixel-font", "像素字体"),
            ("PunishXIV", "MappingTheRealm", "内置寻路与跨区路线"),
            ("awgil", "ffxiv_navmesh", "寻路组件的早期基础"),
            ("oleg-st", "ZstdSharp", "地图缓存压缩"),
            ("awgil", "ffxiv_bossmod", "快刀斩魔 · 危险范围参考"),
            ("PunishXIV", "AutoRetainer", "雇员探险 · 传唤铃交互参考"),
            ("PunishXIV", "Questionable", "幻卡与配种 · 任务路线"),
            ("PunishXIV", "YesAlready", "确认框冲突处理")
        ];

        private bool _moreCredits;

        public void About(Action<string> visit)
        {
            float e = Em;
            var origin = Cursor;
            float w = Width;
            bool slim = w < 25 * e;
            float icon = slim ? 3.1f * e : 3.65f * e;
            float x = icon + e * .75f;
            float room = w - x;
            Art("seal", origin, new(icon));
            Label(origin + new Vector2(x, .14f * e), "金碟夜航", Gold, 1.35f);
            if (!slim)
                Label(origin + new Vector2(x + 6.3f * e, .42f * e), $"GildedWake  ·  {BuildLabel}", Mint, 1.06f);
            Label(origin + new Vector2(x, 2.04f * e),
                Ellipsis(slim ? "GildedWake  ·  Aldia098" : "FF14 金碟游乐场助手  ·  Aldia098 维护", room), Muted);
            Advance(origin, icon + .48f * e);

            void Title(string title)
            {
                var start = Cursor;
                Label(start, title, Gold);
                for (float left = Measure(title) + .75f * e; left < w - 6; left += 11)
                    Fill(start + new Vector2(left, e * .56f), new(6, 2), Line);
                Advance(start, e * 1.52f);
            }

            void Feature(string art, string label, string copy)
            {
                var at = Cursor;
                Art(art, at, new(e * 1.55f));
                Label(at + new Vector2(2.1f * e, e * .22f), label, Ink);
                if (slim) Advance(at, 1.45f * e);
                else ImGui.SetCursorScreenPos(at + new Vector2(7.7f, .22f) * e);
                ImGui.TextWrapped(copy);
                ImGui.Dummy(new(1, e * .22f));
            }

            Title("玩法一览");
            Feature("clock", "机遇巡回", "按时参加五种机遇，空档玩小游戏。");
            Feature("bird", "赛鸟培养", "挑选配对、喂养训练，参赛升到 50 级。");
            Feature("card", "幻卡与街机", "收集缺卡、参加锦标赛，挑战六种机台。");
            Feature("lotto", "更多玩法", "魔光键影、多玛方城战、仙人彩与统计。");
            ImGui.Spacing();
            Title("致谢");
            int cols = w >= 38 * e ? 2 : 1;
            void Projects(int offset, int count)
            {
                float gap = .62f * e, cw = (w - (cols - 1) * gap) / cols, h = e * 3.74f;
                var grid = Cursor;
                for (int i = 0; i < count; ++i)
                {
                    var (owner, repo, detail) = WakeCredits[offset + i];
                    var at = grid + new Vector2(i % cols * (cw + gap), i / cols * (h + gap));
                    var url = $"https://github.com/{owner}/{repo}";
                    if (Hit("Credit" + repo, at, new(cw, h), out bool over)) visit(url);
                    Fill(at, new(cw, h), over ? Ocean : Night);
                    Box(at, new(cw, h), over ? Mint : Line);
                    string name = $"{owner} / {repo}";
                    Label(at + new Vector2(.65f, .56f) * e, Ellipsis(name, cw - 1.3f * e), Mint);
                    Label(at + new Vector2(.65f, 2.07f) * e, Ellipsis(detail, cw - 1.3f * e), Muted);
                    if (over) ImGui.SetTooltip($"{name}\n{detail}\n{url}");
                }
                Advance(grid, (count + cols - 1) / cols * (h + gap));
            }
            Projects(0, 2);
            var more = Cursor;
            if (ActionButton("MoreCredits", more, new(Math.Min(w, e * 11.3f), 1.94f * e),
                    _moreCredits ? "收起其他项目" : "其他项目与组件")) _moreCredits = !_moreCredits;
            Advance(more, e * 2.46f);
            if (_moreCredits) Projects(2, WakeCredits.Length - 2);
            Title("免费提供");
            ImGui.TextWrapped("这是非官方项目，使用本项目无需购买激活码。请留意冒名收费。");
            ImGui.TextWrapped("输入 /gwake 打开导览图，输入 /gwake stop 停止任务。代码与素材的来源及许可见仓库说明。");
        }
    }
}
