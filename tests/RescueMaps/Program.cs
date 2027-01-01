// SPDX-License-Identifier: AGPL-3.0-or-later
// Offline only. Read public map placements and walkable surfaces from a local installation.
// Keep the small navigation graphs. Do not export any meshes or game artwork.
using FFXIVClientStructs.FFXIV.Common.Component.BGCollision;
using Lumina;
using Lumina.Data;
using Lumina.Data.Files;
using Lumina.Excel.Sheets;
using SirenBox.LeapOfFaith;
using SirenBox.LeapOfFaith.Nav;
using Saucy;
using System.Numerics;
using static Lumina.Data.Parsing.Layer.LayerCommon;

bool verify = args.Length == 3 && args[2] == "--verify";
if (!verify && args.Length != 2)
    throw new ArgumentException("RescueMaps <game/sqpack> <route directory> [--verify]");
using var game = new GameData(args[0], new LuminaOptions
    { DefaultExcelLanguage = Language.ChineseSimplified, LoadMultithreaded = false });
var actor = game.GetExcelSheet<BNpcBase>()!.GetRow(RescueBomb.BaseId);
var nameRow = game.GetExcelSheet<BNpcName>()!.GetRow(RescueBomb.NameId);
var blast = game.GetExcelSheet<Lumina.Excel.Sheets.Action>()!.GetRow(RescueBomb.Explosion);
if (blast.CastType != 2 || blast.Cast100ms != 0 || blast.EffectRange != RescueBomb.Radius)
    throw new InvalidDataException("Check the rescue bomb's shape, casting time and range");
Console.WriteLine($"{nameRow.Singular} ({actor.RowId}/{nameRow.RowId}) · {blast.Name} ({blast.RowId}) · radius {blast.EffectRange}");
var zone = game.GetExcelSheet<TerritoryType>()!.GetRow(144);
var root = "bg/" + zone.Bg.ToString().Split("/level")[0] + "/";
var layers = game.GetFile<LgbFile>(root + "level/bg.lgb")!.Layers;
var levels = game.GetExcelSheet<Level>()!;
if (!verify) Directory.CreateDirectory(args[1]);
Vector3 Position(uint row)
{
    var p = levels.GetRow(row);
    if (p.Territory.RowId != 144) throw new InvalidDataException($"Unexpected map for {row}");
    return new(p.X, p.Y, p.Z);
}

foreach (var (site, name, entry, target, layer, x, z) in new[] {
    (3, "Corel", 5053505u, 4982057u, "w1eb_b2_body", -30f, -58.3f),
    (1, "Colossus", 5053213u, 4982058u, "w1eb_e1_sabo", 29.53f, 57.96f)
})
{
    var start = Position(entry);
    var finish = Position(target);
    var triangles = new List<Triangle>();
    foreach (var obj in layers.Where(l => l.Name == layer).SelectMany(l => l.InstanceObjects))
    {
        if (obj.Object is not BGInstanceObject e || string.IsNullOrEmpty(e.CollisionAssetPath)) continue;
        var p = obj.Transform;
        var v = p.Translation;
        var r = p.Rotation;
        var s = p.Scale;
        // LGB applies the local X, then Y, then Z rotations to row vectors.
        // Yaw/pitch/roll rotates the tilted Colossus around the wrong vertical axis.
        // Match the main navigation loader (SceneFiles.EulerRotation, z*y*x).
        var transform = Matrix4x4.CreateScale(s.X, s.Y, s.Z)
                        * Matrix4x4.CreateRotationX(r.X)
                        * Matrix4x4.CreateRotationY(r.Y)
                        * Matrix4x4.CreateRotationZ(r.Z)
                        * Matrix4x4.CreateTranslation(v.X, v.Y, v.Z);
        ReadMesh(game.GetFile<FileResource>(e.CollisionAssetPath)!.Data, transform, e.Attribute,
            e.AttributeMask, obj.InstanceId, triangles);
    }
    var terrain = new Terrain(new CollisionMesh(triangles),
        new(x - 17, start.Y - 1, z - 17), new(x + 17, finish.Y + 3, z + 17));
    if (terrain.GroundBelow(finish.X, finish.Z, finish.Y + 1, finish.Y - 3) is not { } y ||
        Math.Abs(y - finish.Y) > 0.2f) throw new InvalidDataException("Goal surface changed");
    // The summit is on the axis of rotation, so it alone cannot validate orientation.
    if (site == 1 && (terrain.GroundBelow(start.X, start.Z, start.Y + 1, start.Y - 1) is not { } entryFloor ||
                      MathF.Abs(entryFloor - start.Y) > .05f))
        throw new InvalidDataException("Colossus starting platform is misaligned");
    foreach (var speed in new[] { 6f, 7.2f })
    {
        var g = new NavGraph(terrain, speed, start, []);
        if (g.Start is not { } node) throw new InvalidDataException("No start platform");
        var course = new Course((ushort)site, null, g.Nodes[node], [], [], finish, 2f, [], [], [], []);
        var planner = RescueSite.Planner(new PackedCourse(course, g));
        var route = planner.Plan(g.Nodes[node], new HashSet<int>(), 560);
        if (route?.ReachesGoal != true || route.Jumps == 0) throw new InvalidDataException("No route to summit");
        var file = Path.Combine(args[1], $"{name}{(int)Math.Round(speed*10)}.nav");
        if (!verify) new PackedCourse(course, g).Save(file);
        using var input = File.OpenRead(file);
        var packed = PackedCourse.ReadStream(input) ?? throw new InvalidDataException("Graph readback");
        if (packed.Course.ContentId != site || packed.Graph.Speed != speed ||
            packed.Course.Goal is not { } goal || Vector3.Distance(goal, finish) > .25f ||
            Vector3.Distance(packed.Course.Start, g.Nodes[node]) > .5f)
            throw new InvalidDataException($"Route no longer matches {name} {speed}");
        var actual = RescueSite.Planner(packed).Plan(packed.Course.Start, new HashSet<int>(), 560);
        if (actual?.ReachesGoal != true || actual.Jumps == 0) throw new InvalidDataException("Route after serialization");
        // Packed paths use the compact grid for straightening corners. Validate every
        // resulting straight segment against the source surfaces, including the step
        // from each nominal landing to the first waypoint on the next platform.
        int walks = 0;
        var feet = packed.Course.Start;
        foreach (var leg in actual.Legs)
        {
            if (leg is Leg.Jump j)
            {
                if (Vector3.Distance(feet, j.Leap.Stand) > .01f)
                    throw new InvalidDataException($"Shortened approach {feet} to {j.Leap.Stand}");
                feet = j.Leap.Landing;
                continue;
            }
            if (leg is not Leg.Walk w) throw new InvalidDataException("Unrecognised leg");
            foreach (var point in w.Points)
            {
                if (Vector3.DistanceSquared(feet, point) > .0001f)
                {
                    if (!g.CanWalk(feet, point))
                        throw new InvalidDataException($"Missing walk surface {name} {speed} from {feet} to {point}");
                    walks++;
                }
                feet = point;
            }
        }
        if (Vector3.Distance(feet, finish) > 2f) throw new InvalidDataException("Goal out of reach");
        var attempts = TestJumps(actual, g, terrain, speed);
        Console.WriteLine($"{name} {speed} · {attempts} landing checks · {walks} walk segments · {g.Nodes.Count} nodes from {g.Nodes[node]} to {finish}, {actual.Jumps} jumps, {actual.Seconds:F2}s");
    }
}

// Try the actual runner at the planned takeoff and four nearby positions.
// The movement input and clock are local. The flight uses the map surfaces.
static int TestJumps(Route route, NavGraph graph, Terrain terrain, float maxSpeed)
{
    var attempts = 0;
    foreach (var leg in route.Legs.OfType<Leg.Jump>())
    {
        var leap = leg.Leap;
        var delta = leap.Landing - leap.Stand;
        var planned = new Vector2(delta.X, delta.Z);
        var v = Vector2.Normalize(planned);
        var side = new Vector2(-v.Y, v.X);
        foreach (var fps in new[] { 20, 24, 30, 60, 90, 120, 144, 240 })
        foreach (var error in new[] { Vector2.Zero, v, -v, side, -side })
        {
            Vector3 stand = leap.Stand + new Vector3(error.X, 0, error.Y) * .105f;
            var y = terrain.GroundBelow(stand.X, stand.Z, stand.Y + .35f, stand.Y - .35f);
            if (y == null) throw new InvalidDataException($"Unstable takeoff {stand}");
            stand.Y = y.Value;
            var (heading, speed) = Launch(leg, stand, maxSpeed, fps);
            var flight = graph.Fly(stand, heading, speed);
            if (flight == null || MathF.Abs(flight.Value.Point.Y - leap.Landing.Y) > .7f ||
                new Vector2(flight.Value.Point.X - leap.Landing.X, flight.Value.Point.Z - leap.Landing.Z).Length() > 1.3f)
                throw new InvalidDataException($"Trajectory at {fps} fps: {stand} to {leap.Landing}, got {flight?.Point}");
            attempts++;
        }
    }
    return attempts;
}

static (Vector2, float) Launch(Leg.Jump leg, Vector3 start, float maxSpeed, int fps)
{
    using var movement = new Movement();
    var runner = new Runner(movement) { PreserveTakeoffs = true };
    var player = Svc.Objects.LocalPlayer!;
    player.Position = start;
    runner.Start([leg], maxSpeed, "rescue-map");
    var speed = 0f;
    for (int i = 0; i < fps; i++)
    {
        MotionRecorder.Time = (double)i / fps;
        runner.Update();
        if (movement.Direction is not { } dir || dir.LengthSquared() < .000001f)
            throw new InvalidDataException($"Missing launch direction at {start}");
        dir = Vector2.Normalize(dir);
        if (movement.JumpRequests > 0)
            return (dir, Math.Min(maxSpeed, speed + JumpPhysics.LiftDelay * JumpPhysics.Acceleration));
        var next = Math.Min(maxSpeed, speed + JumpPhysics.Acceleration / fps);
        var step = dir * ((speed + next) / (2 * fps));
        player.Position += new Vector3(step.X, 0, step.Y);
        speed = next;
    }
    throw new InvalidDataException($"No takeoff at {start} at {fps} fps");
}

static unsafe void ReadMesh(byte[] raw, Matrix4x4 world, ulong value, ulong mask, uint id, List<Triangle> triangles)
{
    if (raw.Length < 64) throw new InvalidDataException();
    var expected = BitConverter.ToInt32(raw, 12);
    int baseline = triangles.Count;
    fixed (byte* bp = raw)
    {
        var seen = new HashSet<int>();
        var todo = new Stack<int>();
        todo.Push(16);
        while (todo.TryPop(out var offset))
        {
            if (offset < 16 || offset > raw.Length - 48 || !seen.Add(offset)) throw new InvalidDataException();
            var node = (MeshPCB.FileNode*)(bp + offset);
            if (node->Child1Offset > 0) todo.Push(checked(offset + node->Child1Offset));
            if (node->Child2Offset > 0) todo.Push(checked(offset + node->Child2Offset));
            var size = 48L + node->NumVertsRaw * 12L + node->NumVertsCompressed * 6L + node->NumPrims * 12L;
            if (offset + size > raw.Length) throw new InvalidDataException();
            var vertices = new Vector3[node->NumVertsRaw + node->NumVertsCompressed];
            for (int j = 0; j < vertices.Length; j++)
            {
                var v = node->Vertex(j);
                vertices[j] = Vector3.Transform(new Vector3(v.X, v.Y, v.Z), world);
            }
            foreach (ref var p in node->Primitives)
                triangles.Add(new(vertices[p.V1], vertices[p.V2], vertices[p.V3], (p.Material & ~mask) | value, id));
        }
    }
    if (triangles.Count - baseline != expected) throw new InvalidDataException("Invalid collision surface count");
}
