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
            float stamina=38;
            int[] demoValues=[320,150,310,320,190];
            string[] demoLabels=["最高速度","加速力","体力","持久力","适应力"];
            view.Trace=(id,at,size)=>clicks.Add(id,(at,size));
            var pins=new List<string>();
            int width=1000,height=1520,palette=0;
            NavItem current=NavItem.Home;
            bool debug=false, active=false, wide=false;
            string? folder=args.Length!=0?args[0]:null;
            if (folder!=null) Directory.CreateDirectory(folder);
            if(folder!=null)Directory.CreateDirectory(folder);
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
                ImGui.SetNextWindowPos(Vector2.Zero);
                if(!resizing) ImGui.SetNextWindowSize(new(width,height));
                bool quietCorner=!nav.Minimized;
                if (quietCorner) PushQuietCorner();
                ImGui.Begin(nav.Minimized?"金碟夜航###StarRibbon":"金碟夜航  ·  GildedWake  ·  离线测试###Star",ImGuiWindowFlags.NoSavedSettings|ImGuiWindowFlags.NoCollapse|
                    (nav.Minimized?ImGuiWindowFlags.NoTitleBar|ImGuiWindowFlags.NoScrollbar|ImGuiWindowFlags.NoResize:0));
                if(nav.Minimized)adjusted=view.Ribbon(strip);
                else
                {

                view.Header(330786,1260,current==NavItem.Home&&!nav.Library,active);
                ImGui.BeginChild(nav.Library?"###Library":"###Body",Vector2.Zero,false);
                if(nav.Library)view.Directory(debug,Enabled,pins);
                else if(current==NavItem.Home)
                {
                    view.Guide(pins,Enabled,palette,wide,static ()=>new("橡果棕","G9   Lv.26","180羽力级","429 / 2,700","可训练 0 次",429f/2700),
                        static id=>id switch
                        {
                            "arcade"=>new("游乐机","6 台","已加入巡回","1 / 6"),
                            "triad"=>new("自动选牌","开启","已加入巡回","是"),
                            "gate"=>new("参加活动","3 项","空档项目","2 项"),
                            "mahjong"=>new("当前牌桌","东风战4人亲友桌（不带食断）","停止条件","3 次第一名"),
                            _=>new("项目","","状态","")
                        });
                    view.GuideFooter("下一场","快刀斩魔","还有 8:08 开始",.58f,active);
                    ImGui.CollapsingHeader("近期活动");
                }
                else
                {
                    view.Detail(StarNavigation.Parent(current),Enabled,palette);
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
                    else if(current != NavItem.Debug)
                    {
                        var before = ImGui.GetCursorScreenPos();
                        var area = ImGui.GetContentRegionAvail();
                        bool compact = area.X < ImGui.GetFontSize()*52 || area.Y < ImGui.GetFontSize()*13;
                        view.BesideScene(current, () =>
                        {
                            var after = ImGui.GetCursorScreenPos();
                            Check(compact ? after.Y >= before.Y+60 : after.X >= before.X + Math.Min(area.X*.28f,320)-1,
                               $"scene overlaps controls: {current} {width} {after} vs {before}");
                            Check(ImGui.GetContentRegionAvail().X >= Math.Min(100,area.X-20),"no room for controls");
                            if (current == NavItem.About)
                            {
                                view.About(link => openedSource=link);
                                aboutScroll=ImGui.GetScrollMaxX();
                            }
                            else if (arrivalMode && ArrivalKey(current) is { } arrival)
                            {
                                if(view.ArrivalSwitch(arrival,armedHere,false))armedHere=!armedHere;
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
                measured=ImGui.GetWindowSize();
                ImGui.End();
                if (quietCorner) PopQuietCorner();
                ImGui.Render();
                foreach(var (id,rect)in clicks)
                {
                    Check(rect.At.X>=0&&rect.At.X+rect.Size.X<=width+.01f&&rect.Size.X>1&&rect.Size.Y>1,
                        $"out of bounds {width} {id} {rect}");
                }
            }
            void Settle(){Frame();Frame();Frame();}
            void Save(string name)
            {
                if(folder!=null)Render.Capture(Path.Combine(folder,name+".png"),width,height);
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
                current=StarNavigation.Parent(item.Key);
                Settle();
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
            view.TourBill=default;Settle();
            Check(!sceneArt.Any(a=>a.Art=="slice"),"empty plan kept old event icon");
            view.Calm=false;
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
            nav.ShowLibrary();Settle(); Save("native-menu");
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
            Check(Render.Drawn==87,"missing a sheet, icon, map, promenade or course: "+Render.Drawn);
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
            Check(Render.Drawn==131,"missing miniature imagery "+Render.Drawn);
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
