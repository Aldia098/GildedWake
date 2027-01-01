using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using MappingTheRealm.WorldTravel.GameInterop;
using MappingTheRealm.Navigation.Movement;
using MappingTheRealm.Navigation.Terrain;
using System;
using System.Linq;

namespace MappingTheRealm.Navigation;

internal sealed partial class NavigationSession : IDisposable
{
    private readonly ShutdownPlan shutdown = new();
    internal TerritoryNavigation Territory { get; }
    internal GroundMeshManager Ground { get; }
    internal RouteFollower Follower { get; }
    internal MovementQueue Movement { get; }
    internal bool InterruptedThisFrame { get; private set; }
    internal TravelHost Travel { get; }
    internal ZoneGeneration Generation { get; }
    private sealed class ZoneBuilder(NavigationSession session) : IZoneBuilder
    {
        public string Key => session.Territory.CurrentKey;
        public uint Territory => Svc.ClientState.TerritoryType;
        public bool GroundEnabled => NavigationPreferences.Current.GroundMeshWanted(Territory);
        public bool JumpsEnabled => session.Ground.JumpsWanted(Territory);
        public bool JumpsReady => session.Ground.JumpsReady && session.Ground.WalkSnapshot(Key)?.Territory == Territory;
        public bool CanStart => !session.Territory.LayoutDeferred && !TerritoryNavigation.InCutscene && !session.Travel.IsPathing &&
            !session.Movement.TaskInProgress && session.Follower.Waypoints.Count == 0 &&
            !session.Territory.PathfindInProgress && Svc.Objects.LocalPlayer != null;
        public BuildState Flight => session.Territory.LoadState;
        public BuildState Ground => session.Ground.GenerationState;
        public object FlightOwner => session.Territory.LoadOwner;
        public object? GroundOwner => session.Ground.GenerationId;
        public void BuildFlight() => session.Territory.Reload(false);
        public void RefreshGround() => session.Ground.RefreshChangedTiles(manual: true);
        public void BuildGround(bool transfersOnly, bool reuseJumps) => session.Ground.Restart(transfersOnly, reuseJumps: reuseJumps);
        public bool RestoreFlight() => session.Territory.Reload(true);
        public void RestoreGround() => session.Ground.Restart(false, restore: true);
    }

    internal NavigationSession(IDalamudPluginInterface plugin, NavigationStorage storage)
    {
        try
        {
            Territory = shutdown.Own(new TerritoryNavigation(storage.MeshCache));
            Ground = shutdown.Own(new GroundMeshManager(storage.MeshCache, GroundMeshManager.EmbeddedSeeds));
            Territory.Ground = Ground;
            Generation = new(new ZoneBuilder(this));
            Follower = shutdown.Own(new RouteFollower(System.IO.Path.Combine(plugin.GetPluginConfigDirectory(), "jumptraces"), Territory));
            Movement = shutdown.Own(new MovementQueue(Territory, Follower));
            shutdown.Prepend(Movement.Stop);
            Travel = shutdown.Own(new TravelHost(plugin, new LocalNavigation(Territory, Follower, Movement), storage.Shared));
            Follower.OnInputStop += (position, input) =>
            {
                InterruptedThisFrame = true;
                Travel.RecordInputStop(position, input);
            };
        }
        catch (Exception error)
        {
            shutdown.Rollback(error);
            throw;
        }
    }

    internal bool HasWork => Travel.IsPathing || Movement.TaskInProgress || Follower.Waypoints.Count != 0 ||
        Territory.PathfindInProgress || Travel.Searching;

    internal void Update(IFramework framework)
    {
        NavigationStorage.UpdateCharacterSettings();
        RefreshTeleportList();
        Territory.RouteRunning = Travel.IsPathing || Movement.TaskInProgress || Follower.Waypoints.Count != 0;
        Territory.Update();
        if (!Territory.LayoutDeferred)
        {
            Ground.Update(Territory);
            Territory.AnnounceGround();
            Generation.Update();
        }
        InterruptedThisFrame = false;
        Follower.Update(framework);
        // A pending local repath must not re-enable steering after a takeover.
        if (InterruptedThisFrame) Movement.Stop();
        else Movement.Update();
        if (Travel.IsPathing && Travel.LatestReport is { } report && Svc.Objects.LocalPlayer is { } player)
        {
            var cursor = Follower.Cursor;
            var changed = report != lastReport || cursor.Source != lastPath;
            lastReport = report;
            lastPath = cursor.Source;
            report.Sample(Svc.ClientState.TerritoryType, Svc.ClientState.MapId, player.Position, player.Rotation,
                Svc.Condition[ConditionFlag.InFlight] ? "Flight" : Svc.Condition[ConditionFlag.Diving] ? "Dive" :
                Svc.Condition[ConditionFlag.Swimming] ? "Swim" :
                Svc.Condition[ConditionFlag.Mounted] ? "Mounted" : "Foot", cursor.Index,
                changed ? cursor.Source.Take(4096).Select(w => w.Position).ToArray() : null);
        }
        else { lastReport = null; lastPath = null; }
    }

    private (ulong Character, uint Territory) teleportListFor;

    private void RefreshTeleportList()
    {
        if (!Svc.ClientState.IsLoggedIn || Svc.Condition[ConditionFlag.BetweenAreas] || Svc.Condition[ConditionFlag.BetweenAreas51])
        {
            teleportListFor = default;
            return;
        }

        var character = Svc.PlayerState.ContentId;
        var territory = Svc.ClientState.TerritoryType;
        if (character == 0 || territory == 0 || teleportListFor == (character, territory)) return;
        if (RefreshTeleportListIfReady(territory)) teleportListFor = (character, territory);
    }

    internal static unsafe bool RefreshTeleportListIfReady(uint territory)
    {
        if (!Svc.ClientState.IsLoggedIn || Svc.Condition[ConditionFlag.BetweenAreas] || Svc.Condition[ConditionFlag.BetweenAreas51] ||
            TerritoryNavigation.InCutscene || !AddonHelper.IsScreenAndPlayerReady() || !ClientStructsRuntime.TryResolve())
            return false;

        var game = GameMain.Instance();
        if (game == null || game->CurrentTerritoryTypeId != territory || !ClientStructsRuntime.IsTeleportUnlocked())
            return false;

        var telepo = Telepo.Instance();
        if (telepo == null || telepo->ActiveTeleportRequest) return false;
        try
        {
            telepo->UpdateAetheryteList();
            Svc.Log.Debug("Refreshed teleport list for territory {Territory}: {Count} destinations", territory, telepo->TeleportList.Count);
        }
        catch (Exception ex)
        {
            Svc.Log.Warning(ex, "Teleport list refresh failed for territory {Territory}", territory);
        }
        return true;
    }

    private TravelReport? lastReport;
    private object? lastPath;


    internal void Stop()
    {
        Travel.StopActiveRoute();
        Movement.Stop();
    }

    public void Dispose() => shutdown.Dispose();
}
