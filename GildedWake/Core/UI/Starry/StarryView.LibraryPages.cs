using Dalamud.Bindings.ImGui;
using System;
using System.Linq;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private sealed record MapSettings(Flag Wide, Flag Calm, int Palette, Action<int> Repaint,
        Pick Scale, Pick Language, string Connection, Action Reset);
    private readonly record struct ShowTime(NavItem Item, string Clock, bool Joined, string Hint, bool Now = false);
    private sealed record Agenda(ShowTime[] Rows, Func<NavItem, bool> Shown, Action<NavItem, bool> Set,
        Action ShowAll, Flag Notify, Flag Quiet, Flag Chime, Pick Sound, Action Files, string Open, string Cup);

    private sealed partial class StarryView
    {
        private static readonly string[] SchemeLabels = ["夜幕金", "孔雀绿", "暮星紫"];

        public void SettingsPage(MapSettings model)
        {
            Sheet(NavItem.Settings, "导览布局", f =>
            {
                f.Heading("地图配色", new("SettingsMap", "返回地图", () => nav.Requested = NavItem.Home));
                float gap = f.W < 460 ? 6 : 12;
                f.Columns(3, 1, (i, tile) =>
                {
                    float art = (tile.W - 8) * .7f;
                    tile.Row(art + 46, (p, s) =>
                    {
                        bool selected = model.Palette == i;
                        if (ButtonHit("Palette" + i, ref p, s, out bool over)) model.Repaint(i);
                        Tile(p, s, over, selected);
                        Art("floor" + i, p + new Vector2(4 * Unit), new(s.X - 8 * Unit, art * Unit));
                        LineText(p + new Vector2(0, (art + 5) * Unit), new(s.X, 36 * Unit), SchemeLabels[i],
                            selected || over ? finish.Aqua : Ink, Stacked || tile.W < 104 ? 14 : 16, .5f);
                    });
                }, gap);
                f.Check("Calm", "减少动态效果", model.Calm);
                f.Actions(new("ResetGuide", "恢复导览初始状态", () => Present("GuideDefaults")),
                    new("OpenAbout", "关于与使用说明", () => nav.Requested = NavItem.About));
            }, slot =>
            {
                slot.Columns(2, 118, (i, tile) => tile.Row(42, (p, s) =>
                {
                    float u = Unit;
                    bool wide = i != 0;
                    bool chosen = model.Wide.On == wide;
                    if (ButtonHit("Layout" + i, ref p, s, out bool over, model.Wide.Set != null)) model.Wide.Set?.Invoke(wide);
                    Tile(p, s, over, chosen);
                    uint ink = chosen || over ? finish.Aqua : Ink;
                    var icon = p + new Vector2((s.X - 96 * u) / 2, 11 * u);
                    Border(icon, new Vector2(30, 20) * u, 2 * u, ink);
                    if (wide) Solid(icon + new Vector2(0, 11) * u, new Vector2(30, 2) * u, ink);
                    else Solid(icon + new Vector2(19, 0) * u, new Vector2(2, 20) * u, ink);
                    Print(icon + new Vector2(36, 2) * u, wide ? "全景横幅" : "左右分栏", ink, LinkFont / 16f);
                }), 7);
                slot.Text(Narrow ? "窄窗口会把菜单自动移到地图下方。" : "点左上角返回导览图。", 14);
            });
            FormSection(f =>
            {
                f.Heading("运行方式");
                f.Info("游戏内导览", model.Connection);
                f.Columns(2, 305, (i, field) =>
                {
                    if (i == 0) field.Select("GuideScale", "界面缩放", model.Scale);
                    else field.Select("GameLanguage", "消息语言", model.Language);
                });
                f.Text("缩放只影响金碟夜航。窗口较窄时会自动切换为全景横幅。", 14);
            });
            Dialog("GuideDefaults", "恢复导览初始状态", f =>
                f.Text("将恢复地图配色、布局、大小和动效。收藏、游玩设置和记录会保留。", 16),
                accept: new("ResetOK", "恢复初始状态", () => { Dismiss(); model.Reset(); }, true),
                back: new("ResetCancel", "取消", Dismiss));
        }

        private void FilterKey(StarEntry item, Flag choice, Vector2 p, Vector2 s)
        {
            float u = Unit;
            bool small = Narrow || s.X < 182 * u;
            if (Hit("Filter" + item.Key, p, s, out _, choice.Set != null)) choice.Set?.Invoke(!choice.On);
            Solid(p, s, finish.Low);
            Border(p, s, u, finish.Thin);
            CheckMark(p + new Vector2(small ? 5 : 10, 8) * u, choice.On);
            float off = (small ? 30 : 38) * u;
            LineText(p + new Vector2(off, 0), new(s.X - off - 2 * u, s.Y), item.Label,
                choice.On ? finish.Aqua : finish.Sub, small ? 14 : 15);
        }

        private bool showLater;
        private void ScheduleRow(int index, ShowTime item, Vector2 p, Vector2 size)
        {
            float u = Unit, w = size.X;
            var entry = StarNavigation.Find(item.Item);
            bool wrap = size.Y > 49 * u;
            bool over = ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(p, p + size);
            Solid(p, size, over ? finish.Inner : finish.Low);
            Border(p, size, u, item.Now ? finish.Aqua : finish.Thin);
            if (over) ImGui.SetTooltip(item.Hint);
            bool dense = w <= 520 * u;
            float edge = (wrap ? 8 : dense ? 9 : 13) * u;
            float icon = (wrap ? 30 : 36) * u;
            float gap = (dense ? 7 : 9) * u;
            if (!dense) LineText(p + new Vector2(edge, 0), new(22 * u, size.Y), $"{index + 1:00}", Ink, 14);
            float artX = edge + (dense ? 0 : 23 * u);
            Art(entry.Art, p + new Vector2(artX, (size.Y - icon) / 2), new(icon));
            // The compact timetable keeps the time below the title and the
            // link below the tour status, with a single icon spanning both rows.
            float left = artX + icon + gap;
            float link = (wrap ? 42 : dense ? 45 : 59) * u;
            float clock = (dense ? 71 : 90) * u;
            float tag = (wrap ? 65 : dense ? 70 : 75) * u;
            float timeX = wrap ? left : w - edge - link - gap - clock;
            float tagX = wrap ? w - edge - tag : timeX - gap - tag;
            float top = (wrap ? 33 : 48) * u;
            LineText(p + new Vector2(left, 0), new(tagX - gap - left, top), entry.Label, Ink, dense ? 14 : 15);
            LineText(p + new Vector2(tagX, 0), new(tag + u, top), item.Joined ? "已加入巡回" : "未加入巡回",
                item.Joined ? finish.Aqua : finish.Sub, wrap ? 13 : dense ? 14 : 15, 0, false);
            var row = p + new Vector2(0, wrap ? 29 * u : 0);
            float bottom = (wrap ? 30 : 32) * u;
            if (!wrap) row.Y += (size.Y - bottom) / 2;
            LineText(row + new Vector2(timeX, 0), new(wrap ? tagX - left : clock, bottom), item.Clock,
                finish.Sun, dense ? 16 : 17, wrap ? 0 : 1);
            LinkButton(new("ShowEvent" + index, "查看", () => nav.Requested = item.Item),
                row + new Vector2(w - edge - link, 0), new(link, bottom), font: dense ? 14 : 15);
        }

        public void TimelinePage(Agenda agenda)
        {
            int count = Math.Min(showLater ? 18 : 6, agenda.Rows.Length);
            var rows = agenda.Rows.Take(count).Select((show, i) => (show, i))
                .Where(pair => agenda.Shown(pair.show.Item)).ToArray();
            Sheet(NavItem.Timeline, "显示与提醒", f =>
            {
                f.Heading("近期场次", new("PlanLink", "巡回安排", () => nav.Requested = NavItem.GateRunner));
                f.Text("按本地时间显示。筛选只影响显示和提醒，参加项目请到「巡回安排」设置。", note: true);
                f.Space();
                if (rows.Length == 0)
                    f.Text("选择想看的活动，场次就会显示在这里。", 16, before: 20);
                else
                {
                    foreach (var (item, i) in rows)
                        f.Row(f.W <= 420 ? 65 : 48, (p, s) => ScheduleRow(i, item, p, s), i == rows[0].i ? f.Gap : 6);
                }
                var left = rows.Length == 0 ? new Key("ShowAll", "显示全部活动", agenda.ShowAll)
                    : new Key("Later", showLater ? "收起后续场次" : "显示更多场次", () => showLater = !showLater);
                f.Space();
                f.Actions(left, new("ViewPlan", "查看巡回安排", () => nav.Requested = NavItem.GateRunner, true), f.Gap + 20);
            }, slot =>
            {
                slot.Columns(StarNavigation.Events.Length, 155, (i, tile) =>
                {
                    var entry = StarNavigation.Events[i];
                    var choice = new Flag(agenda.Shown(entry.Key), on => agenda.Set(entry.Key, on));
                    tile.Row(36, (p, s) => FilterKey(entry, choice, p, s));
                }, 7, max: Stacked ? 3 : 1);
            }, top: true);
            FormSection(f =>
            {
                f.Heading("报名提醒");
                f.Check("Notify", "开放报名时提醒", agenda.Notify);
                if (agenda.Notify.On)
                {
                    f.Check("Quiet", "比赛或对局中保持安静", agenda.Quiet);
                    f.Check("Chime", "同时播放提示音", agenda.Chime);
                    if (agenda.Chime.On)
                    {
                        f.Select("ChimeName", "提示音", agenda.Sound);
                        f.Button(new("Sounds", "打开提示音文件夹", agenda.Files));
                    }
                }
                f.Foldout("TournamentTimes", "幻卡赛事", "报名与时间", body =>
                {
                    body.Info("公开赛", agenda.Open);
                    body.Info("幻卡对战室大赛", agenda.Cup);
                    body.Actions(new("NextOpen", "进入公开赛", () => nav.Requested = NavItem.OpenTournament),
                        new("NextCup", "进入对战室大赛", () => nav.Requested = NavItem.BattlehallCup), before: 20);
                });
            });
        }
    }
}
