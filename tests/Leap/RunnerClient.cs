using System.Numerics;
using Dalamud.Game.ClientState.Conditions;

// Exercise the production Runner with deterministic frame times and a fake client.
namespace Dalamud.Game.ClientState.Conditions
{
    public enum ConditionFlag { BetweenAreas, Jumping, Jumping61 }
}
namespace SirenBox.LeapOfFaith
{
    internal static class Svc
    {
        public static class Log
        {
            public static readonly List<string> Messages = [];
            public static void Information(string message) => Messages.Add(message);
        }
        internal sealed class Player { public Vector3 Position { get; set; } }
        internal static class Objects { public static Player? LocalPlayer { get; } = new(); }
        public static readonly Dictionary<ConditionFlag, bool> Condition =
            Enum.GetValues<ConditionFlag>().ToDictionary(flag => flag, _ => false);
    }
    public sealed class Movement : IDisposable
    {
        public Movement() => Current = this;
        public static Movement? Current { get; private set; }
        public static bool Walking { get; set; }
        public bool UserInput { get; set; }
        public int JumpRequests { get; private set; }
        public void Dispose() { Release(); Current = null; }
        public Vector2? Direction { get; private set; }
        public void Drive(Vector2? direction) => Direction = direction;
        public void Release() => Direction = null;
        public static bool Jump() { Current!.JumpRequests++; return true; }
    }
    internal sealed class MotionRecorder
    {
        public static double Time { get; set; }
        public double Elapsed => Time;
        public void Start() => Time = 0;
        public string Stop(string name) => name;
    }
    internal static class Journal { public static void Write(string message) { } }
}