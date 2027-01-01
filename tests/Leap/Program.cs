// Test the same compressed maps and route code as the plugin, without loading a game.
using System.Reflection;
using System.Security.Cryptography;
using SirenBox.LeapOfFaith;
using SirenBox.LeapOfFaith.Nav;
using Saucy;

int n = 0, scenarios = 0, picked = 0, complete = 0, fixes = 0;
void Check(bool value, string id)
{
    n++;
    if (!value) throw new Exception(id);
}
var ids = Enumerable.Range(0, 1400).Where(i => CourseIds.Contains((uint)i)).Select(i => (ushort)i).ToArray();
Check(ids.Length == 27 && PackedCourse.Load(609) == null, "unrecognized course");
Check(CourseIds.Territory(792) && CourseIds.Territory(899) && CourseIds.Territory(1098)
    && !CourseIds.Territory(144) && !CourseIds.Territory(1335), "territories");
Check(LeapFlow.IsCompetitor("SirenBox", true) && !LeapFlow.IsCompetitor("SirenBox", false)
    && LeapFlow.IsCompetitor("AutoLeap", true) && !LeapFlow.IsCompetitor("Saucy", true), "do not compete");
Check(LeapFlow.StartOnEntry(LeapMode.Here, false) && LeapFlow.StartOnEntry(LeapMode.Tour, true)
    && !LeapFlow.StartOnEntry(LeapMode.Tour, false) && !LeapFlow.StartOnEntry(LeapMode.Next, false), "choice");
Check(LeapFlow.NeedsTransfer(388) && !LeapFlow.NeedsTransfer(144) && !LeapFlow.NeedsTransfer(792), "transfer");
Check(LeapFlow.LiveEntry(1200,1680,1215) && !LeapFlow.LiveEntry(1200,1680,1680) &&
    !LeapFlow.LiveEntry(1200,3000,1222) && !LeapFlow.LiveEntry(1200,1680,800), "active registration only");
Check(ids.All(id => LeapFlow.AcceptPop(true,id) && !LeapFlow.AcceptPop(false,id)) &&
    !LeapFlow.AcceptPop(true, 902) && !LeapFlow.AcceptPop(true,0), "only our leap queue");
Check(LeapFlow.OwnsDialogue(true, 42, 42) && !LeapFlow.OwnsDialogue(false, 42, 42) &&
    !LeapFlow.OwnsDialogue(true, 0, 0) && !LeapFlow.OwnsDialogue(true, 42, 43) &&
    !LeapFlow.OwnsDialogue(true, 42, 0), "only the registrar we contacted");
Check(!LeapFlow.MissedEntry(0,0,10) && !LeapFlow.MissedEntry(0,100,10) &&
    !LeapFlow.MissedEntry(100,100,99) && !LeapFlow.MissedEntry(100,0,99) &&
    LeapFlow.MissedEntry(100,0,100) && LeapFlow.MissedEntry(100,200,25), "one waiting request, one GATE");
FinishChecks.Run(Check);
foreach (var mode in Enum.GetValues<LeapMode>())
{
    var flow = new LeapFlow(mode, 1, 200);
    LeapAction Step(uint zone, ushort id, long now = 0, bool queued = false, bool stop = false, bool competing = false, ulong player = 1, bool loading = false)
        => flow.Advance(player, loading, zone, id, now, queued, stop, competing);
    Check(Step(144,0) == (mode == LeapMode.Here ? LeapAction.Cancel : LeapAction.Register), "origin");
    Check(Step(144,0,200) == LeapAction.Cancel && Step(144,0,stop:true) == LeapAction.Cancel, "cutoff / fledgling");
    Check(Step(144,0,212,true,true) == (mode == LeapMode.Here ? LeapAction.Cancel : LeapAction.Register), "owned pop");
    Check(Step(144,0,290,true) == LeapAction.Cancel && Step(144,0,player:0) == LeapAction.Cancel, "time and logout");
    Check(Step(792,600,competing:true) == LeapAction.Cancel && Step(792,600,player:2) == LeapAction.Cancel, "cancel conflict and character change");
    Check(Step(1335,600) == LeapAction.Cancel && Step(899,609) == LeapAction.Cancel, "wrong duty");
    Check(Step(0,0,loading:true) == LeapAction.Hold && Step(792,0) == LeapAction.Hold, "loading");
    Check(Step(792,607) == LeapAction.OnEntry && Step(792,607,240,stop:true) == LeapAction.InCourse, "one start / finish current");
    Check(Step(792,0,loading:true) == LeapAction.Hold && Step(792,607) == LeapAction.InCourse, "no restart after manual stop");
    Check(Step(792,608) == LeapAction.Cancel && Step(144,0) == LeapAction.Left, "return to tour");
}
RetryChecks.Run(Check);
var samples = new List<object>();
var host = Assembly.GetExecutingAssembly();
if (args.Length > 0)
{
    var plugin = Assembly.Load(File.ReadAllBytes(args[0]));
    var maps = host.GetManifestResourceNames().Where(x => x.StartsWith("Saucy.Leap.")).ToArray();
    Check(maps.Length == 28, "27 maps + corrections");
    foreach (var name in maps)
    {
        using var a = host.GetManifestResourceStream(name)!;
        using var b = plugin.GetManifestResourceStream(name)!;
        Check(SHA256.HashData(a).SequenceEqual(SHA256.HashData(b)), name);
    }
    Check(plugin.GetManifestResourceNames().Contains("Saucy.Leap.LICENSE-AGPL-3.0.txt") &&
          plugin.GetManifestResourceNames().Contains("Saucy.Leap.NOTICE.md"), "attribution");
}
foreach (var id in ids)
{
    var p = PackedCourse.Load(id) ?? throw new Exception($"pack {id}");
    var c = p.Course;
    Check(c.ContentId == id && c.Goal != null && p.Graph.Nodes.Count > 0, $"map {id}");
    Check(c.Candidates.Count == 16 && c.Trophies.Count == 0, $"candidate count {id}");
    var candidates = c.Candidates.Select(t => t.LayoutId).ToHashSet();
    foreach(int delta in new[] { -16, 16 })
    {
        uint[] simulated = [0,0, .. candidates.Take(10).Select(v => (uint)(v+delta)),0];
        var hit = TrophyTable.Find(simulated, candidates, 3);
        Check(hit.Start == 2 && hit.Length == 10 && hit.Delta == delta, $"table {id} {delta} {hit}");
    }
    var cs = Correction.Load(id);
    fixes += cs.Count;
    var routes = new List<string>();
    for (int sample = 0; sample < 3; sample++)
    {
        var prizes = Enumerable.Range(0, 10).Select(i => c.Candidates[(i*7+sample*5)%16] with {
            Tier = i == 0 ? TrophyTier.Gold : i <= 3 ? TrophyTier.Silver : TrophyTier.Bronze
        }).ToArray();
        var planner = new RoutePlanner(p.Graph, c with {Trophies = prizes});
        foreach (var fix in cs) planner.Apply(fix);
        var got = sample == 2 ? new HashSet<int> {0, 6} : [];
        var r = planner.Plan(c.Start, got, 560);
        if (r == null || !r.ReachesGoal) throw new Exception($"No goal {id}, sample {sample}");
        Check(r.Seconds is > 0 and <= 560 && r.Legs.Count > 0, $"legs {id}");
        int landings = 0;
        Check(r.LandedJumps(r.Legs.Count + 1) == 0 && r.LandedJumps(-1) == r.Jumps, "jump meter bounds");
        for (int i=0; i<r.Legs.Count; ++i)
        {
            Check(r.LandedJumps(r.Legs.Count-i)==landings, $"jump progress {id}/{sample}/{i}");
            if (r.Legs[i] is Leg.Jump) landings++;
        }
        Check(r.LandedJumps(0) == landings, "finish progress");
        Check(r.Trophies.All(i => i >= 0 && i < 10 && !got.Contains(i)) &&
              r.Trophies.Count == r.Trophies.Distinct().Count(), $"new prizes {id}");
        if (sample == 0)
        {
            RetryChecks.Map(p.Graph, c with { Trophies = prizes }, r, Check);
            var ordered = r.Trophies.Concat(Enumerable.Range(0,prizes.Length).Except(r.Trophies)).ToList();
            samples.Add(new { id, jumps = r.Jumps, seconds = (int)MathF.Ceiling(r.Seconds),
                planned = r.Trophies.Count, tiers = ordered.Select(index => (int)prizes[index].Tier).ToArray() });
        }
        scenarios++;
        picked += r.Trophies.Count;
        if (r.Trophies.Count + got.Count == 10) complete++;
        routes.Add($"{r.Trophies.Count}/{10-got.Count},{r.Jumps}j,{r.Seconds:F0}s");
    }
    Console.WriteLine($"Course {id}: {string.Join(" | ", routes)}");
}
if (args.Length > 1) File.WriteAllText(args[1], System.Text.Json.JsonSerializer.Serialize(samples) + "\n");
Console.WriteLine($"PASS {ids.Length} courses, {scenarios} plans reach finish, {picked} new targets, {complete} all available, {fixes} corrections, {ids.Length} walk detours and {ids.Length * 3} jump retries, {n} checks.");
