// SPDX-License-Identifier: AGPL-3.0-or-later
using Dalamud.Bindings.ImGui;
using System;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private sealed record Opponent(string Description, (string Name, int Count)[] Cards, bool Complete);
    private sealed record Duel(Pick Deck, int Mode, Pick Goal, Count Rounds, Flag Wins, Flag Missing, Opponent? Rival,
        Balance Limit, Flag Register, Flag Sell, Key SellNow, Flag Search, Flag AutoOpen, Flag Notify, Flag Logout,
        Flag Audio, Pick Sound, Action SoundFolder);
    private sealed record CardCache(string Id, string Owner, bool Current, string[] Entries);
    private sealed record Construction(string Npc, string Chance, string Owned, string Possible, string Tested, string Left,
        float Percent, Action Cancel);
    private sealed record CardLibrary(Pick Deck, string[] Cards, string Message, bool Auto, Pick Source, Count Workers,
        Count Timeout, Flag Chat, Flag Skip, Flag Pause, string Threads, Construction? Job, CardCache[] Characters,
        Action Clear, Action Refresh);
    private static readonly NavItem[] CardPages = [NavItem.TripleTriad, NavItem.CardTour, NavItem.OpenTournament, NavItem.BattlehallCup];
    private static readonly string[] PlayNames = ["NPC 对战", "集卡之旅", "公开赛", "幻卡对战室大赛"];
    private static readonly string[] CardGoals = ["指定局数或胜场", "首次获得卡牌", "集齐该对手的卡牌", "手动停止"];
    private static readonly string[] DeckSources = ["使用现有卡组", "优先用缓存", "构建优化卡组"];
    private sealed partial class StarryView
    {
        private static readonly string[] CardBacks = ["flags", "cup", "compass", "card", "clock"];
        private Pick PlayStyle(NavItem item) => new(PlayNames[Array.IndexOf(CardPages, item)], PlayNames, i => nav.Requested = CardPages[i]);

        private void DuelOptions(Form f, Duel d)
        {
            MgpLimit(f, d.Limit);
            f.Columns(5, 215, (i, c) =>
            {
                switch (i)
                {
                    case 0: c.Check("Register", "登记赢得的卡牌", d.Register, height: 41); break;
                    case 1: c.Check("SpareCards", "整理卡包并出售多余卡牌", d.Sell, height: 41); break;
                    case 2: c.Check("SearchCards", "在图鉴旁显示卡牌检索", d.Search, height: 41); break;
                    case 3: c.Check("OpenPlay", "挑战 NPC 时自动开窗", d.AutoOpen, height: 41); break;
                    case 4: c.Check("NotifyCards", "结束时提示", d.Notify, height: 41); break;
                }
            }, max: 2);
            if (d.Sell.On) f.Button(d.SellNow);
            f.Check("SignOut", "完成后登出角色", d.Logout);
            if (d.Logout.On) f.Text("单独进行对战或集卡之旅并完成目标后，将登出当前角色。", 14, finish.Sun);
            f.Check("PlayCardSound", "结束后播放提示音", d.Audio);
            if (d.Audio.On)
            {
                f.Select("DuelSound", "提示音", d.Sound);
                f.Button(new("DuelFolder", "打开提示音文件夹", d.SoundFolder));
                f.Text("提示音与街机和赛鸟培养共用。", 14);
            }
        }

        public void DuelPage(Session run, Duel d) => PlaySheet(run, "单人对战与停止条件", "幻卡模式", f =>
        {
            var style = PlayStyle(run.Item);
            if (run.Arrival.On) f.Select("PlayStyle", "玩法", style);
            else
            {
                f.Columns(2, 210, (i, c) =>
                {
                    if (i == 0) c.Select("PlayStyle", "玩法", style, true);
                    else c.Select("Deck", "卡组", d.Deck, true);
                });
                f.Select("CardGoal", "停止条件", d.Goal);
                if (d.Mode == 0)
                    f.Columns(2, 210, (i, c) =>
                    {
                        if (i == 0) c.Number("CardGames", d.Wins.On ? "目标胜场" : "游玩局数", d.Rounds, true);
                        else c.Check("WinsOnly", "只计算胜场", d.Wins, height: 41);
                    }, end: true);
                else if (d.Mode == 2)
                {
                    f.Check("Missing", "只统计未拥有的卡牌", d.Missing);
                    if (d.Rival is { } rival)
                    {
                        f.Text(rival.Description);
                        foreach (var entry in rival.Cards)
                            f.Info(entry.Name, $"{entry.Count} / 1", entry.Count > 0 ? finish.Aqua : finish.Sub, 5);
                        if (rival.Complete)
                            f.Text("已经集齐这位对手的卡牌。可取消“只统计未拥有的卡牌”，或更换对手。", 15, finish.Sun);
                    }
                }
                f.Foldout("CardExtras", "掉卡与对战设置", d.Limit.Enabled.On ? $"{d.Limit.Amount.Value:N0} 金碟币" : "",
                    extra => DuelOptions(extra, d));
            }
            f.Row(32, (p, s) =>
            {
                var size = new Vector2(Math.Min(122 * Unit, s.X), s.Y);
                LinkButton(Go("OpenDeck", "卡组与缓存", NavItem.Deck), p + new Vector2((s.X - size.X) * .5f, 0), size);
            }, 34);
        });

        public void CardEvent(Session run, Count? limit, Flag? npcs, Key? claim)
        {
            string subtitle = run.Item switch
            {
                NavItem.CardTour => "寻找缺卡的对手",
                NavItem.OpenTournament => "公开赛报名与比赛",
                _ => "报名与等待时的安排"
            };
            PlaySheet(run, subtitle, "幻卡模式", f =>
            {
                var style = PlayStyle(run.Item);
                if (limit is { } count)
                {
                    f.Columns(2, 210, (i, c) =>
                    {
                        if (i == 0) c.Select("PlayStyle", "玩法", style, true);
                        else c.Number("TourLimit", "每名对手的局数上限", count, true);
                    }, end: true);
                    f.Text("按缺少的卡片寻找对手。连续未获得新卡的局数达到上限就换人。", Compact ? 13 : 16);
                }
                else
                {
                    f.Select("PlayStyle", "玩法", style);
                    if (npcs is { } play)
                    {
                        f.Check("PlayNpcs", "等待大会时与 NPC 对战", play);
                        f.Row(24, (p, s) =>
                        {
                            var w = claim == null ? 0 : Math.Min(s.X * .5f, 118 * Unit);
                            LineText(p, new(s.X - w, s.Y), "报名后进入对战室。", finish.Sub, 16, shadow: false);
                            if (claim is { } button) LinkButton(button, p + new Vector2(s.X - w, 0), new(w, s.Y));
                        });
                    }
                    else f.Text("开放报名后参加公开赛，循环参赛直到手动停止。", Compact ? 13 : 16);
                }
            });
        }

        private void Hand(Form f, string[] cards)
        {
            float gap = f.W < 415 ? 4 : 15;
            float width = Math.Min(100, (f.W - 4 * gap) / 5);
            f.Row(width * 1.4f, (p, s) =>
            {
                float u = Unit, w = width * u;
                p.X += (s.X - (w * 5 + gap * 4 * u)) / 2;
                for (int i = 0; i < CardBacks.Length; ++i)
                {
                    var box = new Vector2(w, s.Y);
                    var ink = i % 2 == 0 ? finish.Sun : finish.Aqua;
                    var rim = i % 2 == 0 ? finish.Rim : finish.Thin;
                    Solid(p, box, finish.Low);
                    Border(p, box, u, rim);
                    Border(p + new Vector2(2 * u), box - new Vector2(4 * u), u, rim);
                    float sz = Math.Min(36 * u, w * .58f);
                    Art(CardBacks[i], p + (box - new Vector2(sz)) * .5f, new(sz));
                    bool known = i < cards.Length && !string.IsNullOrEmpty(cards[i]);
                    if (width >= 57)
                    {
                        LineText(p, new(w, s.Y * .3f), "◆", ink, 15, .5f);
                        LineText(p + new Vector2(2 * u, s.Y * .70f), new(w - 4 * u, s.Y * .3f), known ? cards[i] : "◆", ink, known ? 14 : 15, .5f);
                    }
                    if (known && ImGui.IsMouseHoveringRect(p, p + box)) ImGui.SetTooltip(cards[i]);
                    p.X += w + gap * u;
                }
            });
        }

        public void DeckPage(CardLibrary library)
        {
            Sheet(NavItem.Deck, "选牌与优化", f =>
            {
                f.Heading("卡组管理", Go("ToDuel", "返回对战", NavItem.TripleTriad));
                f.Select("Deck", "对战卡组", library.Deck);
                Hand(f, library.Cards);
                f.Text(library.Message, 16);
                if (library.Auto) f.Foldout("Optimize", "自动选牌设置", "", o =>
                {
                    o.Select("Source", "优化方式", library.Source);
                    o.Columns(2, 200, (i, c) =>
                    {
                        if (i == 0) c.NumericField("Workers", "线程数（0 为全部）", library.Workers, true);
                        else c.NumericField("Timeout", "超时（分钟）", library.Timeout, true);
                    });
                    o.Check("DeckChat", "在聊天栏显示选牌与优化消息", library.Chat);
                    o.Check("SkipRivals", "跳过已击败或已集齐的对手", library.Skip);
                    o.Check("PauseQuests", "自动执行任务时暂停优化", library.Pause);
                    o.Text(library.Threads, 14);
                });
                if (library.Job is { } job)
                {
                    f.Info("正在优化", job.Npc);
                    if (job.Chance.Length > 0) f.Info("起手胜率", job.Chance);
                    f.Row(19, (p, s) => Gauge(p, s, TaskMeter, job.Percent));
                    f.Text($"已拥有 {job.Owned} 张　已测试 {job.Tested} / {job.Possible}　进度 {job.Percent:0}%　剩余 {job.Left}");
                    f.Button(new("CancelBuild", "停止优化", job.Cancel, Stop: true));
                }
            });

            FormSection(f =>
            {
                bool canClear = Array.Exists(library.Characters, c => c.Current && c.Entries.Length > 0);
                f.Heading("卡组缓存", new("RefreshCache", "刷新", library.Refresh));
                if (library.Characters.Length == 0) f.Text("还没有记录。用自动选牌构建卡组后会添加记录。", 16);
                foreach (var character in library.Characters)
                {
                    f.Foldout("Cache" + character.Id, character.Owner + (character.Current ? " · 当前角色" : ""),
                        $"{character.Entries.Length} 个卡组", body =>
                        {
                            if (character.Entries.Length == 0) body.Text("当前角色还没有缓存。");
                            foreach (var row in character.Entries) body.Text(row, 15, before: 4);
                        });
                }
                if (canClear) f.Button(new("ClearCache", "清空当前角色缓存", () => Present("ClearDeck")));
            });
            bool ctrl = ImGui.GetIO().KeyCtrl;
            Dialog("ClearDeck", "清空卡组缓存", f =>
            {
                f.Text("清空后无法撤销，已保存的游戏卡组不受影响。", 16);
                f.Text("按住 Ctrl 并点击确认，只清除当前角色的优化缓存。", 15, finish.Sun);
            }, 490, new("ConfirmClear", "确认清空", ctrl ? () => { library.Clear(); Dismiss(); }
            : null, Stop: true),
                new("KeepCache", "取消", Dismiss));
        }
    }
}
