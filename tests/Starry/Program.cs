using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;

namespace Saucy;
public unsafe partial class PluginUI
{
    public static void Main(string[] args)
    {
        var context=ImGui.CreateContext();
        try
        {
            var io=ImGui.GetIO();
            io.DisplaySize=new(2500,3600);io.DeltaTime=1f/60;
            Render.Init(io);
            var style=ImGui.GetStyle();
            style.ItemSpacing=new(7,5);style.FramePadding=new(6,4);
            style.WindowPadding=new(10,9);
            style.ScrollbarSize=8;
            style.Colors[(int)ImGuiCol.WindowBg]=new(.10f,.083f,.18f,1f);
            style.Colors[(int)ImGuiCol.FrameBg]=new(.19f,.192f,.278f,1f);
            style.Colors[(int)ImGuiCol.TitleBgActive]=new(.078f,.082f,.133f,1f);
            style.Colors[(int)ImGuiCol.TextDisabled]=new(.68f,.8f,.87f,1f);
            var nav=new StarNavigation();
            var clicks=new Dictionary<string,(Vector2 At,Vector2 Size)>();
            bool recordInk=false, meterDemo=false;
            float adjusted=0, aboutScroll=0;
            string? openedSource=null;
            RibbonStatus strip=new(NavItem.Home,"空闲","330,786 金碟币");
            var stripInk=new List<(string Art, Vector2 A, Vector2 B, Vector2 U, Vector2 V)>();
            var ink=new List<(Vector2,Vector2,uint,Vector2,Vector2)>();
            // Non-contiguous IDs catch accidental writes of the index within a page.
            var sourceText = args.Length > 1 ? args[1] : Path.Combine("preview", "src", "fixtures.json");
            string[] nameList = File.Exists(sourceText)
                ? System.Text.Json.JsonSerializer.Deserialize<string[]>(System.Text.Json.JsonDocument.Parse(File.ReadAllText(sourceText)).RootElement.GetProperty("names"))!
                : [.. Enumerable.Repeat("词条",679), "Aile", "Adoré", "四A", "の", ""];
            var nameRows = nameList.Select((text,i)=>(Id:(uint)(i*3+71),Text:text)).ToList();
            var chineseRows = nameRows.Where(t=>t.Text.Length>0 && t.Text.All(c=>c is >= '\u4e00' and <= '\u9fff')).ToArray();
            nameRows.Insert(8, (3,"Adoré"));nameRows.Insert(79,(4,"混A"));nameRows.Add((5,"アン"));
            bool resizing = false;
            Vector2 measured = default;
            var book = new GuideNameBook();
            bool nameMode=false, firstName=true, arrivalMode=false, armedHere=false;
            uint chosenName=0;
            book.Trace=(id,at,size)=>clicks.Add(id,(at,size));
            string lastPoster="";
            var sceneArt = new List<(string Art,Vector2 At,Vector2 End,Vector2 Uv)>();
            var view=new StarryView(nav,(art,min,max,color,uvMin,uvMax)=>{
                if(art.StartsWith("stage-"))lastPoster=art;
                if(art.StartsWith("stage-") || art.StartsWith("road") || art.StartsWith("breeze") || art.Contains("-flag") || art is "promenade" or "slice" or "runner")
                    sceneArt.Add((art,min,max,uvMin));
                if(recordInk && art=="instruments")ink.Add((min,max,color,uvMin,uvMax));
                if(nav.Minimized) stripInk.Add((art,min,max,uvMin,uvMax));
                Render.Image(art,min,max,color,uvMin,uvMax);
            });
            view.UseSize=Render.UseSize;
            float stamina=38;
            int[] demoValues=[320,150,310,320,190];
            string[] demoLabels=["最高速度","加速力","体力","持久力","适应力"];
            view.Trace=(id,at,size)=>clicks.Add(id,(at,size));
            var pins=new List<string>();
            int width=1000,height=1520,palette=0;
            NavItem current=NavItem.Home;
            bool debug=false, active=false, wide=false;
            bool maxRank=false, pinned=false, dragging=false, raceDesk=false, blocked=false;
            int starts=0, tracksOpened=0, goalsOpened=0;
            bool tourDesk=false, tourWait=true, onTour=false;
            int adding=0, editing=-1;
            bool arcadeDesk=false, arcadeArmed=false,arcadeFixed=true,arcadePlan=false,arcadeOn=false;
            int arcadeCount=3;
            GameButton gameButton=GameButton.None;
            var choices=new HashSet<NavItem>{NavItem.AirForceOne,NavItem.SliceIsRight,NavItem.AnyWayTheWindBlows};
            FillerRow[] samples=[new(NavItem.OutOnALimb,"孤树无援","不限次数"),new(NavItem.TripleTriad,"九宫幻卡","金碟游乐场  ·  不限次数")];
            (int Index,FillerAction Action) fillerCommand=default;
            var passport = new RacePassport(new GuideBird("橡果棕","G9   Lv.26","180羽力级","429 / 2,700","可训练 0 次",429f/2700,0x925A1C),
                9,26,180,"超级冲刺  ·  陆行鸟康复",
                [..demoLabels.Select((name,i)=>new BirdAttribute(name,"★★★★",demoValues[i],500))]);
            StablePlan? stable=null;
            var pairPreview = new PairInfo(new("父鸟  G9 · 背包 1-01","橡果棕",0x925A1C,()=>"父鸟证书"),
                new("母鸟  G9 · 背包 1-02","苍白灰",0xADAAA4,()=>"母鸟证书"),"56.25%","50%","50%","登记与羽色概率");
            int costRows=0;
            StableAction stableAction=StableAction.None;
            int stableModes=0,stableColours=0,stableTraining=0,stableLimits=0,stableForms=0;
            var mature=passport with {
                Bird=new("橡果棕","G9   Lv.50","300羽力级","已满级","可训练 0 次",1,0x925A1C),
                Rank=50,Rating=300,Skills="超级冲刺  ·  体力消耗降低III",
                Stats=[..passport.Stats.Select((row,i)=>row with {Value=(new[]{500,340,500,450,390})[i]})]
            };
            float pageScroll=0;
            float uiScale=1;
            Vector2 windowAt=Vector2.Zero;
            string? folder=args.Length!=0?args[0]:null;
            if (folder!=null) Directory.CreateDirectory(folder);
            int count=0, frames=0, interactions=0;
            void Check(bool condition,string msg)
            {
                count++;
                if(!condition) throw new InvalidOperationException(msg);
            }
            bool Enabled(NavItem key)=>active && key==NavItem.GateRunner;
            void Frame()
            {
                frames++;
                clicks.Clear(); ink.Clear();stripInk.Clear();sceneArt.Clear();
                nav.BeginFrame();
                ImGui.NewFrame();
                if(!dragging)ImGui.SetNextWindowPos(Vector2.Zero);
                view.MoveWindow(pinned);
                if(!resizing) ImGui.SetNextWindowSize(new(width,height));
                bool quietCorner=!nav.Minimized;
                if (quietCorner) PushQuietCorner(uiScale);
                ImGui.Begin(nav.Minimized?"金碟夜航###StarRibbon":"金碟夜航  ·  GildedWake  ·  离线测试###Star",ImGuiWindowFlags.NoSavedSettings|GuideWindowFlags|
                    (nav.Minimized?ImGuiWindowFlags.NoTitleBar|ImGuiWindowFlags.NoScrollbar|ImGuiWindowFlags.NoResize:0));
                using (Render.UseSize(16))
                {
                if(nav.Minimized)adjusted=view.Ribbon(strip);
                else
                {

                view.Header(maxRank?557677:330786,1260,current==NavItem.Home&&!nav.Library,active,palette);
                ImGui.BeginChild(nav.Library?"###Library":"###Body"+current,view.PageSpace(current),false,
                    view.PageFlags(current));
                pageScroll=ImGui.GetScrollY();
                if(nav.Library)view.Directory(debug,Enabled,pins);
                else if(current==NavItem.Home)
                {
                    view.Guide(pins,Enabled,palette,wide,()=>maxRank
                        ? new("橡果棕","G9   Lv.50","300羽力级","已满级","可训练 0 次",1,0x925A1C)
                        : new("橡果棕","G9   Lv.26","180羽力级","429 / 2,700","可训练 0 次",429f/2700,0x925A1C),
                        static id=>id switch
                        {
                            "arcade"=>new("游乐机","6 台","已加入巡回","1 / 6"),
                            "triad"=>new("自动选牌","开启","已加入巡回","是"),
                            "gate"=>new("参加活动","3 项","空档项目","2 项"),
                            "mahjong"=>new("当前牌桌","东风战4人亲友桌（不带食断）","停止条件","3 次第一名"),
                            _=>new("项目","","状态","")
                        });
                    view.GuideFooter("下一场",maxRank?"空军装甲驾驶员":"快刀斩魔",maxRank?"12:58":"08:08",active);
                }
                else
                {
                    view.Detail(current,Enabled,palette);
                    if(current == NavItem.ChocoboRacing && view.Race.InRace)
                    {
                        view.RaceScene();
                        view.LiveMeters(3,view.Race.Percent,stamina);
                        if(meterDemo)
                        {
                            ImGui.Separator();
                            view.Experience("Lv.26 → Lv.27    经验 429 / 2,700",429f/2700);
                            for(int index=0;index<5;index++) view.Attribute(index,demoLabels[index],width<430 && index==1?"★★★☆":width<430 && index==4?"★★☆☆":"★★★★",demoValues[index],500);
                            if(width>=355)Check(ImGui.GetContentRegionAvail().Y>=0,"cropped stat rows at "+width);
                        }
                    }
                    else if(current==NavItem.ChocoboBreeding && stable!=null)
                    {
                        var action=view.StableDesk(stable,
                            ()=>{ stableModes++;foreach (var m in Enum.GetValues<RaisingMode>())ImGui.Selectable(ModeLabel(m));},
                            ()=>{ stableColours++;ImGui.Selectable("不限羽色");ImGui.Selectable("苍白灰");},
                            ()=>{ stableTraining++;ImGui.TextUnformatted("最高速度 · 体力 · 持久力");},
                            ()=>{ stableLimits++;ImGui.TextUnformatted("配种次数    4");});
                        if(action!=StableAction.None)stableAction=action;
                        void Forms(){ stableForms++; ImGui.TextUnformatted("背包证书"); }
                        if(!stable.Keep && stable.Mode==RaisingMode.Breed)
                            view.PairForecast(pairPreview,8,Forms,()=>{costRows++;ImGui.TextUnformatted("预计配种费    6,525 金币");});
                        else
                        {
                            view.Passport(maxRank?mature:passport);
                            view.Certificates(8,Forms);
                        }
                    }
                    else if(current==NavItem.ChocoboRacing && raceDesk)
                    {
                        view.BesideScene(current, () =>
                        {
                            if(view.RaceDesk(view.Race.Title,"跑够 5 场",blocked?"请先到「培养」登记参赛鸟。":null,null,
                                ()=>{tracksOpened++;ImGui.TextUnformatted("太阳海岸");},
                                ()=>{goalsOpened++;ImGui.TextUnformatted("练到 40 级");})) starts++;
                        },328);
                        if(view.ShowRaceSettings) view.Section("Driving",268,()=>ImGui.TextUnformatted("选路、体力与技能"));
                        view.Passport(passport);
                    }
                    else if(current==NavItem.GateRunner && tourDesk)
                    {
                        view.Tour(onTour,tourWait,choices.Contains,(item,on)=>{
                            if (on) choices.Add(item); else choices.Remove(item);
                        },wait=>tourWait=wait,()=>ImGui.TextUnformatted("参加公开赛"),onTour?"巡回中":null);
                        fillerCommand=view.Fillers(samples.Length,i=>samples[i],
                            ()=>{adding++;ImGui.TextUnformatted("添加项目");},
                            i=>{editing=i;ImGui.TextUnformatted(samples[i].Label);});
                    }
                    else if(arcadeDesk)
                    {
                        var cabinet=new ArcadeCard(current,arcadeArmed,false,arcadeOn,arcadePlan,arcadeFixed,arcadeCount,99999,
                            "本次还没有记录。完成游戏后可在这里查看结果。",null);
                        gameButton=view.Arcade(cabinet,(limit,amount)=>{arcadeFixed=limit;arcadeCount=amount;},
                            ()=>ImGui.TextUnformatted("余额上限"),
                            current is NavItem.OutOnALimb or NavItem.FinerMiner ? ()=>ImGui.TextUnformatted("参数") : null);
                    }
                    else if(current != NavItem.Debug)
                    {
                        var before = ImGui.GetCursorScreenPos();
                        var area = ImGui.GetContentRegionAvail();
                        bool compact = area.X < ImGui.GetFontSize()*52 || area.Y < ImGui.GetFontSize()*13;
                        view.BesideScene(current, () =>
                        {
                            var after = ImGui.GetCursorScreenPos();
                            var image = sceneArt.Last(a => a.Art.StartsWith("stage-"));
                            Check(compact ? after.Y >= image.End.Y : after.X >= image.End.X + 12,
                               $"scene overlaps controls: {current} {width} {after} vs {before}");
                            Check(ImGui.GetContentRegionAvail().X >= Math.Min(100,area.X-20),"no room for controls");
                            if (current == NavItem.About)
                            {
                                view.About(link => openedSource=link);
                                aboutScroll=ImGui.GetScrollMaxX();
                            }
                            else if (arrivalMode && ArrivalKey(current) is { } arrival)
                            {
                                if(view.ArrivalSwitch(arrival,armedHere,false,StarNavigation.Find(current).Label))armedHere=!armedHere;
                            }
                            else if (nameMode)
                            {
                                if(book.Draw(firstName,chosenName,"选择名字",firstName?"随机":"不加后半",160,nameRows) is uint id)
                                    chosenName=id;
                            }
                            else if (current == NavItem.LeapOfFaith)
                            {
                                ImGui.TextWrapped("跳跳乐   ·   本场挑战");
                                ImGui.TextWrapped("剩余 08:33    失误 0 次");
                                view.MedalLine([new(2,true,false,0),new(3,true,false,0),new(1,true,false,0),new(3,true,false,0),
                                    new(3,true,false,0), new(2,false,true,1),new(3,false,false,2),new(3,false,false,3),new(2,false,false,4),new(3,false,false,0)]);
                                view.LeapGauge(true,5,10);
                                view.LeapGauge(false,18,34);
                                ImGui.TextWrapped("计划再拿 4 枚    本段预计共 146 秒");
                            }
                            else if (current == NavItem.Cliffhanger)
                            {
                                ImGui.TextWrapped(view.RescueEast ? "巨人柱 · 奇妙广场" : "科瑞尔山 · 圆形广场");
                                ImGui.TextWrapped(view.RescueEast ? "沿平台前进" : "等待前方爆弹消失");
                                ImGui.TextWrapped("剩余 8:42    重试 0 次");
                                view.LeapGauge(false,view.RescueEast ? 7 : 3,view.RescueEast ? 11 : 7);
                                ImGui.SmallButton("手动接管");
                                ImGui.Button("停止营救");
                            }
                            else ImGui.TextUnformatted(StarNavigation.Find(current).Label+"   ·   独立画面测试");
                        });
                    }
                }
                ImGui.EndChild();
                }
                }
                measured=ImGui.GetWindowSize();
                windowAt=ImGui.GetWindowPos();
                ImGui.End();
                if (quietCorner) PopQuietCorner();
                ImGui.Render();
                foreach(var (id,rect)in clicks)
                {
                    Check(rect.At.X>=windowAt.X-.01f&&rect.At.X+rect.Size.X<=windowAt.X+width+.01f&&rect.Size.X>1&&rect.Size.Y>1,
                        $"out of bounds {width} {id} {rect}");
                }
            }
            void Settle(){Frame();Frame();Frame();}
            void Save(string name)
            {
                if(folder==null)return;
                string path=Path.Combine(folder,name+".png");
                Render.Capture(path,width,height);
                if(name is not ("native-hall" or "native-hall-2x"))return;

                // Compare stable, flat areas with the approved two-column guide. Click tests
                // alone can pass when an entire visible layer has disappeared. Avoid text,
                // moving sprites and clock data. Negative offsets measure from the far edge.
                using var image=new System.Drawing.Bitmap(path);
                int step=name=="native-hall"?1:2;
                void Sample(int x,int y,int rgb,string area)
                {
                    var pixel=image.GetPixel((x<0?width:0)+step*x,(y<0?height:0)+step*y);
                    Check((pixel.ToArgb()&0xFFFFFF)==rgb,$"{name} {area} at {x},{y} has color {pixel}");
                }
                foreach(int x in new[]{11,-12})
                    foreach(int y in new[]{11,-12})
                        Sample(x,y,0xFFD77C,"gold corner");
                Sample(600,22,0x2C254A,"single title bar");
                Sample(-100,396,0x19152F,"race link background");
                Sample(-140,485,0x19152F,"breeding link background");
                Sample(520,-37,0x2C254A,"event bar");
                Sample(-53,-58,0xFFD77C,"tour button");
            }
            void Click(string id)
            {
                Settle();
                Check(clicks.ContainsKey(id),"No item "+id);
                var (a,s)=clicks[id];var center=a+s/2;
                Check(center.Y>0 && center.Y<height,"Outside test window "+id);
                io.AddMousePosEvent(center.X,center.Y);Frame();
                io.AddMouseButtonEvent(0,true);Frame();
                io.AddMouseButtonEvent(0,false);Frame();
                interactions++;
            }
            Check(StarIndex.Select(x=>x.Key).Order().SequenceEqual(Enum.GetValues<NavItem>().Order()),"mismatch between nav and UI");
            Check(StarIndex.Count(x=>StarNavigation.Match(x,"",false))==28,"28 visible routes");
            Check(StarIndex.Count(x=>StarNavigation.Match(x,"矿脉掘金",false))==1,"legacy alias");
            Check(!StarNavigation.Match(StarNavigation.Find(NavItem.Debug),"",false),"debug leak");
            Check(StarNavigation.Match(StarNavigation.Find(NavItem.Debug),"",true),"debug unreachable");
            Check(StarNavigation.Parent(NavItem.ChocoboBreeding)==NavItem.ChocoboRacing,"raising tab");
            foreach(var t in new[]{NavItem.OpenTournament,NavItem.CardTour,NavItem.BattlehallCup,NavItem.Deck})
                Check(StarNavigation.Parent(t)==NavItem.TripleTriad,"triad shortcut "+t);
            Check(Areas.SelectMany(x=>x.Links).Select(x=>x.Key).Distinct().Count()==24,"map links");
            foreach (var zone in Areas)
            {
                Click("Zone"+zone.Id);
                Check(Areas[nav.Area]==zone && !nav.Requested.HasValue && !nav.ToggleTour && !nav.Stop,"wrong area "+zone.Id);
                foreach(var link in zone.Links)
                {
                    Click("Place"+link.Key);
                    Check(nav.Requested==link.Key&&!nav.ToggleTour&&!nav.Stop&&!nav.PinsChanged,"map route "+link.Key);
                    Check(StarNavigation.AreaOf(link.Key)==nav.Area,"wrong return area for "+link.Key);
                }
            }
            Click("Plan");Check(nav.Requested==NavItem.GateRunner&&!nav.ToggleTour,"plan");
            Click("Schedule");Check(nav.Requested==NavItem.Timeline&&!nav.ToggleTour,"schedule");
            Click("Tour");Check(nav.ToggleTour&&nav.Requested==null,"tour");
            active=true;
            Click("Tour");Check(nav.ToggleTour&&!nav.Stop,"stop tour");
            Click("StopAll");Check(nav.Stop&&!nav.ToggleTour,"stop all");
            active=false;
            pins.AddRange(["race","mahjong","Home","Settings","invalid","123"]);
            Settle();
            Check(!clicks.ContainsKey("Favorite")&&!clicks.Keys.Any(x=>x.StartsWith("HomePin")), "old area pins");
            var children=Areas.SelectMany(x=>x.Links).Select(x=>x.Key).ToList();
            foreach(var zone in Areas)
            {
                Click("Zone"+zone.Id);
                foreach(var link in zone.Links)
                {
                    Click("MapStar"+link.Key);
                    Check(pins.Last()==link.Key.ToString()&&nav.PinsChanged&&!nav.Requested.HasValue&&!nav.ToggleTour&&!nav.Stop,"map pin "+link.Key);
                    var rect=clicks["Place"+link.Key];
                    Check(rect.At.X+rect.Size.X<=clicks["MapStar"+link.Key].At.X+.01f,"overlap in map");
                }
            }
            Check(pins.SequenceEqual(children.Select(key=>key.ToString())),"wrong submenus");
            foreach(var key in children)
            {
                Click("HomePin"+key);
                Check(nav.Requested==key&&!nav.ToggleTour&&!nav.Stop&&!nav.PinsChanged,"home direct "+key);
            }
            Click("Menu");Check(nav.Library,"open library");
            foreach(var key in children)
            {
                Click("Pinned"+key);
                Check(nav.Requested==key&&!nav.ToggleTour&&!nav.Stop&&!nav.PinsChanged,"menu direct "+key);
                Click("MenuStar"+key);
                Check(!pins.Contains(key.ToString())&&nav.PinsChanged&&!nav.Requested.HasValue&&!nav.ToggleTour&&!nav.Stop,"menu unpin "+key);
                var rect=clicks["Entry"+key];
                Check(rect.At.X+rect.Size.X<=clicks["MenuStar"+key].At.X+.01f,"overlap in directory");
            }
            Check(!pins.Any(),"stars do not clear");
            Check(!clicks.Keys.Any(k=>k.StartsWith("Quick"))&&clicks.Keys.Count(k=>k.StartsWith("MenuStar"))==24,"navigation only");
            active=true;nav.Query="培养";Settle();
            Click("MenuStarChocoboBreeding");
            Check(nav.Query=="培养"&&pins.SequenceEqual(new[]{"ChocoboBreeding"})&&nav.PinsChanged&&!nav.Requested.HasValue&&!nav.ToggleTour&&!nav.Stop,"search pin while active");
            nav.Close();Click("Zonerace");Click("MapStarChocoboBreeding");Check(pins.Count==0&&nav.PinsChanged,"map unpin");
            active=false;Click("Menu");
            foreach(var item in StarIndex.Where(x=>x.Key!=NavItem.Debug))
            {
                Click("Entry"+item.Key);
                Check(nav.Requested==item.Key&&!nav.ToggleTour&&!nav.Stop&&!nav.PinsChanged,"route "+item.Key);
            }
            Console.WriteLine("Menu: 24 submenu stars, 48 direct visits and 28 navigation-only entries passed.");
            debug=true;Click("EntryDebug");Check(nav.Requested==NavItem.Debug,"debug route");debug=false;
            nav.Query="重击水晶塔";Settle();
            Check(clicks.ContainsKey("EntryCrystalTowerStriker")&&clicks.Keys.Count(k=>k.StartsWith("Entry"))==1,"alias filter");
            nav.Close();
            foreach(var item in StarIndex)
            {
                current=nav.Selected(nav.Select(item.Key));
                Check(current==item.Key,"lost leaf "+item.Key);
                Settle();
                if (current != NavItem.Home)
                {
                    Click("Back");
                    Check(nav.Requested==NavItem.Home&&!nav.Stop&&!nav.ToggleTour,"back "+item.Key);
                }
                if (item.Group=="机遇任务")
                {
                    Click("SingleEvents");
                    Check(nav.Requested==nav.LastEvent&&!nav.Stop&&!nav.ToggleTour,"event shortcut");
                }
                foreach(var sibling in StarNavigation.Nearby(current))
                {
                    Click("Near"+sibling.Key);
                    Check(nav.Requested==sibling.Key&&!nav.ToggleTour&&!nav.Stop,"sibling "+sibling.Key);
                }
            }
            // A listener has its own switch, not a second navigation/queue command.
            var supported = Enum.GetValues<NavItem>().Where(x=>ArrivalKey(x)!=null).ToArray();
            Check(supported.Length==16 && supported.Select(ArrivalKey).Distinct().Count()==16, "manual entry routes");
            Check(ArrivalKey(NavItem.ChocoboBreeding)==null && ArrivalKey(NavItem.GateRunner)==null &&
                  ArrivalKey(NavItem.ChocoboRacing)==null && ArrivalKey(NavItem.Deck)==null, "automatic jobs cannot be armed");
            var enabledBefore = new List<string>{ModuleNames.AirForceOne, ModuleNames.SliceIsRight, ModuleNames.Mahjong};
            var planned = ArrivalRules.InitialTour(null, enabledBefore, true, false);
            enabledBefore.Remove(ModuleNames.AirForceOne);
            Check(planned.SetEquals([ModuleNames.SliceIsRight, ModuleNames.AirForceOne]), "migration mixed local switches into tour");
            Check(ArrivalRules.InitialTour(null,enabledBefore,false,false).Count==0, "hint-only became a scheduled GATE");
            planned.Clear();
            Check(ArrivalRules.InitialTour(planned, enabledBefore, true, true).Count==0 && enabledBefore.Contains(ModuleNames.SliceIsRight),"empty tour reset");
            var entryLatch = new ArrivalLatch();
            Check(!entryLatch.Take(false,true,false)&&!entryLatch.Take(true,false,false),"nothing to do outside");
            Check(entryLatch.Take(true,true,false)&&!entryLatch.Take(true,true,false),"repeated start");
            Check(!entryLatch.Take(false,true,false)&&!entryLatch.Take(true,true,true)&&!entryLatch.Take(true,true,false),"stole tour after stop");
            Check(!entryLatch.Take(false,true,false)&&entryLatch.Take(true,true,false),"next match");
            Check(!ArrivalRules.MatchesMachine(false,false,false,true,false),"walking by a cabinet");
            Check(!ArrivalRules.MatchesMachine(false,true,false,false,false),"ambiguous shared UI");
            Check(!ArrivalRules.MatchesMachine(false,false,true,false,false),"NPC menu");
            Check(!ArrivalRules.MatchesMachine(false,false,true,true,true),"another round");
            Check(ArrivalRules.MatchesMachine(true,false,false,false,false)&&ArrivalRules.MatchesMachine(false,true,false,true,false)&&
                  ArrivalRules.MatchesMachine(false,false,true,true,false),"exact entry");
            nav.Close(); active=false; arrivalMode=true;
            height=1240;
            foreach (var n in new[]{320,610,1000}){
                width=n;
                foreach(var item in supported){
                    current=item;
                    string control="Arrival"+ArrivalKey(item);
                    Click(control);Settle();
                    Check(armedHere && !nav.ToggleTour && !nav.Stop && nav.Requested==null,"arm without running "+item);
                    Click(control);Settle();
                    Check(!armedHere && !nav.ToggleTour && !nav.Stop && nav.Requested==null,"independent off "+item);
                }
            }
            Console.WriteLine("Arrival switches: 16 activities, 3 widths, independent on/off, itinerary migration and wrong machine checks passed.");
            width=1160; height=497; current=NavItem.SliceIsRight; armedHere=true;
            io.AddMousePosEvent(-90,-90);Settle(); Save("native-arrival");
            arrivalMode=false;armedHere=false;
            Check(new GuideBill(NavItem.SliceIsRight,31).Countdown=="00:31","under one minute");
            Check(new GuideBill(NavItem.SliceIsRight,3599).Countdown=="59:59","under an hour");
            Check(new GuideBill(NavItem.SliceIsRight,3600).Countdown=="1:00:00","hour boundary");
            Check(new GuideBill(NavItem.SliceIsRight,7200).Countdown=="2:00:00","forecast limit");
            current=NavItem.About;
            foreach(int w in new[]{280,320,355,510,810,920,1160,1440})
            {
                width=w; height=820; Settle();
                Check(clicks.ContainsKey("CreditSaucy") && clicks.ContainsKey("CreditSirenBox"),"missing source credits");
                Check(aboutScroll<1, $"about horizontal scroll at {width}: {aboutScroll}");
                if(w==355)Save("native-about-slim");
                if(w==1160)Save("native-about");
            }
            Check(openedSource == null, "credits link opened without a click");
            Click("CreditSaucy");Check(openedSource=="https://github.com/PunishXIV/Saucy","Saucy link");
            Click("CreditSirenBox");Check(openedSource=="https://github.com/extrant/SirenBox","SirenBox link");
            height=1120;Click("MoreCredits"); Settle();
            Check(clicks.Keys.Count(x=>x.StartsWith("Credit"))==17,"expanded project credits");
            Click("MoreCredits");Settle();Check(clicks.Keys.Count(x=>x.StartsWith("Credit"))==2,"collapsed project credits");
            Console.WriteLine("About: eight widths, seventeen credits, open and collapse passed.");
            view.TourBill = new(NavItem.SliceIsRight,488);
            current=NavItem.GateRunner;
            foreach(int w in new[]{450,810,900,1030,1160,1440})
            foreach(int h in new[]{388,520,740,931})
            {
                width=w; height=h; Settle();
                var art=sceneArt.First(a=>a.Art=="stage-gate");
                var drawn=art.End-art.At;
                Check(MathF.Abs(drawn.Y-drawn.X*.7f)<1.1f,"squashed gate at "+w+" x "+h);
                Check(art.End.Y<=height && art.At.X>=0 && art.End.X<=width,"cropped gate");
                var city=sceneArt.FirstOrDefault(a=>a.Art=="promenade");
                var stamp=sceneArt.FirstOrDefault(a=>a.Art=="slice");
                if(w>=900 && h>=740)
                {
                    Check(city.Art!=null && stamp.Art!=null,"no skyline / tour forecast");
                    Check(city.End.Y<height && city.End.X<width*.32f,"print outside column");
                    Check(stamp.At.Y>art.End.Y && stamp.End.X<art.End.X,"ticket obscures animation");
                    Check(MathF.Abs(city.End.Y-city.At.Y-2*(city.End.X-city.At.X))<1,"skyline stretched");
                }
                if(w<=810)Check(city.Art==null && stamp.Art==null,"narrow screen must keep compact controls");
            }
            width=1080;height=745;view.Calm=true;Settle();
            Check(sceneArt.Single(a=>a.Art=="promenade").Uv==Vector2.Zero,"calm mode");
            Save("native-poster");
            tourDesk=true;width=1186;height=746;
            io.AddMousePosEvent(-999,-999);Settle();Save("native-tour");
            Check(clicks["FillerDrop1"].At.Y+clicks["FillerDrop1"].Size.Y<=height-6,"tour clipping");
            foreach(var item in StarNavigation.Events)
            {
                bool initial=choices.Contains(item.Key);
                Click("Choose"+item.Key);Check(choices.Contains(item.Key)!=initial && !nav.ToggleTour && !nav.Requested.HasValue,"tour toggle "+item.Key);
                Click("Choose"+item.Key);Check(choices.Contains(item.Key)==initial,"tour restore "+item.Key);
            }
            Click("TourSchedule");Check(nav.Requested==NavItem.Timeline,"tour timeline link");
            Click("WaitingTour");Check(!tourWait && !nav.ToggleTour,"waiting setting leaks");
            Click("ExtraTour");Settle();Click("ExtraTour");Settle();
            Click("LaunchTour");Check(nav.ToggleTour&&!nav.Requested.HasValue,"start tour");
            onTour=true;Click("LaunchTour");Check(nav.ToggleTour&&!nav.Requested.HasValue,"stop tour");
            onTour=false;Settle();
            Check(!clicks.ContainsKey("FillerUp0")&&!clicks.ContainsKey("FillerDown1"),"filler limits");
            Click("FillerDown0");Check(fillerCommand==(0,FillerAction.Down),"filler move down");
            Click("FillerUp1");Check(fillerCommand==(1,FillerAction.Up),"filler move up");
            Click("FillerDrop1");Check(fillerCommand==(1,FillerAction.Remove),"filler removal");
            Click("FillerEdit1");Settle();Check(editing==1 && adding==0,"edit filler");Dismiss();
            Click("AddFiller");Settle();Check(adding>0, "add filler");Dismiss();
            height=1520;
            foreach(int n in new[]{320,515,577,821,905,1000,1040,1300})
            {
                width=n;Settle();
                Check(clicks["LaunchTour"].At.Y<clicks["FillerEdit0"].At.Y,"overlapping tour groups");
                Check(clicks["FillerDrop1"].At.Y+clicks["FillerDrop1"].Size.Y<height,"narrow tour");
            }
            tourDesk=false;width=1080;height=745;
            view.TourBill=default;Settle();
            Check(!sceneArt.Any(a=>a.Art=="slice"),"empty plan kept old event icon");
            view.Calm=false;
            current=NavItem.CrystalTowerStriker;width=1186;height=746;arcadeDesk=true;
            io.AddMousePosEvent(-999,-999);Settle();Save("native-arcade-desk");
            Check(gameButton==GameButton.None && arcadeCount==3,"opening game wrote a setting");
            height=1260;
            Click("RoundsMore");Check(arcadeCount==4 && gameButton==GameButton.None,"step forward");
            Click("RoundsLess");Check(arcadeCount==3,"step back");
            Click("LimitGames");Settle();Check(!arcadeFixed&&!clicks.ContainsKey("RoundsLess"),"unlimited setting");
            Click("LimitGames");Check(arcadeFixed && arcadeCount==3,"lost previous count");
            Click("Enroll");Check(gameButton==GameButton.Enroll&&!nav.ToggleTour&&!nav.Requested.HasValue,"add game to filler list");
            arcadePlan=true;Click("Enroll");Check(gameButton==GameButton.None&&nav.Requested==NavItem.GateRunner,"duplicate filler");
            Click("AllRecords");Check(nav.Requested==NavItem.Stats,"records");
            foreach(var item in StarNavigation.Nearby(current))
            {
                current=item.Key;Settle();
                Click("Arrival"+ArrivalKey(current));Check(gameButton==GameButton.Arrival&&!nav.ToggleTour,"arrival dispatch "+current);
                arcadeArmed=true;Settle();Check(!clicks.ContainsKey("PlayArcade"),"manual and run controls overlap "+current);
                arcadeArmed=false;
                Click("PlayArcade");Check(gameButton==GameButton.StartStop&&!nav.Requested.HasValue,"start "+current);
                arcadeOn=true;Settle();Check(!clicks.ContainsKey("Arrival"+ArrivalKey(current)),"active manual takeover "+current);
                Click("PlayArcade");Check(gameButton==GameButton.StartStop,"stop "+current);
                arcadeOn=false;
                Click("ArcadeLimits");Settle();Click("ArcadeLimits");
                if(current is NavItem.OutOnALimb or NavItem.FinerMiner)
                {
                    Click("ArcadeTuning");Settle();Click("ArcadeTuning");
                }
            }
            foreach (int tiny in new[]{320,420,554,710,861,1024})
            {
                width=tiny;height=1340;Settle();
                Check(clicks["PlayArcade"].At.Y<clicks["AllRecords"].At.Y && arcadeCount==3,"arcade geometry "+tiny);
            }
            arcadeDesk=false;current=NavItem.Home;
            Console.WriteLine("Posters: 24 panel sizes, uncut art, forecast, empty plan, reduced motion and native skyline passed.");
            current=NavItem.Home;
            height=3200;
            foreach(bool useWide in new[]{false,true})
            foreach(var n in new[]{280,320,380,480,620,768,820,985,1400})
            {
                width=n;active=true;wide=useWide;Settle();
                foreach (var area in Areas)
                {
                    Click("Zone"+area.Id);
                    Check(Areas[nav.Area]==area&&nav.Requested==null&&!nav.ToggleTour,"cannot select "+area.Id+" width "+n);
                    Settle();
                    Check(clicks.Keys.Count(x=>x.StartsWith("Zone"))==7,"missing areas "+n);
                    Check(clicks.Keys.Count(x=>x.StartsWith("Place"))==area.Links.Length,"missing place "+n);
                    Check(clicks.Keys.Count(x=>x.StartsWith("MapStar"))==area.Links.Length,"missing map star "+n);
                    foreach(var link in area.Links)
                    {
                        Click("Place"+link.Key);
                        Check(nav.Requested==link.Key&&!nav.ToggleTour&&!nav.Stop,"width "+n+" route "+link.Key);
                    }
                }
                nav.ShowLibrary();Settle();
                Check(clicks.Keys.Count(x=>x.StartsWith("Entry"))==28,"missing items "+n);
                Check(clicks.Keys.Count(x=>x.StartsWith("MenuStar"))==24,"missing menu stars "+n);
                nav.Close();
            }
            // Make sure a map label near the bottom of a landmark is also clickable.
            active=false; width=1186;height=746;
            foreach (bool variant in new[]{false,true})
            foreach (var area in variant?WideAreas:Areas)
            {
                wide=variant;
                Settle();
                var (at,dim)=clicks["Zone"+area.Id];
                io.AddMousePosEvent(at.X+dim.X/2,at.Y+(area.Base-area.Y+area.Ry)*dim.Y/(2*area.Ry));Frame();
                io.AddMouseButtonEvent(0,true);Frame();io.AddMouseButtonEvent(0,false);Frame();
                interactions++;
                Check(Areas[nav.Area].Id==area.Id && !nav.Requested.HasValue && !nav.ToggleTour,"label "+area.Id);
            }
            active=false;width=1186;height=746;nav.Area=0;wide=false;
            io.AddMousePosEvent(-999,-999);
            Settle();Save("native-hall");
            Check(clicks["Tour"].At.Y+clicks["Tour"].Size.Y<height,"footer clipped");
            // Compare the confirmed 1186 x 746 layout with a high-DPI window like a game client.
            void CheckChrome()
            {
                Check(GuideWindowFlags.HasFlag(ImGuiWindowFlags.NoTitleBar),"duplicate host title");
                string[] controls=["Home","Menu","Stats","Settings","Minimize","CloseWindow"];
                float right=0;
                foreach(string id in controls)
                {
                    var target=clicks[id];
                    Check(target.At.X>=right && target.At.Y>=9*uiScale &&
                          target.At.Y+target.Size.Y<=70*uiScale+2, "header collision "+id);
                    right=target.At.X+target.Size.X;
                }
                Check(clicks["Menu"].At.X>width*.6f,"menu displaced to left of balance");
                Check(clicks["Tour"].At.Y+clicks["Tour"].Size.Y<height,"activity strip clipped");
                Check(clicks["PlaceChocoboBreeding"].At.Y<clicks["Tour"].At.Y,"race links cropped");
                Check(clicks["Zonerace"].At.X+clicks["Zonerace"].Size.X<clicks["PlaceChocoboRacing"].At.X,"map covers card");
            }
            CheckChrome();
            maxRank=true;view.Race=default(GuideRace).Read(0,21,false,false,false,null,false);
            foreach(float scale in new[]{1.25f,1.5f,1.75f,2f})
            {
                io.FontGlobalScale=uiScale=scale;
                width=(int)(1169*scale);height=(int)(727*scale);
                style.ItemSpacing=new Vector2(7,5)*scale;
                Settle();CheckChrome();
                if(scale==2) Save("native-hall-2x");
            }
            maxRank=false;view.Race=default;io.FontGlobalScale=uiScale=1;style.ItemSpacing=new(7,5);
            width=1186;height=746;Settle();
            io.ConfigWindowsMoveFromTitleBarOnly=true;
            dragging=true;
            foreach(bool locked in new[]{true,false})
            {
                pinned=locked;
                io.AddMousePosEvent(380,38);Settle();io.AddMouseButtonEvent(0,true);Frame();
                io.AddMousePosEvent(430,68);Settle();io.AddMouseButtonEvent(0,false);Settle();
                Check(Vector2.Distance(windowAt,locked?Vector2.Zero:new Vector2(50,30))<2 && !nav.Stop && !nav.ToggleTour,
                       $"title dragging, pinned={locked} at {windowAt}");
            }
            dragging=false;io.ConfigWindowsMoveFromTitleBarOnly=false;io.AddMousePosEvent(-999,-999);
            Console.WriteLine("One title bar, drag lock, account strip, map and footer passed at 100-200% scale.");
            nav.Area=2;Settle();Save("native-arcade");
            palette=1;nav.Area=1;Settle();Save("native-card");
            palette=2;nav.Area=3;Settle();Save("native-gate");
            palette=0;nav.Area=0;wide=true;Settle();Save("native-wide");
            Check(clicks["Tour"].At.Y+clicks["Tour"].Size.Y<height,"wide footer clipped");
            nav.Area=2;Settle();Save("native-wide-arcade");
            nav.Area=3;Settle();Save("native-wide-gate");
            palette=1;nav.Area=1;Settle();
            palette=2;nav.Area=4;Settle();Save("native-wide-mahjong");
            wide=false;palette=0;nav.Area=0;
            for (int selection=18;selection<=25;selection++)
            {
                view.Race=default(GuideRace).Read(0,selection,true,false,false,null,false);
                Settle();
                int course=(selection-18)%4;
                Check(sceneArt.Any(a=>a.Art=="road"+course)&&sceneArt.Any(a=>a.Art=="breeze"+course),"home course "+selection);
                Check(sceneArt.Single(a=>a.Art=="start-flag"+course).At.X<sceneArt.Single(a=>a.Art=="finish-flag"+course).At.X,"missing start or finish marker "+selection);
                if(selection==20) Save("native-home-forest");
            }
            view.Race=default;
            Check(GuideMetrics.Scale(2,0)==1.75f && GuideMetrics.Scale(2,1)==2 && GuideMetrics.Scale(1,0)==1,"local guide scaling");
            Check(GuideMetrics.Scale(1.5f,0)==1.5f && GuideMetrics.Scale(2,2)==1 && GuideMetrics.Scale(1,6)==2,"size overrides");
            width=2048;height=1309;Render.Density=uiScale=GuideMetrics.Scale(2,0);
            maxRank=true;
            Settle(); CheckChrome(); Save("native-hall-175");
            nav.ShowLibrary();Settle();Save("native-menu-175");
            Check(Math.Abs(clicks["EntryHome"].At.Y-clicks["EntryAbout"].At.Y)<1,"four columns at 2048");
            Check(clicks["EntryBattlehallCup"].At.Y+clicks["EntryBattlehallCup"].Size.Y<height-30,"last entry clipped at 175%");
            Click("FoldMenu");
            current=NavItem.ChocoboBreeding;
            var fullPlan=new StablePlan(RaisingMode.Breed,"不限羽色",null,false,true,false,true,"","",
                "最多 4 胎  ·  只用背包证书","已练到 50 级，保留当前参赛鸟。",null,"开始练级",true,false);
            stable=fullPlan;
            io.AddMousePosEvent(-999,-999);Settle();
            Save("native-stable-175");
            Check(clicks.ContainsKey("StableRace")&&!clicks.ContainsKey("StartStable"),"finished racer must not queue");
            Check(clicks["StableRace"].At.Y<height&&clicks["StableMode"].At.Y<clicks["GoalColour"].At.Y,"stable geometry");
            // Bounding rectangles from #evening at 1170x748 CSS pixels and 175% desktop DPI.
            void PreviewRect(string id,float x,float y,float w,float h)
            {
                var (pos,size)=clicks[id];
                Check(Vector2.Distance(pos,new Vector2(x,y)*1.75f)<4 && Vector2.Distance(size,new Vector2(w,h)*1.75f)<4,
                    $"evening mismatch {id} at {pos} size {size}");
            }
            PreviewRect("StableMode",462,200,663,42);
            PreviewRect("GoalColour",386,284,364,41);
            PreviewRect("StableRace",386,443,739,46);
            Click("StableRace"); Check(stableAction==StableAction.Race,"finished link must navigate only");
            width=1170;height=748;Render.Density=uiScale=1;io.AddMousePosEvent(-999,-999);Settle();Save("native-stable");
            void StableClick(string id,StableAction expected)
            {
                stableAction=StableAction.None;Click(id);
                Check(stableAction==expected && !nav.ToggleTour && !nav.Stop && !nav.PinsChanged,"stable action "+id);
            }
            StableClick("PerfectBird",StableAction.Perfect);StableClick("AutoTrain",StableAction.Train);
            StableClick("StableMode",StableAction.None);Settle();Check(stableModes>0,"stable mode popup");
            io.AddKeyEvent(ImGuiKey.Escape,true);Frame();io.AddKeyEvent(ImGuiKey.Escape,false);Settle();
            StableClick("GoalColour",StableAction.None);Settle();Check(stableColours>0,"live feather popup");
            io.AddKeyEvent(ImGuiKey.Escape,true);Frame();io.AddKeyEvent(ImGuiKey.Escape,false);Settle();
            maxRank=false;
            var trainPlan=fullPlan with {Mode=RaisingMode.OnlyRace, Finished=false, Train=true, Note="",
                Training="最高速度 · 体力 · 持久力",Budget="预计还可训练 4 次  ·  饲料最多 5,380 金碟币  ·  每份上限 1,345 金碟币",Start="开始训练并练级"};
            stable=trainPlan;io.AddMousePosEvent(-999,-999);Settle();Save("native-train");
            StableClick("StartStable",StableAction.Start);
            StableClick("TrainingPrefs",StableAction.None);Settle();Check(stableTraining>0,"training controls");
            StableClick("TrainingPrefs",StableAction.None);
            stable=trainPlan with {CanTrainOnce=true};
            StableClick("TrainOnce",StableAction.TrainOnly);
            stable=trainPlan with {Blocker="暂时不能训练。"};Settle();
            Check(!clicks.ContainsKey("StartStable")&&!clicks.ContainsKey("TrainOnce"),"blocked start");
            stable=fullPlan with {Finished=false,Note="",Keep=false,Feather="苍白灰",Colour=0xADAAA4};
            io.AddMousePosEvent(-999,-999);Settle();Save("native-mate");
            Check(costRows>0 && clicks["SeeForms"].At.Y<height-30,"forecast must include certificates and cost");
            StableClick("SeeForms",StableAction.None);Settle();Check(stableForms>0,"forecast forms popup");
            io.AddKeyEvent(ImGuiKey.Escape,true);Frame();io.AddKeyEvent(ImGuiKey.Escape,false);Settle();
            stableForms=0;
            StableClick("WaitAtGate",StableAction.Wait);
            StableClick("CoverLimits",StableAction.None);Settle();Check(stableLimits>0,"purchase controls");
            Check(!clicks.ContainsKey("StartStable")&&!clicks.ContainsKey("StableRace"),"pairing cannot start from goal");
            StableClick("CoverLimits",StableAction.None);
            stable=fullPlan;io.AddMousePosEvent(267,262);Settle();io.AddMouseWheelEvent(0,-8);Settle();
            Check(pageScroll>0 && clicks["SeeForms"].At.Y<height,"passport and forms reachable");
            StableClick("SeeForms",StableAction.None);Settle();Check(stableForms>0,"forms popup");
            io.AddKeyEvent(ImGuiKey.Escape,true);Frame();io.AddKeyEvent(ImGuiKey.Escape,false);Settle();
            foreach(int n in new[]{320,480,650,805,860,980,1170})
            {
                width=n;height=1400;
                foreach(var example in new[]{fullPlan,trainPlan,trainPlan with {CanTrainOnce=true},
                    fullPlan with {Keep=false,Finished=false,Note=""},trainPlan with {Mode=RaisingMode.Pedigree,Keep=false}})
                {
                    stable=example;Settle();
                    Check(clicks["StableMode"].Size.X>70,"stable mode width "+n);
                    if(example.Keep)Check(clicks.ContainsKey("StartStable")||clicks.ContainsKey("StableRace"),"no stable CTA "+n);
                }
            }
            current=NavItem.Home;stable=null;maxRank=false;
            width=925;height=495;nav.ShowLibrary();io.AddMousePosEvent(460,300);Settle();
            var pinnedClose=clicks["FoldMenu"].At;
            float firstRow=clicks["EntryHome"].At.Y;
            io.AddMouseWheelEvent(0,-12);Settle(); Save("native-menu-scroll");
            Check(pageScroll==0&&clicks["FoldMenu"].At==pinnedClose && clicks["EntryHome"].At.Y<firstRow-100,
                "only the result list may scroll");
            Check(clicks["EntryBattlehallCup"].At.Y+clicks["EntryBattlehallCup"].Size.Y<height-15,"library scroll reaches last row");
            Click("EntryBattlehallCup");Check(nav.Requested==NavItem.BattlehallCup,"last row input");
            Click("FoldMenu");Click("Menu");Settle();
            Check(clicks["EntryHome"].At.Y==firstRow,"reopen starts at top");
            io.AddInputCharacter('培');io.AddInputCharacter('养');Settle();
            Check(nav.Query=="培养" && clicks.ContainsKey("EntryChocoboBreeding") && !clicks.ContainsKey("EntryHome"),
                "search accepts Chinese input after scrolling and reopening");
            Click("FoldMenu");
            width=280;height=240;active=true;nav.ShowLibrary();Settle();
            var smallClose=clicks["FoldMenu"].At;
            float menuY=clicks["EntryHome"].At.Y;
            Check(menuY>=smallClose.Y+34 && menuY+clicks["EntryHome"].Size.Y<=height-12,"minimum directory first row");
            io.AddMousePosEvent(140,menuY+15);Settle();
            for(int swipe=0;swipe<6;swipe++){io.AddMouseWheelEvent(0,-12);Settle();}
            Save("native-menu-mini");
            var lastMenuRow=clicks["EntryBattlehallCup"].At.Y;
            Check(clicks["FoldMenu"].At==smallClose && lastMenuRow>=menuY-1 && lastMenuRow<height-56,
                $"minimum active window scrolls to end, first {menuY} last {lastMenuRow}");
            Click("EntryBattlehallCup");Check(nav.Requested==NavItem.BattlehallCup,"compact directory last row input");
            Click("FoldMenu");Check(!nav.Library,"minimum window dismiss");
            active=false;io.AddMousePosEvent(-999,-999);
            Console.WriteLine("Evening scale, stable panels and fixed library header passed at 2048x1309 and compact widths.");
            width=1186;height=746;Render.Density=uiScale=1;maxRank=false;
            nav.ShowLibrary();Settle(); Save("native-menu");
            Check(clicks["EntryBattlehallCup"].At.Y+clicks["EntryBattlehallCup"].Size.Y < height-5,"directory cropped");
            Click("FoldMenu");Check(!nav.Library && nav.Requested==null && !nav.ToggleTour && !nav.Stop,"close library");
            foreach (var dest in new[]{NavItem.Home,NavItem.Stats,NavItem.Settings})
            {
                Click(dest.ToString());Check(nav.Requested==dest && !nav.ToggleTour && !nav.Stop, "header route "+dest);
            }
            nav.Close();width=510;height=1050;Settle();Save("native-tall");
            foreach (var test in new[]{ (389u,1,"太阳海岸"), (390u,0,"荒野大道"),(391u,2,"恬静小路") })
            {
                GuideRace live=default;
                live=live.Read(0,21,true,false,false,null,false);
                Check(!live.Running && live.Percent==0 && live.Random,"queue reset");
                live=live.Read(test.Item1,21,true,true,false,42.25f,false);
                Check(live.Track==test.Item2 && live.Title==test.Item3 && !live.Random,"wrong track");
                Check(live.Running && live.Percent==42.25f,"bad race reading");
                var fractional=live.Read(test.Item1,21,true,true,false,42.8f,false);
                Check(fractional.Percent==42.8f && fractional.DistanceLabel=="43%","inconsistent HUD percentage");
                var waiting=live.Read(test.Item1,21,true,false,false,0,false);
                Check(!waiting.Running && waiting.Percent==0,"running before start");
                var lost=live.Read(test.Item1,21,true,true,false,null,false);
                Check(lost.Percent==42.25f && !lost.Running,"missing progress changed position");
                Check(lost.Read(test.Item1,21,true,true,false,float.NaN,false).Percent==42.25f,"invalid progress");
                var finish=lost.Read(test.Item1,21,true,true,false,99.1f,true);
                Check(finish.Percent==100 && finish.Ended && !finish.Running,"finish");
                Check(finish.Read(test.Item1,21,true,false,true,0,false).Percent==100,"finish lost while settling");
                Check(finish.Read(0,21,true,false,false,null,false).DistanceLabel=="起点","new queue label");
                Check(finish.Read(0,21,true,false,true,null,false).Percent==100,"finish went backwards");
                Check(finish.Read(0,21,true,false,false,null,false).Percent==0,"finish leaked to queue");
                Check(finish.Read(test.Item1,21,false,false,false,null,false).Percent==0,"stale when inactive");
                Check(live.Read(test.Item1,21,true,true,false,-5,false).Percent==0,"negative value");
                Check(live.Read(test.Item1,21,true,true,false,101,false).Percent==100,"over 100");
            }
            for(int i=0;i<24;i++)
            {
                var (a,b)=StarryView.UV(i);Check(a.X>=0 && b.X<=1 && a.Y>=0 && b.Y<=1 && a.X<b.X && a.Y<b.Y,"bad UV");
            }
            foreach (var w in new[]{175,248,315,460,700,840,1160,1480,2460})
            {
                var (pole,flagWidth)=GuideRace.Flag(w,130);
                Check(pole>0 && pole-flagWidth*GuideRace.MastOffset+flagWidth<=w,"flag cut off");
                float far=-1,bird=MathF.Round(Math.Min(130,w*.32f));
                for(int k=0;k<=100;k++){
                    float x=GuideRace.Left(w,bird,k,pole,flagWidth);
                    Check(x>=far && x+bird*74/78<=w && x>=0,"bird clipped or reversed");
                    far=x;
                }
            }
            height=880;palette=0;nav.Close();wide=false;
            foreach(var w in new[]{320,390,620,805,918,1186,1460})
            foreach(var item in StarIndex.Skip(1)){
                current=item.Key;width=w;Settle();
            }
            Click("CloseWindow");Check(nav.CloseWindow&&!nav.Stop&&!nav.Minimized,"header X stopped a task");
            // Use real ImGui pointer events on the native grip, without a synthetic resize callback.
            current=NavItem.Home; width=1186; height=746; active=true; nav.Close(); wide=false;
            io.AddMousePosEvent(-999,-999); Settle();
            resizing=true;
            void DragGrip(float dx,float dy)
            {
                Vector2 before=measured, grip=before-new Vector2(4);
                io.AddMousePosEvent(grip.X,grip.Y);Settle();
                io.AddMouseButtonEvent(0,true);Frame();
                io.AddMousePosEvent(grip.X+dx,grip.Y+dy);Settle();
                io.AddMouseButtonEvent(0,false);Settle();
                Check(Math.Abs(measured.X-before.X-dx)<=2&&Math.Abs(measured.Y-before.Y-dy)<=2,
                      $"grip resize {before} -> {measured} requested {dx}, {dy}");
                Check(!nav.Stop&&!nav.ToggleTour&&!nav.CloseWindow&&!nav.Minimized,"resizing activated a button");
            }
            DragGrip(-334,-154); DragGrip(222,76);
            Console.WriteLine($"Window grip: native drag smaller, larger, no task actions, final size {measured}");
            resizing=false; active=false; io.AddMousePosEvent(-999,-999); Settle();
            var initialViewport=io.DisplaySize;
            nameMode=true;width=1120;height=772;io.DisplaySize=new(width,height);
            current=NavItem.ChocoboBreeding;view.Race=default;nav.Close();
            book.Open(nameRows,0);
            Check(book.Pages==17&&book.Matches.Count==679,"Chinese name count");
            var spans="A-B|B-D|D-F|F-G|G-H|H-J|J-L|L-M|M-N|O-R|R-S|S-T|T-W|W-X|X-Y|Y|Y-Z".Split('|');
            var seenWords=new List<uint>();
            for(int i=0;i<book.Pages;i++)
            {
                book.Jump(i);
                for(int k=book.Start;k<book.End;k++)seenWords.Add(book.Matches[k].Id);
                if (File.Exists(sourceText)) Check(book.PageLabel(i)==$"{i+1} / 17    {spans[i]}","page label " + book.PageLabel(i));
            }
            Check(chineseRows.Select(t=>t.Id).SequenceEqual(seenWords),"lost name or duplicate ID");
            if (File.Exists(sourceText))
            {
                book.Search("阿尔法");Check(book.PageLabel(0)=="1 / 1    A","pinyin filter");
                book.Search("Éternelle");Check(book.Pages==0,"foreign entries");
                book.Search("s");Check(book.Pages>=2&&book.Matches.All(w=>w.Text.All(c=>c>'\u3400')),"initial lookup");
                book.Search("a");Check(book.Matches.Any(w=>w.Text=="阿尔法")&&book.PageLabel(0)=="1 / 1    A","initial A");
                book.Open(nameRows,3);Check(book.Page==0&&!book.Matches.Any(w=>w.Id==3),"old foreign choice");
            }
            book.Search("  ");Check(book.Page==0&&book.Pages==17,"search reset");
            book.Search(chineseRows[^1].Text);Check(book.Matches.Any(r=>r.Id==chineseRows[^1].Id),"name filtering lost id");
            book.Search("~missing~");Check(book.Pages==0 && book.Page==0 && book.End==0,"no matches");
            Click("OpenNameFirst");Settle();Check(clicks.ContainsKey("NextPage") && book.Page==0,"open first name");
            Save("native-names");Click("NextPage");Click("NextPage");Settle();
            Check(book.Page==2,"past first 80");
            Click("Word"+chineseRows[80].Id);Settle();Check(chosenName==chineseRows[80].Id && !clicks.ContainsKey("NextPage"),"first name row ID");
            Click("OpenNameFirst");Settle();Check(book.Page==2,"reopen selected page");
            Click("PrevPage");Click("EmptyName");Check(chosenName==0,"random name");
            firstName=false;chosenName=chineseRows[^1].Id;
            Click("OpenNameSecond");Settle();Check(book.Page==16 && book.End==679,"last word");
            Click("NextPage");Check(book.Page==16,"past end");Settle();Save("native-name-end");
            Click("Word"+chineseRows[^2].Id);Settle();Check(chosenName==chineseRows[^2].Id,"second name row ID");
            nameMode=false;io.DisplaySize=initialViewport;
            Console.WriteLine("Name picker: 679 Chinese non-contiguous IDs, 17 pages, pinyin ranges, forward/back, selection, search, empty and both slots passed.");
            current=NavItem.ChocoboRacing;
            width=1186;height=746;raceDesk=true;
            view.Race=default(GuideRace).Read(0,18,false,false,false,null,false);
            io.AddMousePosEvent(-90,-90);Settle(); Save("native-race-desk");
            Check(clicks["StartRaces"].At.Y<clicks["BirdDetails"].At.Y && starts==0,"race layout or implicit start");
            height=910;Settle();Save("native-race-full");
            Click("RaceSettings");Check(view.ShowRaceSettings && starts==0,"advanced race settings");
            Click("RaceSettings");Check(!view.ShowRaceSettings && starts==0,"close race settings");
            Click("Track");Settle();Check(tracksOpened>0 && goalsOpened==0 && starts==0,"course menu");
            void Dismiss()
            {
                io.AddMousePosEvent(30,150);Frame();
                io.AddMouseButtonEvent(0,true);Frame();io.AddMouseButtonEvent(0,false);Settle();
            }
            int opened=tracksOpened;
            io.AddKeyEvent(ImGuiKey.Escape,true);Frame();io.AddKeyEvent(ImGuiKey.Escape,false);Settle();
            int closed=tracksOpened;
            Click("RaceGoal");Settle();
            Check(goalsOpened>0 && starts==0 && tracksOpened==closed,$"target menu tracks={opened}/{closed}/{tracksOpened} goals={goalsOpened} starts={starts}");
            Dismiss();Click("BirdDetails");Settle();Dismiss();
            Click("StartRaces");Check(starts==1,"race start button");
            blocked=true;Settle();Check(!clicks.ContainsKey("StartRaces"),"still able to start without a bird");
            Click("OpenRaising");Check(nav.Requested==NavItem.ChocoboBreeding&&starts==1,"raising shortcut");
            blocked=false;
            foreach(int small in new[]{320,540,710,866,930,1186})
            {
                width=small;height=1750;Settle();
                Check(clicks["Track"].At.Y<clicks["RaceGoal"].At.Y &&
                    clicks["StartRaces"].At.Y<clicks["BirdDetails"].At.Y && starts==1,"race responsive "+width);
            }
            raceDesk=false;
            width=1186;height=420;
            for(int roulette=18;roulette<=25;roulette++)
            {
                lastPoster="";
                view.Race=view.Race.Read(0,roulette,false,false,false,null,false);Settle();
                var key=new[]{"bird","bird-coast","bird-forest","bird-random"}[(roulette-18)%4];
                Check(lastPoster=="stage-"+key,"wrong race poster "+roulette+" "+lastPoster);
                Check(!sceneArt.Any(a=>a.Art.Contains("-flag")),"course marker overlay on tracking shot "+roulette);
                if(roulette<22)Save("native-track-"+key);
            }
            view.Race=view.Race.Read(390,21,true,true,false,65.4f,false);
            Settle();Save("native-race");
            Check(sceneArt.Any(a=>a.Art=="road0"),"wrong live desert");
            for(int i=0;i<12;i++){Frame();Check(view.Race.Percent==65.4f,"wall time changed the position");}
            view.Race=view.Race.Read(391,21,true,true,false,37.5f,false);Settle();Save("native-race-forest");
            Check(sceneArt.Any(a=>a.Art=="road2")&&sceneArt.Any(a=>a.Art=="breeze2"),"wrong live forest");
            view.Calm=true;
            view.Race=view.Race.Read(389,21,true,true,false,92.5f,false);Settle();
            Check(sceneArt.Any(a=>a.Art=="road1"),"wrong live coast");
            Check(view.Race.Percent==92.5f,"reduced motion stopped reading progress");
            width=405; view.Race=view.Race.Read(391,21,true,true,false,100,true);
            Settle();Save("native-finish");
            foreach(int w in new[]{65,92,133,209,320,466,645,950,1500,2350})
            foreach(int h in new[]{12,16,18,24,32,48})
            {
                int previous=-1;
                foreach(float fraction in new[]{-2f,0f,.2f,1f,6f,15f,20f,30f,33.5f,70f,99.8f,100f,120f})
                {
                    var (cap,room,lit,cells)=StarryView.GaugeSize(w,h,fraction);
                    Check(cap*2+room==w && lit>=previous && lit>=0 && lit<=room,"invalid gauge bounds");
                    Check(cells>=5 && cells<=80 && cells%5==0,"meter sheet bounds");
                    Check(Math.Abs(lit-Math.Clamp(fraction,0,100)*room/100f)<=1,"wrong length");
                    Check((lit==0)==(fraction<=0) && (lit==room)==(fraction>=100),"false empty or full");
                    previous=lit;
                }
            }
            Check(StarryView.MeterTint(1,15)==6 && StarryView.MeterTint(1,15.1f)==3,"red stamina");
            Check(StarryView.MeterTint(1,30)==3 && StarryView.MeterTint(1,30.01f)==2,"amber stamina");
            Check(StarryView.MeterTint(7,6)==2,"low stat mistaken for remaining stamina");
            Check(StarryView.GaugeSize(360,20,float.NaN).Fill==0,"NaN meter");
            meterDemo=true; recordInk=true;
            width=956;height=612; view.Calm=true;
            view.Race=view.Race.Read(390,18,true,true,false,66,false);
            Settle();Save("native-gauges");
            var snapshot=ink.ToArray();Check(snapshot.Length>50,"missing gauges");
            for(int n=0;n<16;n++){Frame();Check(snapshot.SequenceEqual(ink),"motion in quiet mode");}
            view.Calm=false;
            bool animated=false;
            for(int n=0;n<95;n++){Frame();animated|=!snapshot.SequenceEqual(ink);}
            Check(animated,"no shimmer or pulse");
            view.Calm=true;stamina=6;view.Race=view.Race.Read(389,19,true,true,false,100,true);
            foreach(int w in new[]{320,355,391,421,502,549,645,770,890,1188})
            {
                width=w;height=w<550?748:684;Settle();
                Check(ink.All(x=>x.Item1.X>=0 && x.Item2.X<=w && x.Item2.Y<=height && x.Item4.X>=0 && x.Item4.Y>=0 && x.Item5.X<=1 && x.Item5.Y<=1),"gauge clipping or invalid UV at "+w);
                if(w==391) Save("native-gauges-slim");
            }
            recordInk=false;meterDemo=false;
            Console.WriteLine("Gauge coverage: 10 widths, 6 heights, 0-100%, color thresholds, quiet and active readouts passed.");
            current=NavItem.Home;view.Calm=false;view.Race=default;
            Console.WriteLine("Live position, finish, missing data, 3 territories, 28 scenes and right-hand control placement passed.");
            current=NavItem.Cliffhanger;view.Calm=false;width=1104;height=610;
            view.RescuePose=7;view.RescueEast=false;Settle();Save("native-rescue");
            view.RescuePose=15;view.RescueEast=true;Settle();Save("native-colossus");view.RescueEast=false;view.RescuePose=-1;
            Check(Render.Drawn==88,"missing a sheet, icon, map, promenade or course: "+Render.Drawn);
            current=NavItem.LeapOfFaith;view.Calm=false;width=1104;height=610;
            Settle();Save("native-leap");
            current=NavItem.Settings;nav.ShowLibrary();nav.Query="投篮";width=1060;height=690;active=true;
            Click("Minimize");
            Check(nav.Minimized&&nav.Library&&nav.Query=="投篮"&&!nav.Stop&&!nav.ToggleTour,"fold keeps navigation and active session");
            width=976;height=190;
            Settle();
            Check(clicks.Count==4&&clicks.ContainsKey("CloseWindow")&&clicks.ContainsKey("RibbonSize")&&clicks.ContainsKey("Restore")&&clicks.ContainsKey("RibbonDrag"),"hidden guide still accepts input");
            for(int i=0;i<16;i++)Frame();
            Save("native-mini-idle");
            var grip=clicks["RibbonSize"];
            var grab=grip.At + grip.Size*.7f;
            io.AddMousePosEvent(grab.X,grab.Y);Frame();
            io.AddMouseButtonEvent(0,true);Frame();
            io.AddMousePosEvent(grab.X-62,grab.Y);Frame();
            Check(adjusted==-62 && nav.Minimized && !nav.Stop,"resize gesture");
            io.AddMouseButtonEvent(0,false);Frame();
            Check(adjusted==0,"stuck resizing");
            io.AddMousePosEvent(-100,-100);Frame();
            Check(StarryView.RibbonSize(1280,1920).X==976 && StarryView.RibbonSize(1,1920).X==280, "resize limits");
            Check(StarryView.RibbonSize(976,730).X==724,"screen resize");
            foreach(int w in new[]{280,320,390,440,544,620,720,852,976})
            {
                width=w;height=(int)StarryView.RibbonSize(width,1920).Y;
                Check(height is >=126 and <=190 && StarryView.RibbonSize(width,1920).X==w,"mini bounds");
                for(int selection=18;selection<=25;selection++)
                {
                    view.Race=default(GuideRace).Read(0,selection,true,false,false,null,false);
                    strip=RibbonStatus.RaceStrip(view.Race,null,null,"排队中");Frame();
                    int course=(selection-18)%4;
                    Check(stripInk.Any(a=>a.Art=="road"+course)&&stripInk.Any(a=>a.Art=="breeze"+course),"queue art "+selection);
                    Check(stripInk.Single(a=>a.Art=="start-flag"+course).A.X<stripInk.Single(a=>a.Art=="finish-flag"+course).A.X,"flag terrain in queue "+selection);
                    Check(!stripInk.Any(a=>a.Art.StartsWith("mini-land")),"unrelated landscape during queue");
                }
                foreach(uint territory in new uint[]{390,389,391})
                {
                    var r=default(GuideRace).Read(territory,21,true,true,false,0,false);
                    float last=float.MinValue;
                    foreach(var pct in new[]{0f,1,17,40,72,97,100})
                    {
                        view.Race = r = r.Read(territory,21,true,true,false,pct,pct==100);
                        strip=RibbonStatus.RaceStrip(r,3,100-pct,"排队中");
                        Frame();
                        Check(strip.Fraction==pct/100&&strip.Won==(pct==100),"live fraction mismatch");
                        Check(stripInk.Any(a=>a.Art=="road"+r.Track) && stripInk.Any(a=>a.Art=="breeze"+r.Track),"missing local course");
                        var runner=stripInk.Single(a=>a.Art=="runner");
                        Check(runner.A.X>=last&&runner.A.Y>0&&runner.B.Y<=height,"mini runner backward or clipped");
                        last=runner.A.X;
                        Check(stripInk.Any(a=>a.Art=="mini-pop")==strip.Won,"early or absent celebration");
                        Check(stripInk.Any(a=>a.Art=="mini-dust")==(pct>58&&pct<100),"finish dust active outside sprint");
                        if(w==976&&territory==390&&pct==40)Save("native-mini-race");
                        if(w==976&&territory==391&&pct==40)Save("native-mini-forest");
                        if(w==390&&territory==389&&pct==100)Save("native-mini-slim");
                    }
                }
                foreach(var entry in StarIndex.Where(x=>x.Key!=NavItem.Home&&x.Key!=NavItem.Timeline
                    && x.Key!=NavItem.ChocoboRacing && x.Group is not ("系统" or "开发")))
                {
                    strip=new(entry.Key,"等待 · 真实任务详情需要在小窗口截断","8 / 11 跳",.66f,"领鸟 28:07");
                    Frame();
                    Check(stripInk.Any(a=>a.Art=="mini-land"+strip.Land),"missing theatre "+entry.Key);
                    Check(stripInk.Any(a=>a.Art==(entry.Key is NavItem.LeapOfFaith or NavItem.Cliffhanger?"mini-walker":"mini-"+entry.Art)),"actor "+entry.Key);
                    Check(!nav.Stop&&!nav.ToggleTour&&nav.Requested==null&&nav.Library&&nav.Minimized,"task mutated by strip");
                }
            }
            strip=new(NavItem.ChocoboBreeding,"使用 3 级饲料","已训练 3 次",Training:true);Frame();
            strip=new(NavItem.Cliffhanger,"巨人柱","7 / 11 跳",7f/11,East:true);Frame();Save("native-mini-rescue");
            strip=new(NavItem.LeapOfFaith,"等待落地","0 / 12 跳",0);Frame();
            Vector2 Walker()=>stripInk.Single(a=>a.Art=="mini-walker").A;
            var firstWalker=Walker();
            strip=strip with{Progress=.12f};Frame();
            var points=new List<Vector2>();
            for(int i=0;i<30;i++){Frame();points.Add(Walker());}
            Check(points.Select(x=>x.X).Distinct().Count()>=8&&points.Min(x=>x.Y)<points.Last().Y&&points.Last().X>firstWalker.X,"confirmed jump arc");
            Check(points.TakeLast(8).Distinct().Count()==1,"traveller kept moving without a new landing");
            strip=strip with{Progress=.25f,Held=true};Frame();
            var placed=Walker();
            for(int j=0;j<24;j++){Frame();Check(Walker()==placed,"movement during handoff");}
            view.Race=default(GuideRace).Read(389,21,true,true,false,63.25f,false);
            strip=RibbonStatus.RaceStrip(view.Race,4,42,"");
            Frame();
            var oldX=stripInk.Single(x=>x.Art=="runner").A.X;
            view.Race=view.Race.Read(389,21,true,true,false,null,false);
            strip=RibbonStatus.RaceStrip(view.Race,null,null,"");
            for(int j=0;j<25;j++)
            {
                Frame();
                Check(stripInk.Single(a=>a.Art=="runner").A.X==oldX&&!view.Race.Running&&strip.Place==null&&strip.Stamina==null,"lost sample moved or invented telemetry");
            }
            view.Calm=true;Frame();
            var still=stripInk.ToArray();
            for(int j=0;j<26;j++){Frame();Check(still.SequenceEqual(stripInk),"quiet mini motion");}
            view.Calm=false;view.Race=view.Race.Read(144,19,true,false,false,null,false);
            strip=RibbonStatus.RaceStrip(view.Race,null,null,"排队中");
            Frame();
            Check(strip.Fraction==0&&stripInk.Single(a=>a.Art=="runner").A.X<oldX&&!view.Race.InRace,"queue did not return to start");
            Check(Render.Drawn==132,"missing miniature imagery "+Render.Drawn);
            Click("CloseWindow");Check(nav.CloseWindow && !nav.Minimized && nav.Library && !nav.Stop,"ribbon X");
            nav.Minimized=true;
            Click("Restore");
            Check(!nav.Minimized && nav.Library && nav.Query=="投篮" && !nav.Stop&&!nav.ToggleTour,"restore lost navigation");
            width=960;height=700;Frame();
            Check(clicks.ContainsKey("Minimize")&&!clicks.ContainsKey("Restore"),"full header failed to return");
            nav.Close();active=false;
            Click("Minimize");Settle();Click("RibbonDrag");Click("RibbonDrag");
            Check(!nav.Minimized&&!nav.Stop&&current==NavItem.Settings,"double click did not return to settings");
            Console.WriteLine("Ribbon checks passed: 44 overlays and scenes, 3 shared courses plus random queue, 9 widths, queue, loss of HUD, finish, quiet and restore.");
            CheckLiveTabs(Check);
            Console.WriteLine($"Passed {count} assertions in {frames} frames, {interactions} clicks. Native targets 28 + debug, 7 areas, 24 district links, 9 widths in 2 layouts. Textures used {Render.Drawn}.");
        }
        finally { ImGui.DestroyContext(context); }
    }
}
