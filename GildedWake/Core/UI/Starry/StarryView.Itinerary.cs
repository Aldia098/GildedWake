using Dalamud.Bindings.ImGui;
using System;
using System.Linq;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private sealed record FillerRow(object Identity, NavItem? Page, string Label, string Note, bool Configurable);
    private sealed record FillerEdit(Count Amount, Count? Rank, Pick? Opponent, Flag? All, string? Hint);
    private enum FillerAction { Up, Down, Remove }
    private sealed record Itinerary(bool Active, Flag Waiting, Func<NavItem, bool> Selected,
        Action<NavItem, bool> Toggle, Flag Bell, Flag Tournament, Flag Spare, Flag Vip, Flag? StopAfter,
        string? Status, Func<ShowTime[]> Schedule, FillerRow[] Rows, Func<int, FillerEdit> Edit,
        Action<int, FillerAction> Change, Action<NavItem> Add);

    private sealed partial class StarryView
    {
        private object? openFiller;
        private static readonly NavItem[] Activities =
        [
            NavItem.OutOnALimb, NavItem.FinerMiner, NavItem.CuffACur, NavItem.CrystalTowerStriker, NavItem.MonsterToss, NavItem.MooglesPaw,
            NavItem.TripleTriad, NavItem.Mahjong, NavItem.MiniCactpot, NavItem.JumboCactpot, NavItem.ChocoboRacing, NavItem.ChocoboBreeding
        ];

        private void CheckMark(Vector2 at, bool on)
        {
            float u = Unit;
            var box = new Vector2(20 * u);
            Solid(at, box, on ? finish.Aqua : finish.Low);
            Border(at, box, 2 * u, on ? finish.Aqua : finish.Rim);
            if (!on) return;
            for (int i = 0; i < 3; ++i)
                Solid(at + new Vector2(3 + i * 2, 9 + i * 2) * u, new(3 * u), finish.Low);
            for (int i = 0; i < 5; ++i)
                Solid(at + new Vector2(7 + i * 2, 13 - i * 2) * u, new(3 * u), finish.Low);
        }

        private bool Fold(string id, string title, bool open, Vector2 at, float w)
        {
            float u = Unit;
            var size = new Vector2(w, 42 * u);
            bool click = Hit(id, at, size, out bool over);
            Tile(at, size, over);
            if (open) Border(at, size, 2 * u, over ? finish.Sun : finish.Aqua);
            for (int i = 0; i < 4; ++i)
            {
                var step = open ? new Vector2(10 + i * 2, 17 + i * 2) : new Vector2(13 + i * 2, 13 + i * 2);
                var dim = open ? new Vector2(15 - i * 4, 2) : new Vector2(2, 15 - i * 4);
                Solid(at + step * u, dim * u, finish.Aqua);
            }
            Print(at + new Vector2(34, 13) * u, title, over ? finish.Sun : Ink, Stacked ? 14f / 16 : 1);
            return click;
        }

        private void TourSpot(StarEntry item, Vector2 at, Vector2 size, bool active, Action<NavItem, bool> toggle)
        {
            float u = Unit;
            if (Hit("Choose" + item.Key, at, size, out bool over)) toggle(item.Key, !active);
            Solid(at, size, over ? finish.Trim : active ? finish.Low : finish.High);
            if (active) Fill(at, size, finish.Aqua, 32);
            if (over || active) Border(at, size, 2 * u, over ? finish.Sun : finish.Aqua);
            float mid = size.Y * .5f;
            CheckMark(at + new Vector2(13 * u, mid - 10 * u), active);
            HoverArt(item.Art, at + new Vector2(43 * u, mid - 15 * u), new(30 * u), over);
            float scale = Stacked ? 14f / 16 : 1;
            string shown = Ellipsis(item.Label, (size.X - 90 * u) / scale);
            Print(at + new Vector2(82 * u, mid - 8 * scale * u), shown, active ? finish.Aqua : Ink, scale, false);
            if (over && shown != item.Label) ImGui.SetTooltip(item.Label);
        }

        public void TourPage(Itinerary plan)
        {
            bool any = StarNavigation.Events.Any(e => plan.Selected(e.Key));
            Sheet(NavItem.GateRunner, "巡回与空档", f =>
            {
                f.Heading("循环参加", new("TourSchedule", "活动时间表", () => Present("Program")));
                f.Space();
                int columns = f.W + 2 * SheetPad >= 708 ? 3 : f.W >= 442 ? 2 : 1;
                int h = columns == 3 ? 68 : columns == 2 ? 54 : 48;
                for (int row = 0; row < StarNavigation.Events.Length; row += columns)
                {
                    int offset = row;
                    int count = Math.Min(columns, StarNavigation.Events.Length - offset);
                    f.Row(h, (p, s) =>
                    {
                        float dx = (s.X + 12 * Unit) / count;
                        for (int i = 0; i < count; ++i)
                        {
                            var entry = StarNavigation.Events[offset + i];
                            TourSpot(entry, p + new Vector2(i * dx, 0), new(dx - 12 * Unit, s.Y), plan.Selected(entry.Key), plan.Toggle);
                        }
                    }, row == 0 ? null : 12);
                }
                f.Space();
                f.Foldout("ExtraTour", "其他安排", "", more =>
                {
                    more.Check("TourBell", "空档收取并续派原探险（消耗探险币）", plan.Bell);
                    more.Check("JoinOpen", "报名开放时参加幻卡公开赛", plan.Tournament);
                    more.Check("SellSpare", "打开卡包并卖出重复幻卡", plan.Spare);
                    more.Check("TourVip", "使用金碟贵宾卡", plan.Vip);
                    if (plan.StopAfter is { } stop) more.Check("StopAfter", "完成当前任务后停止", stop);
                });
                if (plan.Status is { Length: > 0 }) f.Text(plan.Status, 15, finish.Aqua);
                bool canToggle = any || plan.Tournament.On || plan.Active || plan.Rows.Length > 0;
                var launch = new Key("LaunchTour", plan.Active ? "停止巡回" : "开始巡回",
                    canToggle ? () => nav.ToggleTour = true : null, !plan.Active, plan.Active,
                    canToggle ? null : "先选择一场活动或添加空档项目");
                const string wait = "等待雏鸟期间也按此安排巡回";
                f.Space();
                if (Stacked || f.W < 440)
                {
                    f.Check("WaitingTour", wait, plan.Waiting);
                    f.Button(launch, 10);
                }
                else f.Row(46, (p, s) =>
                {
                    float w = MathF.Max(150 * Unit, s.X * .36f);
                    float left = s.X - w - 16 * Unit;
                    if (Hit("WaitingTour", p, new(left, s.Y), out bool over)) plan.Waiting.Set?.Invoke(!plan.Waiting.On);
                    CheckMark(p + new Vector2(0, 13 * Unit), plan.Waiting.On);
                    LineText(p + new Vector2(30 * Unit, 0), new(left - 30 * Unit, s.Y), wait, over ? finish.Aqua : Ink);
                    DrawKey(launch, p + new Vector2(s.X - w, 0), new(w, s.Y));
                });
            }, t => t.Row(Stacked && t.W >= 306 ? 35 : 57, (p, s) => DrawTourBill(p, s.X, s.Y)));

            FormSection(f =>
            {
                f.Heading("空档顺序", new("AddFiller", "＋ 添加项目", () => Present("Add")), arrow: false);
                const string hint = "按顺序轮换。机遇任务开始或雏鸟可领取时，打完当前局再出发。";
                if (f.W >= FaceWidth(hint, 14f / 16) / Unit + 245) f.Row(0, (p, s) => LineText(p + new Vector2(120, -32) * Unit,
                    new(s.X - 245 * Unit, 32 * Unit), hint, finish.Sub, 14, 0, false), 0);
                else f.Text(hint, 14);
                if (plan.Rows.Length == 0) f.Text("空档时原地等待。", note: true);
                for (int index = 0; index < plan.Rows.Length; ++index) Filler(f, plan, index);
            });
            Dialog("Add", "添加空档项目", f =>
            {
                f.Text("每点一次就加一项。相同玩法可以分别设置次数和对手。", 14);
                f.Columns(Activities.Length, 176, (i, c) =>
                {
                    var page = Activities[i];
                    var game = StarNavigation.Find(page);
                    int n = plan.Rows.Count(row => row.Page == page);
                    c.Row(55, (p, s) =>
                    {
                        if (Hit("Add" + page, p, s, out bool over)) plan.Add(page);
                        Tile(p, s, over, n > 0);
                        HoverArt(StarNavigation.Symbol(game), p + new Vector2(9, 11) * Unit, new(33 * Unit), over);
                        LineText(p + new Vector2(50 * Unit, 0), s - new Vector2(57 * Unit, 0), game.Label + (n > 0 ? $" ×{n}" : ""),
                            n > 0 ? finish.Aqua : Ink, 14);
                    });
                }, before: 17, max: 3);
            }, 800, titleGap: 1);
            Dialog("Program", "机遇任务时间表", f =>
            {
                f.Text("预计场次以游戏内公告为准。", 14, note: true);
                var schedule = plan.Schedule();
                for (int k = 0; k < Math.Min(6, schedule.Length); ++k)
                {
                    int i = k;
                    var row = schedule[i];
                    var entry = StarNavigation.Find(row.Item);
                    f.Row(48, (p, s) =>
                    {
                        float u = Unit;
                        if (Hit("ProgramEvent" + i, p, s, out bool over))
                        {
                            Dismiss();
                            nav.Requested = row.Item;
                        }
                        Solid(p, s, over ? finish.Inner : finish.Low);
                        Border(p, s, u, over ? finish.Aqua : finish.Thin);
                        HoverArt(entry.Art, p + new Vector2(14, 8) * u, new(32 * u), over);
                        LineText(p + new Vector2(59 * u, 0), s - new Vector2(146 * u, 0), entry.Label, Ink, 15);
                        LineText(p + new Vector2(s.X - 91 * u, 0), new(78 * u, s.Y), row.Clock, finish.Aqua, 15, 1);
                        if (over) ImGui.SetTooltip($"{entry.Label}　{row.Hint}　{(row.Joined ? "已加入巡回" : "未加入巡回")}");
                    }, i == 0 ? 15 : 6);
                }
            }, 660, new("AcceptProgram", "查看巡回安排", Dismiss, true),
                new("FullProgram", "完整时间表", () => { Dismiss(); nav.Requested = NavItem.Timeline; }));
        }

        // The editor follows the actual entry through a reorder, including duplicate games.
        private void Filler(Form f, Itinerary plan, int index)
        {
            var item = plan.Rows[index];
            bool editing = ReferenceEquals(openFiller, item.Identity);
            bool stacked = f.W < 545;
            f.Row(stacked ? 98 : 58, (at, box) =>
            {
                float u = Unit;
                Solid(at, box, finish.Low);
                Border(at, box, u, finish.Thin);
                LineText(at + new Vector2(12, 0) * u, new(26 * u, 58 * u), (index + 1).ToString("00"), Ink, 14);
                if (item.Page is { } key) Art(StarNavigation.Symbol(StarNavigation.Find(key)), at + new Vector2(40, 13) * u, new(30 * u));
                float x = box.X - 7 * u;
                var pos = at + new Vector2(0, (stacked ? 54 : 8) * u);
                bool Control(string verb, string title)
                {
                    float w = (stacked ? MathF.Min(54 * u, (box.X - 14 * u) / 4) : 62 * u);
                    x -= w;
                    return TextLink("Filler" + verb + index, title, pos + new Vector2(x, 0), new(w, 40 * u));
                }
                if (Control("Drop", "移除"))
                {
                    if (editing) openFiller = null;
                    plan.Change(index, FillerAction.Remove);
                }
                if (index < plan.Rows.Length - 1 && Control("Down", "下移")) plan.Change(index, FillerAction.Down);
                if (index > 0 && Control("Up", "上移")) plan.Change(index, FillerAction.Up);
                if (item.Configurable && Control("Edit", editing ? "收起" : "设置"))
                    openFiller = editing ? null : item.Identity;
                float space = (stacked ? box.X : x) - 92 * u;
                LineText(at + new Vector2(81, 0) * u, new(space, (item.Note.Length == 0 ? 58 : 34) * u), item.Label, Ink);
                LineText(at + new Vector2(81, 30) * u, new(space, 22 * u), item.Note, finish.Sub, Stacked ? 12 : 13, 0, false);
            }, index == 0 ? null : 0);
            if (!editing || !item.Configurable) return;
            var edit = plan.Edit(index);
            var body = new Form(this, f.W - 28, 12);
            body.NumericField("FillerCount" + index, "次数上限（0 为不限）", edit.Amount);
            if (edit.Rank is { } rank) body.NumericField("FillerRank" + index, "停在等级（0 为不限）", rank);
            if (edit.Opponent is { } opponent && edit.All is { } all)
                body.Columns(2, 225, (i, c) =>
                {
                    if (i == 0) c.Select("Opponent" + index, "幻卡对手", opponent, true);
                    else c.Check("CollectAll" + index, "集齐该对手的卡就停止", all, height: 41);
                }, end: true);
            if (edit.Hint != null) body.Text(edit.Hint, 14);
            f.Row(body.H + 28, (p, s) =>
            {
                Solid(p, s, finish.Inner);
                Border(p, s, Unit, finish.Rail);
                body.Draw(p + new Vector2(14 * Unit));
            }, 0);
        }
    }
}
