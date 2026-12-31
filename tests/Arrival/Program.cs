using Saucy;
using Saucy.KeyboundBrawler;
using Saucy.Mahjong;
using Gate = Saucy.Framework.Module.GateType;
using Machine = Saucy.GoldSaucerArcadeMachine;
using static Saucy.ModuleNames;
using static Saucy.ArrivalSession;

int count = 0;
void Verify(bool condition, string why)
{
    count++;
    if (!condition) throw new InvalidOperationException(why);
}
void Pulse()
{
    Tick();
    if (MachineName != null) PlayMachine();
}
void EndGame()
{
    Release();
    Played.Clear();
    Svc.Targets.Target = Svc.Targets.SoftTarget = null;
    ArcadeMachineGate.Menu = ArcadeMachineGate.AtMachine = false;
    GoldSaucerRewardHelper.Visible = false;
    Window = "";
    ArcadeMachineSession.Final = null;
}
unsafe
{
    FFXIVClientStructs.FFXIV.Component.GUI.AtkUnitBase fake = default;
    Addon = (nint)(&fake);
}
var passive = new[] { SliceIsRight, AnyWayTheWindBlows, AirForceOne, MiniCactpot, JumboCactpot };
var deferred = new[] { Mahjong, KeyboundBrawler, TripleTriad, ArrivalRules.Leap, ArrivalRules.Rescue }
    .Concat(GoldSaucerArcadeMachineHelper.All.Select(GoldSaucerArcadeMachineHelper.GetModuleName)).ToArray();
C.TourGates = [AirForceOne];
foreach (string key in deferred.Concat(passive))
{
    Set(key, true);
    Pulse();
    Verify(Armed(key) && !Playing(key), "arming triggered "+key);
    Verify(C.TourGates.SetEquals([AirForceOne]),"arming mutated the itinerary");
}
Set("ChocoboRacing",true);
Set("GateRunner",true);
Verify(C.PlayOnArrival.SetEquals(deferred) && C.EnabledModules.SetEquals(passive), "wrong preferences");
for(int i=0;i<500;i++) Pulse();
Verify(Played.Count==0 && !MahjongAutoPlay.Enabled && !GoldSaucerGateRunner.IsRunning, "started an idle run");

// Manual and scheduled play are independent, including hint-only movement.
foreach(var pair in new[]{(SliceIsRight,Gate.SliceIsRight),(AnyWayTheWindBlows,Gate.AnyWayTheWindBlows),(AirForceOne,Gate.AirForceOne)})
{
    var (name, gate)=pair;
    GoldSaucerGateRunner.SetItinerary(name,false);
    if (name == AirForceOne) Svc.ClientState.TerritoryType=1335;
    else GateDirector.Joined = gate;
    Pulse();
    Verify(Playing(name) && !GoldSaucerGateRunner.IsRunning && !GoldSaucerGateRunner.OnItinerary(name),"manual entry");
    GateDirector.Joined = Gate.None;
    Svc.ClientState.TerritoryType=144;
    Set(name,false);
    GoldSaucerGateRunner.SetItinerary(name,true);
    GoldSaucerGateRunner.Visit(gate,"Travel");
    Verify(!C.IsModuleEnabled(name) && !Armed(name),"travel enabled gameplay too early");
    GoldSaucerGateRunner.Visit(gate,"Joining");
    Verify(C.IsModuleEnabled(name)&&!Armed(name),"tour needed temporary handler");
    Verify(!C.SliceIsRightAutoMovement && !C.WindBlowsAutoMovement,"tour changed manual movement");
    GoldSaucerGateRunner.Visit(gate,"Playing");
    Verify(GoldSaucerGateRunner.DodgeSlices==(name==SliceIsRight)&&GoldSaucerGateRunner.AvoidWind==(name==AnyWayTheWindBlows),"incorrect movement");
    GoldSaucerGateRunner.Visit(Gate.None,"Idle");
    Verify(!C.IsModuleEnabled(name)&&!GoldSaucerGateRunner.DodgeSlices&&!GoldSaucerGateRunner.AvoidWind,"temporary handler leaked");
    Set(name,true);
    GoldSaucerGateRunner.Visit(gate,"Playing");
    GoldSaucerGateRunner.Visit(Gate.None,"Idle");
    Verify(C.IsModuleEnabled(name)&&Armed(name),"tour cleared manual preference");
}

foreach(var m in GoldSaucerArcadeMachineHelper.All)
{
    string name=GoldSaucerArcadeMachineHelper.GetModuleName(m);
    Svc.Targets.Target=new Actor((uint)(101+(int)m));
    Pulse();
    Verify(Played.Count==0,"targeting alone is never enough");
    ArcadeMachineGate.Menu=true; Pulse();
    Verify(Played.Count==0,"an ordinary menu does not start a game");
    ArcadeMachineGate.AtMachine=true; Pulse();
    Verify(MachineName==name && Played.SequenceEqual(["menu:"+m]),"menu route "+m);
    Verify(!C.EnabledModules.Contains(name),"stored an active machine");
    ArcadeMachineGate.Menu=false;
    Pulse(); Verify(Played.Count==1,"no interaction during UI transition");
    Window=m switch{Machine.Limb=>"MiniGameBotanist",Machine.Miner=>"MiniGameMiner",_=>m.ToString()};
    Pulse();
    Verify(ArcadeMachineSession.Final==m && Played.Count==2,"only play one round");
    Window=""; GoldSaucerRewardHelper.Visible=true;Pulse();
    Verify(Played.Count==2,"tried to start another game from a reward");
    GoldSaucerRewardHelper.Visible=false;ArcadeMachineGate.Menu=true;Pulse();
    Verify(Played.Count==2,"auto-confirmed another round");
    Set(name,false); Pulse();
    Verify(MachineName==null && Played.Count==2 && !Armed(name),"turn off");
    Set(name,true);
    EndGame();
}
Window="MiniGameAimg";Pulse();
Verify(Played.Count==0,"ambiguous aiming window");
Svc.Targets.Target=new Actor(103);Pulse();
Verify(Played.SequenceEqual(["Miner"]),"miner misdetected as limb");
Svc.Targets.Target=null;Pulse();
Verify(Played.SequenceEqual(["Miner","Miner"]),"lost target mid-round");
Svc.Targets.Target=new Actor(102);Pulse();
Verify(Played.Count==2,"dispatched the miner player for a newly selected limb machine");
EndGame();

MahjongSession.IsInMatch=true;Pulse();
Verify(MahjongAutoPlay.Enabled&&!MahjongSession.IsEnabled,"do not start table discovery");
MahjongAutoPlay.Enabled=false;Pulse();
Verify(!MahjongAutoPlay.Enabled,"error re-armed the same match");
MahjongSession.IsInMatch=false;Pulse();MahjongSession.IsInMatch=true;Pulse();
Verify(MahjongAutoPlay.Enabled,"second match");
MahjongSession.IsInMatch=false;Pulse();
Verify(!MahjongAutoPlay.Enabled&&Armed(Mahjong),"release on exit");
TriadUiState.Open=true;Pulse();TriadUiState.Open=false;Pulse();
Verify(Played.SequenceEqual(["triad"])&&!TriadRunSession.ModuleEnabled,"triad invited a rematch");
KeyboundBrawlerAutomation.IsInActiveMinigame=true;Pulse();
KeyboundBrawlerAutomation.IsInActiveMinigame=false;Pulse();
Verify(Played.SequenceEqual(["triad","keys"]),"automatic queue or incorrect task");
EndGame();

ParkQuest.IsRunning=true;
LeapSession.InCourse=true;Pulse();
Verify(!LeapSession.Active && Played.Count==0,"auto-entry must not take over during a quest");
LeapSession.InCourse=false;ParkQuest.IsRunning=false;Pulse();
LeapSession.InCourse=true;Pulse();LeapSession.Stop();Pulse();
Verify(Played.SequenceEqual(["leap"]),"restarted after stop");
LeapSession.InCourse=false;Pulse();LeapSession.InCourse=true;Pulse();
Verify(Played.SequenceEqual(["leap","leap"]),"failed to rearm on new entry");
Set(ArrivalRules.Leap,false);Pulse();
Verify(!LeapSession.Active,"leap stop");
LeapSession.InCourse=false;Set(ArrivalRules.Leap,true);EndGame();
RescueWorld.Live=new(new Site(),false,false);Pulse();
Verify(Played.Count==0,"auto-registration at rescue");
RescueWorld.Live=new(new Site(),true,false);Pulse();
RescueSession.Stop();Pulse();
Verify(Played.SequenceEqual(["rescue"]),"restarted a stopped rescue");
RescueWorld.Live=default;Pulse();EndGame();
GoldSaucerGateRunner.Visit(Gate.SliceIsRight,"Playing");
LeapSession.InCourse=true;Pulse();
GoldSaucerGateRunner.Visit(Gate.None,"Idle");Pulse();
Verify(Played.Count==0,"stole control from the tour");
LeapSession.InCourse=false;Pulse();EndGame();
GoldSaucerGateRunner.Visit(Gate.AirForceOne,"Playing");
TriadUiState.Open=true;Pulse();GoldSaucerGateRunner.Visit(Gate.None,"Idle");Pulse();
Verify(Played.Count==0,"took over the same card game after stopping a tour");
TriadUiState.Open=false;Pulse();
TriadUiState.Open=true;Pulse();
Verify(Played.SequenceEqual(["triad"]),"the next board should work");
TriadUiState.Open=false;Pulse();EndGame();
GoldSaucerGateRunner.Visit(Gate.AirForceOne,"Playing");
KeyboundBrawlerAutomation.IsInActiveMinigame=true;Pulse();
GoldSaucerGateRunner.Visit(Gate.None,"Idle");Pulse();
Verify(Played.Count==0,"took over the same keybound match");
KeyboundBrawlerAutomation.IsInActiveMinigame=false;Pulse();EndGame();
var plan=C.TourGates.ToArray();
DisarmAll();Pulse();
Verify(!C.EnabledModules.Any()&&!C.PlayOnArrival.Any()&&C.TourGates.SetEquals(plan),"global stop changed the plan");
Verify(Refreshes>0&&Played.Count==0,"no dispatch on global stop");
Console.WriteLine($"PASS {count} manual arrival checks, 16 activities, 6 machines, 3 tour leases, one-shot handling, no live game.");
