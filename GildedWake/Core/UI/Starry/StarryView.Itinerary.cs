using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Saucy;

public partial class PluginUI
{
    private readonly record struct FillerRow(NavItem? Page, string Label, string Note);
    private enum FillerAction { None, Up, Down, Remove }

    private sealed partial class StarryView
    {
        private bool extraTourOptions;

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

        private bool Tick(string id, string text, bool on, Vector2 at, Vector2 size)
        {
            bool click = Hit(id, at, size, out bool over);
            CheckMark(at + new Vector2(0, size.Y / 2 - 10 * Unit), on);
            var title = Ellipsis(text, size.X - 32 * Unit);
            Print(at + new Vector2(30 * Unit, (size.Y - Em) / 2), title, over ? finish.Aqua : Ink);
            if (over && title != text) ImGui.SetTooltip(text);
            return click;
        }

        private bool Fold(string id, string title, bool open, Vector2 at, float w)
        {
            float u = Unit;
            var size = new Vector2(w, 42 * u);
            bool click = Hit(id, at, size, out bool over);
            Tile(at, size, over);
            for (int i = 0; i < 4; ++i)
            {
                var step = open ? new Vector2(10+i*2,17+i*2) : new Vector2(13+i*2,13+i*2);
                var dim = open ? new Vector2(15-i*4,2) : new Vector2(2,15-i*4);
                Solid(at + step*u, dim*u, finish.Aqua);
            }
            Print(at + new Vector2(34,13)*u, title, over ? finish.Sun : Ink);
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
            Art(item.Art, at + new Vector2(43 * u, mid - 15 * u), new(30 * u));
            string shown = Ellipsis(item.Label, size.X - 90 * u);
            Print(at + new Vector2(82 * u, mid - 8 * u), shown, active ? finish.Aqua : Ink, 1, false);
            if (over && shown != item.Label) ImGui.SetTooltip(item.Label);
        }

        public void Tour(bool active, bool whileWaiting, Func<NavItem,bool> selected, Action<NavItem,bool> toggle,
            Action<bool> changeWaiting, Action options, string? status)
        {
            float u = Unit;
            // Use the same three-then-two order as the event selector.
            bool split = Width >= 1010 * u;
            bool narrow = Width < 810 * u;
            int columns = split ? 3 : narrow && Width < 529 * u ? 1 : 2;
            int rows = (5 + columns - 1) / columns;
            int row = split ? 80 : 62;
            int bottom = 46 + rows * row + 58;
            bool running = !string.IsNullOrEmpty(status);
            int height = bottom + 88 + (narrow ? 39 : 0) + (extraTourOptions ? 232 : 0) + (running ? 52 : 0);
            BesideScene(NavItem.GateRunner, () =>
            {
                float w = Width;
                var start = Cursor;
                Caption(start + new Vector2(0, 8 * u), "循环参加", w);
                if (w >= 224 * u && TextLink("TourSchedule","活动时间表 ›",start + new Vector2(w-115*u,0),new(115*u,35*u)))
                    nav.Requested = NavItem.Timeline;
                for (int i = 0; i < StarNavigation.Events.Length; ++i)
                {
                    int inRow = Math.Min(columns, 5 - i / columns * columns);
                    float col = (w + 12 * u) / inRow;
                    var at = start + new Vector2((i%columns)*col,(46 + i / columns * row)*u);
                    var item = StarNavigation.Events[i];
                    TourSpot(item, at, new(col-12*u,(row-12)*u),selected(item.Key),toggle);
                }
                var fold = start + new Vector2(0, (bottom - 56) * u);
                if (Fold("ExtraTour","其他安排",extraTourOptions,fold,w)) extraTourOptions = !extraTourOptions;
                var foot = start + new Vector2(0,bottom*u);
                if (extraTourOptions)
                {
                    JoinBelow(start, bottom*u);
                    options();
                    foot.Y = Cursor.Y + 7 * u;
                }
                if (running)
                {
                    ImGui.SetCursorScreenPos(foot);
                    ImGui.TextWrapped(status!);
                    foot.Y = Cursor.Y + 5 * u;
                }
                float launch = narrow ? w : MathF.Min(305*u, w*.36f);
                if (Tick("WaitingTour","等待雏鸟期间也按此安排巡回",whileWaiting,foot,
                    new(narrow ? w : w - launch - 12*u, (narrow ? 34 : 44)*u)))
                    changeWaiting(!whileWaiting);
                if (narrow) foot.Y += 39 * u;
                if (GoldKey("LaunchTour",active ? "停止巡回" : "开始巡回",foot + new Vector2(w-launch,0),
                    new(launch,44*u), active)) nav.ToggleTour=true;
            }, height);
        }

        private static void PopupBody(string id, float width, Action body)
        {
            ImGui.SetNextWindowSizeConstraints(new(Math.Min(width, 320 * Unit), 0),new(Math.Max(width, 320 * Unit), 445 * Unit));
            if (!ImGui.BeginPopup(id)) return;
            try
            {
                body();
                if (ImGui.IsKeyPressed(ImGuiKey.Escape)) ImGui.CloseCurrentPopup();
            }
            finally { ImGui.EndPopup(); }
        }

        // Return at most one edit. The owner applies it after enumeration, so entries
        // with identical games still have independent position, opponent and goal.
        public (int Index, FillerAction Action) Fillers(int count, Func<int,FillerRow> read, Action add, Action<int> edit)
        {
            (int, FillerAction) change = (-1, FillerAction.None);
            bool stacked = Width < 571 * Unit;
            int h = stacked ? 99 : 58;
            Section("Fillers", 93 + Math.Max(1,Math.Min(7,count))*h, () =>
            {
                float u=Unit, w=Width;
                var origin=Cursor;
                Caption(origin + new Vector2(0,7*u),"空档顺序",w);
                if (w > 815 * u)
                    Print(origin+new Vector2(120,9)*u, "按顺序轮换。机遇任务开始或雏鸟可领取时，打完当前局再出发。", finish.Sub,.875f,false);
                if (TextLink("AddFiller","＋ 添加项目",origin+new Vector2(w-112*u,0),new(112*u,34*u)))
                    ImGui.OpenPopup("###AddBetween");
                PopupBody("###AddBetween",315*u,add);
                var at=origin+new Vector2(0,46*u);
                if (count==0)
                {
                    Solid(at,new(w,54*u),finish.Low);
                    Center(at,new(w,54*u), "空档时等待下一场机遇任务",finish.Sub);
                }
                for (int i=0;i<count;i++,at.Y+=h*u)
                {
                    var item=read(i);
                    var box=new Vector2(w,h*u);
                    Solid(at,box,finish.Low);
                    Border(at,box,u,finish.Thin);
                    Print(at+new Vector2(12,21)*u,(i+1).ToString("00"),finish.Sub,.875f,false);
                    if (item.Page is { } key)
                        Art(StarNavigation.Symbol(StarNavigation.Find(key)),at+new Vector2(40,13)*u,new(30*u));
                    float x=w-10*u;
                    var instruction = at + new Vector2(0,(stacked?54:8)*u);
                    bool Control(string verb,string title)
                    {
                        float length=(stacked ? 50 : 62)*u;
                        x-=length;
                        return TextLink("Filler"+verb+i,title,instruction+new Vector2(x,0),new(length,40*u));
                    }
                    if (Control("Drop","移除")) change=(i,FillerAction.Remove);
                    if (i<count-1 && Control("Down","下移")) change=(i,FillerAction.Down);
                    if (i>0 && Control("Up","上移")) change=(i,FillerAction.Up);
                    string id="###FillerSettings"+i;
                    if (Control("Edit","设置")) ImGui.OpenPopup(id);
                    int row=i;
                    PopupBody(id,455*u,()=>edit(row));
                    float space=(stacked?w:x)-92*u;
                    var title=Ellipsis(item.Label,space);
                    var note=Ellipsis(item.Note,space/.875f);
                    Print(at+new Vector2(81,9)*u,title,Ink);
                    Print(at+new Vector2(81,33)*u,note,finish.Sub,.875f,false);
                    if ((title!=item.Label || note!=item.Note) && ImGui.IsMouseHoveringRect(at,at+new Vector2(space+82*u,52*u)))
                        ImGui.SetTooltip(item.Label+"\n"+item.Note);
                }
                JoinBelow(origin,(46+Math.Max(1,count)*h)*u);
            });
            return change;
        }
    }
}
