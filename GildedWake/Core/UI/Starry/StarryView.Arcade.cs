using Dalamud.Bindings.ImGui;
using System;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private enum GameButton { None, StartStop, Enroll, Arrival }

    private readonly record struct ArcadeCard(NavItem Item, bool Armed, bool Playing, bool Started, bool InPlan,
        bool Fixed, int Games, int MaxGames, string Record, string? Status);

    private sealed partial class StarryView
    {
        private NavItem? arcadeOptions;
        private NavItem? tuning;

        private int Stepper(string key, Vector2 at, float width, int value, int max)
        {
            float u=Unit;
            float keyWidth=42*u;
            var button=new Vector2(keyWidth);
            var size=new Vector2(width,42*u);
            Solid(at,size,finish.Low);
            if (FlatKey(key+"Less","−",at,button)) value--;
            if (FlatKey(key+"More","＋",at+new Vector2(width-keyWidth,0),button)) value++;
            var center=at+new Vector2(keyWidth,0);
            ImGui.SetCursorScreenPos(center);
            float room=width-2*keyWidth;
            float inset=MathF.Max(2*u,(room-Measure(value.ToString()))*.5f-4*u);
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding,new Vector2(Math.Min(inset,room*.32f),13*u));
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize,0);
            ImGui.SetNextItemWidth(room);
            ImGui.InputInt("###GuideNumber"+key,ref value,0,0);
            ImGui.PopStyleVar(2);
            return Math.Clamp(value,1,max);
        }

        public bool MainButton(string id,string title,bool stop=false)
        {
            var at=Cursor;
            var size=new Vector2(Width,44*Unit);
            bool clicked=GoldKey(id,title,at,size,stop);
            Advance(at,size.Y+3*Unit);
            return clicked;
        }

        public GameButton Arcade(ArcadeCard card,Action<bool,int> change,Action limits,Action? adjust)
        {
            var result=GameButton.None;
            string key=ArrivalKey(card.Item)!;
            bool more=arcadeOptions==card.Item;
            bool tune=adjust!=null && tuning==card.Item;
            bool slim=Width<555*Unit;
            int height=330+(slim?122:0)+(adjust!=null?54:0)+(more?295:0)+(tune?320:0);
            BesideScene(card.Item,()=>
            {
                float u=Unit, w=Width;
                var origin=Cursor;
                string label=StarNavigation.Find(card.Item).Label;
                if (!card.Started)
                {
                    if (ArrivalSwitch(key,card.Armed,card.Playing,label)) result=GameButton.Arrival;
                }
                else
                {
                    Caption(origin+new Vector2(0,7*u),label,w);
                    JoinBelow(origin,46*u);
                    ImGui.TextWrapped(card.Status??"游戏进行中");
                }
                var row=Cursor+new Vector2(0,8*u);
                float half=slim?w:(w-14*u)*.5f;
                bool fixedGames=card.Fixed;
                if (Tick("LimitGames","打完指定局数后停止",card.Fixed,
                        row+new Vector2(0,slim?0:18*u),new(half,42*u))) fixedGames=!fixedGames;
                int count=card.Games;
                if (fixedGames)
                {
                    var input=row+(slim?new Vector2(0,50*u):new Vector2(half+14*u,0));
                    Print(input,"游玩局数",finish.Sub,1,false);
                    count=Stepper("Rounds",input+new Vector2(0,24*u),half,count,card.MaxGames);
                }
                else if (!slim) Print(row+new Vector2(half+14*u,31*u),"不限局数",finish.Sub,1,false);
                if (fixedGames!=card.Fixed || count!=card.Games) change(fixedGames,count);

                var fold=row+new Vector2(0,(slim&&fixedGames?130:80)*u);
                if (Fold("ArcadeLimits","余额与休息",more,fold,w)) arcadeOptions = more ? null : card.Item;
                if (more)
                {
                    JoinBelow(fold,54*u);
                    limits();
                    fold=Cursor+new Vector2(0,3*u);
                }
                else fold.Y+=54*u;
                if (adjust!=null)
                {
                    if (Fold("ArcadeTuning","玩法与参数",tune,fold,w)) tuning=tune?null:card.Item;
                    if (tune)
                    {
                        JoinBelow(fold,54*u);
                        adjust();
                        fold=Cursor+new Vector2(0,3*u);
                    }
                    else fold.Y+=54*u;
                }
                var buttons=fold+new Vector2(0,22*u);
                float buttonWidth=(w-14*u)/2;
                if (FlatKey("Enroll",card.InPlan?"查看巡回安排":"加入巡回空档",buttons,new(buttonWidth,46*u)))
                {
                    if (card.InPlan) nav.Requested=NavItem.GateRunner;
                    else result=GameButton.Enroll;
                }
                var action=buttons+new Vector2(buttonWidth+14*u,0);
                if (card.Armed && !card.Started)
                    Center(action,new(buttonWidth,46*u),card.Playing?"正在执行":"等待你开局",finish.Aqua);
                else if (GoldKey("PlayArcade",card.Started?"停止游戏":"开始游戏",action,new(buttonWidth,46*u),card.Started))
                    result=GameButton.StartStop;
                JoinBelow(buttons,50*u);
            },height);
            Section("Record",125,()=>
            {
                var origin=Cursor;
                float w=Width,u=Unit;
                Caption(origin+new Vector2(0,7*u),"最近记录",w);
                if (TextLink("AllRecords","全部统计 ›",origin+new Vector2(w-98*u,0),new(98*u,34*u)))
                    nav.Requested=NavItem.Stats;
                var pos=origin+new Vector2(0,45*u);
                Solid(pos,new(w,38*u),finish.Low);
                Border(pos,new(w,38*u),u,finish.Thin);
                var note=Ellipsis(card.Record,w-24*u);
                Print(pos+new Vector2(12,11)*u,note,finish.Sub,1,false);
                if (note!=card.Record && ImGui.IsMouseHoveringRect(pos,pos+new Vector2(w,38*u))) ImGui.SetTooltip(card.Record);
                JoinBelow(origin,83*u);
            });
            return result;
        }
    }
}
