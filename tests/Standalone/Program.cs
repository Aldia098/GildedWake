// SPDX-License-Identifier: AGPL-3.0-or-later
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using Saucy;
using Saucy.OtherGames;
using Saucy.Quests;

static void Check(bool ok, string label)
{
    if (!ok) throw new InvalidDataException(label);
}

if (args.Length is < 2 or > 4)
    throw new ArgumentException("Usage: Standalone <zip> <DalamudHome> [sqpack] [unpacked-directory]");
using var kit = new Package(args[0], args[1], args.ElementAtOrDefault(3));
var plugin = kit.CheckPlugin();
RouteInputTests.Run();
TriadCardTourTests.Run();
kit.CheckFirstRoute(plugin);
kit.CheckNpcApproach(plugin);
kit.CheckMap(args.ElementAtOrDefault(2));

using var routes = plugin.GetManifestResourceStream("GildedWake.Quests.json")!;
var all = QuestRoute.Read(routes);
using var ids = Assembly.GetExecutingAssembly().GetManifestResourceStream("ExpectedQuestIds.json")!;
var expected = JsonSerializer.Deserialize<uint[]>(ids)!;
Check(expected.Length == 107 && all.Keys.Order().SequenceEqual(expected.Order()), "Missing or extraneous quest routes");
Check(QuestRoute.Row(576) == 66112 && QuestRoute.Row(66112) == 66112 && QuestRoute.Row(0) == 0, "Quest id normalization");
var routeType = plugin.GetType("Saucy.Quests.QuestRoute", true)!;
var lookup = routeType.GetMethod("For", BindingFlags.Static | BindingFlags.NonPublic)!;
object? Resolve(uint id) => lookup.Invoke(null, [id]);
Check(Resolve(0) == null && Resolve(131648) == null && Resolve(65536) == null, "Invalid quest id accepted");
foreach (var (id, route) in all)
{
    Check(Resolve(id) is { } entry && ReferenceEquals(entry, Resolve(id + 65536)), $"Runtime lookup {id}");
    Check(route.Steps[0].Any(s => s.Do == "AcceptQuest") && route.Steps[255].Any(s => s.Do == "CompleteQuest"), $"Missing quest endpoint {id}");
    foreach (var step in route.Steps.Values.SelectMany(steps => steps))
    {
        Check(step.At == null || step.At.Length == 3 && step.At.All(float.IsFinite), $"Bad coordinates {id}");
        Check(step.Bits.Length is 0 or 6 && step.Bits.All(b => b is >= 0 and <= 255), $"Bit flags {id}");
        Check(step.Wait is >= 0 and < 90, $"Suspicious wait {id}");
    }
}
var end = all[576].Steps[255].Last();
{
    var manager = new QuestStep {Do="AcceptQuest", Zone=388, Object=1011030};
    Check(CoveringUnlock.Contact(576,manager) && CoveringUnlock.Contact(576,end) &&
        !CoveringUnlock.Contact(576,manager with { Object=1010465 }) && !CoveringUnlock.Contact(577,end), "Only the stable manager and Katering");
    Check(CoveringUnlock.Approach(true,0) == null && CoveringUnlock.Approach(false,0) == 2.3f &&
        CoveringUnlock.Approach(false,1) == 1.8f && CoveringUnlock.Approach(false,2) == 1.4f &&
        CoveringUnlock.Approach(false,3) == null, "Re-approach until the client permits interaction with bounded retries");
    uint[] list = [10147,10148,10149,10150,10151];
    Check(CoveringUnlock.Reward(576,[],list) == 10147 && CoveringUnlock.Reward(576,[4,2],list) == 10150 &&
        CoveringUnlock.Reward(576,[3],list) == 10151 && CoveringUnlock.Reward(576,[4],list) == 10149 &&
        CoveringUnlock.Reward(576,[1],list) == 10148 && CoveringUnlock.Reward(577,[1],list) == 0 &&
        CoveringUnlock.Reward(576,[2],[10147,10148,10149,10150,10150]) == 0, "Match all five optional feeds by selected attribute, default speed");
    Check(CoveringUnlock.Option(10150,list)==3 && CoveringUnlock.Option(10150,[10147,10148,10149,10151,10150])==4 &&
        CoveringUnlock.Option(10150,[10147,10148,10149,10150,10150]) == -1 && CoveringUnlock.Option(10150,[]) == -1 &&
        CoveringUnlock.Option(10150,[10147,10148,10149,10150,0]) == -1 && CoveringUnlock.Option(0,list) == -1,
        "Recheck the specific journal items and their actual order before completion");
}
Check(end.Matches(148, 1010472, end.Point!.Value) && !end.Matches(144, 1010472, end.Point.Value)
    && !end.Matches(148, 1010473, end.Point.Value) && !end.Matches(148, 1010472, end.Point.Value + new Vector3(0, 0, 11)),
    "Breeding unlock must match the right NPC in the right zone");
var probe = new QuestStep { Do = "Interact", Bits = [0, 4, 0, 8, 0, 0] };
Check(!probe.Done([]) && !probe.Done([0,4,0,0,0,0]) && probe.Done([0,5,0,8,0,0]), "Quest progress");
Check(!(probe with { Bits = new int[6] }).Done(new byte[6]), "Zero flags do not complete a step");
Check((probe with { Do = "Duty" }).IsManual && (probe with { Do = "Combat" }).IsManual
    && (probe with { SideQuest = 111 }).IsManual && !probe.IsManual, "Manual handoff");
Check((probe with { Jobs = ["Fisher"] }).Skip(144, 16, _ => false, _ => false), "Wrong job");
Check(!(probe with { Jobs = ["Miner"] }).Skip(144, 16, _ => false, _ => false), "Correct job");
Console.WriteLine($"Quest pack: {all.Count} routes, {all.Values.Sum(v => v.Steps.Values.Sum(s => s.Length))} steps; lookup, tracking and handoff passed.");

var ticket = new VentureTicket(10, 20, 30, 40);
Check(!ticket.IsReady(39) && ticket.IsReady(40) && !default(VentureTicket).IsReady(41), "Not yet due");
Check(ticket.MayRepeat(10,20,30,2,2) && !ticket.MayRepeat(10,20,30,1,2)
    && !ticket.MayRepeat(99,20,30,2,2) && !ticket.MayRepeat(10,99,30,2,2)
    && !ticket.MayRepeat(10,20,99,2,2) && !ticket.MayRepeat(10,20,30,2,0), "Wrong owner, employee, job or price");
Check(!ticket.Renewed(20,30,40,39) && !ticket.Renewed(21,30,100,41)
    && !ticket.Renewed(20,31,100,41) && !ticket.Renewed(20,30,42,43)
    && ticket.Renewed(20,30,100,41), "Only a fresh assignment confirms a renewal");
Console.WriteLine("Retainers: identity, payment, expiry and reassignment guards passed.");

var c = SlicePlanner.Center;
var d = Vector2.UnitX * 6;
var marker = SliceMarker.Start(100);
Check(marker.Spawning(5099) && marker.Falling(5100) && !marker.Falling(12100), "No-timeline fallback");
marker = marker.Observe(1, 3300);
Check(marker.Falling(3300) && !marker.Observe(1, 23000).Falling(23000), "Active marker must not respawn");
marker = marker.Observe(4, 6300);
Check(marker.Falling(7099) && !marker.Falling(7100), "Fade");
var bamboo = SliceHazard.Bamboo(c, 0, false);
Check(bamboo.Contains(c + d, 0) && !bamboo.Contains(c - d, 0) && !bamboo.Contains(c + new Vector2(0, 3), 0), "Falling bamboo direction");
Check(SliceHazard.Bamboo(c, 0, true).Contains(c - d, 0), "Two-sided bamboo");
Check(SliceHazard.Cone(c, 0).Contains(c + Vector2.UnitY * 10, 0) && !SliceHazard.Cone(c, 0).Contains(c - Vector2.UnitY * 10, 0), "Cone axis");
Check(SlicePlanner.Pick(c, []) == null && SlicePlanner.Pick(c, [SliceHazard.Circle(c, 20)]) == null
    && SlicePlanner.Pick(c - d, [bamboo]) == null && SlicePlanner.Pick(c + 3*d, [bamboo]) == null,
    "Safe, blocked or outside stage");
var checks = 0;
for (var i = 0; i < 72; ++i)
{
    var angle = i * MathF.Tau / 72;
    var axis = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
    SliceHazard[] hazards = [SliceHazard.Bamboo(c, angle, true), SliceHazard.Circle(c, 4),
        SliceHazard.Charge(c - axis * 12, c + axis * 12)];
    var target = SlicePlanner.Pick(c, hazards);
    Check(target.HasValue && SlicePlanner.Safe(target.Value, hazards, 0.85f), $"No safe exit {i}");
    Check(SlicePlanner.Pick(c, hazards, target) == target, "Stable exit");
    var updated = hazards.Append(SliceHazard.Circle(target!.Value, 1.5f)).ToArray();
    var redirect = SlicePlanner.Pick(c, updated, target);
    Check(redirect.HasValue && redirect != target && SlicePlanner.Safe(redirect.Value, updated, 0.85f), "New hazard at target");
    checks += 2;
}
Console.WriteLine($"Slice: {checks} exits and replans, stage boundary, marker timing and safe idle passed.");
