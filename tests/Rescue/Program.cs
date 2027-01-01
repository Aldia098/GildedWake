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

// Measured manual platform positions and the floor beneath the tower. They
// check scene alignment, not whether the automation caused any of these falls.
var samples = new (Vector3 Platform, Vector3 Ground)[] {
    (new(32.062f, 26.602f, 72.577f), new(23.381f, 4f, 74.916f)),
    (new(27.246f, 15.683f, 48.519f), new(24.662f, 5.531f, 51.362f)),
    (new(33.928f, 27.326f, 71.936f), new(40.129f, 4f, 71.268f))
};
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
        if (site == RescueSite.Colossus)
        {
            var arrival = new Vector3(41.7732f, 13.0768f, 52.9709f);
            Check(Vector3.Distance(data.Course.Start, arrival) < .35f, "actual entry height");
            Check(Plan(arrival).Jumps > 0, "route at registration arrival");
            foreach (var sample in samples)
            {
                Check(data.Graph.Nearest(sample.Platform, .8f, .3f) != null, "measured platform " + sample.Platform);
                Check(Plan(sample.Platform).Jumps > 0, "can resume on real platform");
                Check(!site.NearCourse(sample.Ground) &&
                    planner.Plan(sample.Ground, new HashSet<int>(), 540)?.ReachesGoal != true, "floor is outside");
            }
        }
        Check(route.Seconds > 1 && route.Jumps >= 2 && route.Trophies.Count == 0, "not a trophy map");
        StartChecks.Run(site, data, jog, Check);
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
        Check(landed == route.Jumps && site.AtFinalWalk(feet, null), "last walk reaches the inner summit");
        SummitChecks.Run(site, route, Check);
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
RescueStep Act(RescueFlow f, RescueEvent e, long now = 1110, bool off = false, bool retry = true, bool closing = false, bool loading = false, ulong player = 81, uint zone = 144, bool manual = false, bool talk = false, bool moving = false)
    => f.Decide(player, zone, now, e, loading, manual, closing, retry, off, talk, moving);

var tower = new RescueEvent(RescueSite.Colossus, 1600, true, false);
var outside = tower with { Joined = false };
foreach (var byKey in new[] { false, true })
{
    var tour = New();
    Check(Act(tour, outside, 1000, off: true) == Approach, "tour to desk");
    tour.Accepted(false);
    Check(Act(tour, tower, 1001, off: true) == Climb && Act(tour, tower, 1012) == Climb, "entry and wait");
    foreach (var t in new[] { 1130, 1181, 1327 })
    {
        if (byKey)
        {
            tour.TakeOver(thisClimb: true);
            Check(Act(tour, tower, t - 6) == Manual && Act(tour, outside, t - 1) == Manual, "no midair interference");
            Check(Act(tour, tower, t, off:true, moving:true) == Manual &&
                  Act(tour, outside, t + 3, off:true, moving:true) == Manual, "do not fight player controls");
        }
        Check(Act(tour, tower, t + 4, off:true) == Hold && Act(tour, outside, t + 6, off:true) == Retry, "fall after release");
        Check(!tour.Manual && Act(tour, tower, t + 7, off:true) == Approach &&
              Act(tour, outside, t + 8, off:true) == Approach, "ignore lagging joined flag on floor");
        Check(tour.CanAccept(t + 9, true, false, true), "retry allowed once");
        tour.Accepted(true);
        Check(Act(tour, tower, t + 10, off:true) == Approach && !tour.CanAccept(t + 10, true, false, true),
            "wait until arrival without duplicate signup");
        Check(Act(tour, tower, t + 11) == Climb, "rejoin at entry, same event");
    }
    Check(tour.Retries == 3 && Act(tour, outside, 1400, off:true) == Hold &&
          Act(tour, outside, 1402, off:true) == Lost, "no fourth attempt");
}
foreach (var mode in new[] { "explicit", "disabled", "closing", "late", "local" })
{
    var tour = mode == "local" ? new RescueFlow(81, false, long.MaxValue, true) : New();
    Check(Act(tour, tower) == Climb, "enter before takeover");
    tour.TakeOver(thisClimb: mode != "explicit");
    Check(Act(tour, outside, mode == "late" ? 1571 : 1150, off:true, retry:mode != "disabled",
        closing:mode == "closing") == Cancel && tour.Retries == 0, "takeover respects " + mode);
}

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
    f.AskedChick();
    Check(Act(f,joined,1116) == Climb && Act(f,won,1117) == Succeeded, "confirmed");
    Check(Act(f,joined,1118,manual:true) == Cancel && Act(f,joined,1118,player:82) == Cancel && Act(f,joined,1118,zone:388) == Cancel, "takeover");
    Check(Act(f,joined with {Site=RescueSite.Colossus}) == Interrupted && Act(f,posted with {End=2800}) == Interrupted, "drift");
    f = New(tour);
    Check(Act(f,joined) == Climb, "enter before early final flag");
    f.AskedChick();
    Check(Act(f,won,1117,talk:true) == Hold && Act(f,default,1118,talk:true) == Hold &&
          Act(f,default,1119) == Succeeded, "finish the chick dialogue even if the confirmation is brief");
    f = New(tour);
    Check(Act(f,joined) == Climb, "enter before missing final flag");
    f.AskedChick();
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
BombChecks.Run(Check);
SummitChecks.Dialogue(Check);
Console.WriteLine($"Passed {checks} rescue checks. {plans} route plans on 4 graphs. Two sites, deadlines, handover, failed landings, dialogue, confirmed finish, overlapping blasts and automatic resumption.");
