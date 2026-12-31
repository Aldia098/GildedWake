using System.Numerics;
using System.Reflection;
using System.Security.Cryptography;
using SirenBox.LeapOfFaith.Nav;
using Saucy;
using static Saucy.RescueStep;

var checks = 0;
void Check(bool value, string name)
{
    if (!value) throw new Exception(name);
    checks++;
}

var host = Assembly.GetExecutingAssembly();
var names = host.GetManifestResourceNames().Where(n => n.StartsWith("Saucy.Rescue.")).ToList();
Check(names.Count == 4, "two speeds per course");
if (args.Length > 0)
{
    var plugin = Assembly.Load(File.ReadAllBytes(args[0]));
    foreach (var resource in names)
    {
        using var a = host.GetManifestResourceStream(resource)!;
        using var b = plugin.GetManifestResourceStream(resource)!;
        Check(SHA256.HashData(a).SequenceEqual(SHA256.HashData(b)), "release graph differs " + resource);
    }
}

var plans = 0;
foreach (var site in new[] { RescueSite.Corel, RescueSite.Colossus })
{
    Check(RescueSite.Identify(site.Location, 0) == site, "site by place");
    Check(RescueSite.Identify(0, site.EntryMarker) == site && RescueSite.Identify(0, site.SummitMarker) == site, "marker");
    Check(site.ExpectedNpc(false, 1010447, site.Desk) && site.ExpectedNpc(false, 1010473, site.Desk), "registration");
    Check(!site.ExpectedNpc(false, 1010446, site.Desk) && !site.ExpectedNpc(false, 1010473, site.Summit), "unrelated desk");
    foreach (var npc in new uint[]{1010449,1010450,1010466,1010467,1010468,1010469,1010470})
        Check(site.ExpectedNpc(true, npc, site.Summit) && !site.ExpectedNpc(true, npc, site.Desk), "summit chick");
    Check(!site.ExpectedNpc(true, 1010471, site.Summit), "unrelated NPC");
    foreach (var jog in new[] {false, true})
    {
        var data = site.Load(jog) ?? throw new InvalidDataException("Cannot read " + site.Key);
        Check(data.Graph.Start != null, "embedded map");
        var planner = RescueSite.Planner(data);
        Route Plan(Vector3 feet)
        {
            var path = planner.Plan(feet, new HashSet<int>(), 540);
            Check(path is {ReachesGoal: true} && float.IsFinite(path.Seconds), $"route from {feet} on {site.Key}");
            foreach (var jump in path!.Legs.OfType<Leg.Jump>())
                Check(data.Graph.EdgesOf(jump.From).Any(e => e.Target == jump.To && e.Leap == jump.Leap),
                    "no shortcut at a tested takeoff");
            plans++;
            return path!;
        }
        var route = Plan(data.Course.Start);
        Check(route.Seconds > 1 && route.Jumps >= 2 && route.Trophies.Count == 0, "not a trophy map");
        var feet = data.Course.Start;
        int landed = 0;
        foreach (var (leg,i) in route.Legs.Select((v,i)=>(v,i)))
        {
            Check(route.LandedJumps(route.Legs.Count - i) == landed, "jump progress");
            switch (leg)
            {
                case Leg.Walk w:
                    foreach (var p in w.Points) { Check(site.NearCourse(p), $"bounds {p}"); feet = p; }
                    break;
                case Leg.Jump j:
                    Check(site.NearCourse(j.Leap.Stand) && site.NearCourse(j.Leap.Landing), "jump bounds");
                    Check(j.Leap.Speed <= data.Graph.Speed + .01f && j.Leap.Speed > 0, "speed");
                    feet = j.Leap.Landing;
                    landed++;
                    Plan(feet);
                    Plan(feet + new Vector3(.11f, .05f, -.09f));
                    break;
                default: throw new Exception("unexpected launch");
            }
        }
        Check(landed == route.Jumps && site.OnSummit(feet), "arrived");
        Check(planner.Plan(site.Desk, new HashSet<int>(), 550)?.ReachesGoal != true, "never jump at registration");
        Check(planner.Plan(data.Course.Start, new HashSet<int>(), 1)?.ReachesGoal != true, "time limit");
        planner.ReportFailure(route.Legs.OfType<Leg.Jump>().First());
        Plan(data.Course.Start);
        Console.WriteLine($"{site.Key} {data.Graph.Speed}: {data.Graph.Nodes.Count} nodes, {route.Jumps} jumps · {route.Seconds:F1}s planned");
    }
}

Check(RescueSite.Identify(3,4982059) == null && RescueSite.Identify(2,0) == null && RescueSite.Identify(0,0) == null,"unknown");
var posted = new RescueEvent(RescueSite.Corel, 1600, false, false);
var joined = posted with {Joined = true};
var won = joined with {Finished = true};
RescueFlow New(bool tour = true) => new(81, tour, tour ? 1570 : long.MaxValue);
RescueStep Act(RescueFlow f, RescueEvent e, long now = 1110, bool off = false, bool retry = true, bool closing = false, bool loading = false, ulong player = 81, uint zone = 144, bool manual = false, bool talk = false)
    => f.Decide(player, zone, now, e, loading, manual, closing, retry, off, talk);

var localRescue = new RescueFlow(81, false, long.MaxValue, hereOnly: true);
Check(Act(localRescue, posted) == Cancel && !localRescue.CanAccept(1110,false,false,true),"local entry cannot approach or register");
Check(Act(localRescue, joined) == Climb && !localRescue.CanAccept(1110,true,false,true),"manual platform entry");
Check(Act(localRescue, posted,1111,off:true) == Hold && Act(localRescue, posted,1114,off:true) == Lost &&
      localRescue.Retries == 0, "manual fall cannot auto-register even if normal retry is enabled");
Check(Act(New(), default) == Wait && Act(New(), posted) == Approach, "registration");
Check(Act(New(), joined) == Climb && Act(New(), won) == Expired && Act(New(false),won) == Wait, "one shot");
Check(Act(New(), posted, 1570) == Expired && Act(New(), posted, closing:true) == Expired, "signup window");
foreach (bool tour in new[]{false,true})
{
    var f = New(tour);
    Check(Act(f,posted) == Approach && Act(f,joined) == Climb, "enter");
    Check(Act(f,joined,1111,closing:true) == Climb, "finish current");
    Check(Act(f,default,1112,loading:true) == Hold && Act(f,default,1113) == Hold && Act(f,joined,1114) == Climb, "brief transition");
    Check(Act(f,won,1115) == Unconfirmed, "no false win without chick");
    f.SpokeToChick = true;
    Check(Act(f,joined,1116) == Climb && Act(f,won,1117) == Succeeded, "confirmed");
    Check(Act(f,joined,1118,manual:true) == Cancel && Act(f,joined,1118,player:82) == Cancel && Act(f,joined,1118,zone:388) == Cancel, "takeover");
    Check(Act(f,joined with {Site=RescueSite.Colossus}) == Interrupted && Act(f,posted with {End=2800}) == Interrupted, "drift");
    Check(Act(f,posted,1120) == Hold && Act(f,posted,1124) == Unconfirmed,"never rejoin after final");
    f = New(tour);
    Check(Act(f,joined)==Climb,"resume current");
    for (var n=0; n<4; n++)
    {
        long now=1115+n*25;
        var fall = n%2 == 0 ? posted : joined;
        Check(Act(f,fall,now,off:true)==Hold,"settle before retry");
        Check(Act(f,fall,now+3,off:true)==(n<3?Retry:Lost), "retry cap");
        if (n==3) break;
        Check(Act(f,fall,now+4,off:true)==Approach && Act(f,joined,now+8)==Climb, "return to challenge");
    }
    Check(f.Retries==3, "three retries");
    foreach (var mode in new[]{"disabled","close","late"})
    {
        f = New(tour);
        Check(Act(f,joined)==Climb && Act(f,posted,1200)==Hold, "fall");
        Check(Act(f,posted,mode=="late"?1571:1204,retry:mode!="disabled",closing:mode=="close")==Lost, "no retry "+mode);
    }
}

Check(RescueFlow.OwnsTalk(4,4,900,true) && !RescueFlow.OwnsTalk(4,7,900,true) &&
    !RescueFlow.OwnsTalk(4,4,19000,true) && !RescueFlow.OwnsTalk(0,0,0,true) && !RescueFlow.OwnsTalk(4,4,100,false), "own dialogue");
Check(RescueFlow.ExactQuestion(" 要进行挑战吗？ ", "要进行挑战吗？") &&
    !RescueFlow.ExactQuestion("要再次进行挑战吗？", "要进行挑战吗？") &&
    !RescueFlow.ExactQuestion("要确定购买并进行挑战吗？", "要进行挑战吗？") &&
    !RescueFlow.ExactQuestion("", ""), "strict confirmation text");
var consent = New();
Check(!consent.CanAccept(1100,false,false,true), "no marker no consent");
Act(consent,posted);
Check(consent.CanAccept(1100,false,false,false) && !consent.CanAccept(1100,true,false,false), "initial vs retry");
Check(!consent.CanAccept(1570,false,false,true) && !consent.CanAccept(1110,false,true,true), "late or stopping");
consent.Accepted(false);
Check(!consent.CanAccept(1110,false,false,true), "no double confirmation");
Act(consent,joined);
consent.TakeOver();
Check(Act(consent,joined)==Manual && Act(consent,joined,1140)==Manual &&
    !consent.Resume(82,1140,joined) && !consent.Resume(81,1140,posted) &&
    !consent.Resume(81,1140,joined with {End=1800}) && !consent.Resume(81,1600,joined), "explicit resume only");
Check(consent.Resume(81,1140,joined) && Act(consent,joined,1140)==Climb, "manual resumption");
for(int i=1; i<=3; i++)
{
    int t=1140+i*20;
    Check(Act(consent,posted,t,off:true)==Hold && Act(consent,posted,t+3,off:true)==Retry, "lost "+i);
    Check(consent.CanAccept(t+4,true,false,true) && !consent.CanAccept(t+4,true,false,false), "retry prompt "+i);
    consent.Accepted(true);
    Check(consent.Retries==i && !consent.CanAccept(t+5,true,false,true), "count once "+i);
    Check(Act(consent,joined,t+8)==Climb,"retry entry "+i);
}
consent.TakeOver();
Check(Act(consent,posted,1250)==Cancel,"no rejoin on manual fall");
var blast = new RescueBlast(new(5,0,0), 3.45f);
Check(blast.Blocks(Vector3.Zero,new(5,0,0),true,false), "unsafe landing");
Check(blast.Blocks(Vector3.Zero,new(8,0,0),false,false), "unsafe walk");
Check(!blast.Blocks(Vector3.Zero,new(5,0,0),true,true) && !blast.Blocks(new(3,0,0),new(4,0,0),true,false), "do not freeze on blast or in air");
Check(!blast.Blocks(Vector3.Zero,new(5,3,0),true,false) && !blast.Blocks(Vector3.Zero,new(5,0,5),true,false),"other platform");
Console.WriteLine($"Passed {checks} rescue checks. {plans} route plans on 4 graphs. Two sites, deadlines, handover, failed landings, dialogue, confirmed finish and warning geometry.");
