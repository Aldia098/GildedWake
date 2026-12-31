// Offline stand-ins for the game boundaries only. The decision code comes from the compile links.
global using static Saucy.TestWorld;
global using Dalamud.Game.ClientState.Conditions;
global using Saucy.Framework;
using System.Numerics;

namespace Dalamud.Game.ClientState.Conditions { internal enum ConditionFlag { BetweenAreas, BetweenAreas51 } }
namespace FFXIVClientStructs.FFXIV.Component.GUI { internal struct AtkUnitBase { internal readonly bool IsVisible => true; } }
namespace ECommons
{
    internal static unsafe class GenericHelpers
    {
        internal static bool TryGetAddonByName<T>(string name, out T* ptr) where T: unmanaged
        {
            // Only a boolean visibility result is needed. No real pointer data is read.
            ptr = (T*)Saucy.TestWorld.Addon;
            return name == Window;
        }
        internal static bool IsAddonReady<T>(T* ptr) where T: unmanaged => ptr != null;
    }
}

namespace Saucy
{
    internal static class TestWorld
    {
        internal static nint Addon { get; set; }
        internal static string Window { get; set; } = "";
        internal static Config C { get; } = new();
        internal static Managers P { get; } = new();
        internal static List<string> Played { get; } = [];
        internal static int Refreshes { get; private set; }
        internal static void RefreshModules() => Refreshes++;
    }

    internal sealed class Config
    {
        internal HashSet<string> EnabledModules { get; } = [];
        internal HashSet<string> PlayOnArrival { get; } = [];
        internal Config GoldSaucerGates => this;
        internal HashSet<string>? TourGates { get; set; }
        internal bool SliceIsRightAutoMovement { get; set; }
        internal bool WindBlowsAutoMovement { get; set; }
        internal bool IsModuleEnabled(string name) => EnabledModules.Contains(name) ||
            ArrivalSession.MachineName==name || GoldSaucerGateRunner.AssistedGate==name;
        internal void SetModuleEnabled(string name, bool on)
        {
            if (on) EnabledModules.Add(name);
            else EnabledModules.Remove(name);
        }
        internal void Save() { }
    }

    internal static class Svc
    {
        internal static class ClientState
        {
            internal static bool IsLoggedIn { get; set; } = true;
            internal static uint TerritoryType { get; set; } = 144;
        }
        internal static class PlayerState { internal static ulong ContentId { get; set; } = 100; }
        internal static class Objects { internal static Actor LocalPlayer { get; } = new(0); }
        internal static class Targets
        {
            internal static Actor? Target { get; set; }
            internal static Actor? SoftTarget { get; set; }
        }
        internal static Dictionary<ConditionFlag,bool> Condition { get; } =
            new() {{ConditionFlag.BetweenAreas,false},{ConditionFlag.BetweenAreas51,false}};
    }
    internal record Actor(uint BaseId)
    {
        internal Vector3 Position => new();
    }

    internal static unsafe partial class GoldSaucerGateRunner
    {
        private enum Phase { Idle, Joining, Playing, Travel }
        private static Module.GateType gate;
        private static Phase phase;
        internal static bool IsRunning { get; private set; }
        internal static void Visit(Module.GateType type, string stage)
        {
            gate = type;
            phase = Enum.Parse<Phase>(stage);
            IsRunning = phase != Phase.Idle;
            SyncGateModule();
        }
    }
    internal static class LeapSession
    {
        internal static bool Active { get; set; }
        internal static bool OnTour { get; set; }
        internal static bool InCourse { get; set; }
        internal static bool CanStartHere => InCourse && !Active;
        internal static bool StartHere() { Played.Add("leap"); return Active = true; }
        internal static void Stop() => Active = false;
    }
    internal sealed class Site { public bool NearCourse(Vector3 _) => true; }
    internal record struct GateEvent(Site? Site, bool Joined, bool Finished);
    internal static class RescueWorld
    {
        internal static GateEvent Live { get; set; }
        internal static GateEvent Read() => Live;
    }
    internal static class RescueSession
    {
        internal static bool Active { get; set; }
        internal static bool OnTour { get; set; }
        internal static bool StartHere() { Played.Add("rescue"); return Active = true; }
        internal static void Stop() => Active=false;
    }
    internal static class TriadUiState
    {
        internal static bool Open { get; set; }
        internal static bool IsBoardVisible() => Open;
    }
    internal static class TriadBoardAutomation
    {
        internal static void Tick() { if (TriadUiState.Open) Played.Add("triad"); }
    }
    internal static class TriadRunSession { internal static bool ModuleEnabled { get; set; } }
    internal static class TriadCardTour { internal static bool IsRunning => false; }
    internal static class TriadBattlehallCup { internal static bool IsRunning => false; }
    internal static class TriadMapNavigation { internal static bool IsNavigationActive => false; }
    internal static class TriadSpareCards { internal static bool IsRunning => false; }
    internal static class TriadCupPrize { internal static bool IsRunning => false; }
    internal static class ParkQuest { internal static bool IsRunning { get; set; } }
    internal static class AutoRetainerPause { internal static bool IsBlocking { get; set; } }
    internal static class RetainerBellTrip { internal static bool IsActive => false; }
    internal enum GoldSaucerArcadeMachine { Cuff, Limb, Miner, Striker, Toss, Paw }
    internal sealed class Managers
    {
        internal Arcade.ArcadePlayer LimbManager { get; } = new(GoldSaucerArcadeMachine.Limb);
        internal Arcade.ArcadePlayer MinerManager { get; } = new(GoldSaucerArcadeMachine.Miner);
    }
    internal static class GoldSaucerArcadeMachineHelper
    {
        internal static readonly GoldSaucerArcadeMachine[] All = Enum.GetValues<GoldSaucerArcadeMachine>();
        private static readonly string[] Names = [ModuleNames.CuffACur,ModuleNames.OutOnALimb,ModuleNames.FinerMiner,
            ModuleNames.CrystalTowerStriker,ModuleNames.MonsterToss,ModuleNames.MooglesPaw];
        internal static string GetModuleName(GoldSaucerArcadeMachine m) => Names[(int)m];
    }
    internal static class ArcadeMachineSession
    {
        internal static GoldSaucerArcadeMachine? Final { get; set; }
        internal static void MarkPlayingFinalRound(GoldSaucerArcadeMachine m) => Final=m;
    }
}
namespace Saucy.Framework
{
    internal static class Module { internal enum GateType { None, AirForceOne, SliceIsRight, AnyWayTheWindBlows } }
    internal static class GateDirector
    {
        internal static Module.GateType Joined { get; set; }
        internal static bool IsInGate(Module.GateType gate) => gate == Joined;
    }
    internal static class ArcadeMachineGate
    {
        internal static bool Menu { get; set; }
        internal static bool AtMachine { get; set; }
        internal static bool HasVisibleArcadeStartMenu() => Menu;
        internal static bool IsUsingMachine() => AtMachine;
        internal static void TryConfirmStartMenu(GoldSaucerArcadeMachine m, string _) => Played.Add("menu:"+m);
    }
    internal static class GoldSaucerRewardHelper
    {
        internal static bool Visible { get; set; }
        internal static bool IsVisible() => Visible;
    }
    internal static class ArcadeMachineBaseIds
    {
        internal static readonly uint[] Cuff=[101],Limb=[102],Miner=[103],CrystalTowerStriker=[104],MonsterToss=[105],MooglesPaw=[106];
    }
}
namespace Saucy.Arcade
{
    internal sealed class ArcadePlayer(GoldSaucerArcadeMachine machine)
    {
        internal static ArcadePlayer Find(GoldSaucerArcadeMachine m) => new(m);
        internal bool IsInActiveMinigame => Window == machine.ToString();
        internal void RunModule() => Played.Add(machine.ToString());
    }
}
namespace Saucy.FinerMiner { internal static class FinerMinerInfo { internal const string AddonName="MiniGameMiner"; } }
namespace Saucy.Cactpot { internal static class CactpotSessionActivity { internal static bool IsMiniActive { get; set; } internal static bool IsJumboActive { get; set; } } }
namespace Saucy.Mahjong
{
    internal static class MahjongGame { internal static bool EnsureFunctions()=>true; }
    internal static class MahjongSession
    {
        internal static bool IsInMatch { get; set; }
        internal static bool IsEnabled { get; set; }
    }
    internal static class MahjongAutoPlay { internal static bool Enabled { get; set; } }
}
namespace Saucy.KeyboundBrawler
{
    internal static class KeyboundBrawlerAutomation
    {
        internal static bool IsInActiveMinigame { get; set; }
        internal static void OnUpdate(bool allowQueue) { Played.Add(allowQueue?"queue":"keys"); }
        internal static void Reset() { }
    }
}
namespace Saucy.ChocoboRacing { internal static class ChocoboRacingSession { internal static bool IsEnabled { get; set; } } }
namespace Saucy.ChocoboBreeding
{
    internal static class BreedingRun { internal static bool IsRunning { get; set; } }
    internal static class StableErrand { internal static bool IsRunning => false; }
}
namespace Saucy.Verminion { internal static class VerminionRun { internal static bool IsInMatch => false; internal static bool IsStartingStage => false; } }
