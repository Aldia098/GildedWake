// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using Dalamud.Game.ClientState.Conditions;
using Saucy.Cactpot;
using Saucy.Framework;
using Saucy.KeyboundBrawler;
using Saucy.Mahjong;

namespace Saucy;

// Manual entry owns only the current game, never an itinerary or the next match.
// The board players run directly so no queue, navigation or rank-reset code is started.
internal static partial class ArrivalSession
{
    private static readonly ArrivalLatch MahjongEntry = new(), LeapEntry = new(), RescueEntry = new();
    private static readonly ArrivalLatch CardsEntry = new(), KeysEntry = new();
    private static bool ownsMahjong, ownsLeap, ownsRescue, playingCards, playingKeys;
    private static ulong character;

    internal static bool Armed(string key) => ArrivalRules.Listener(key)
        ? C.EnabledModules.Contains(key) : C.PlayOnArrival.Contains(key);

    internal static bool Playing(string key) => key switch
    {
        ModuleNames.SliceIsRight => GateDirector.IsInGate(Module.GateType.SliceIsRight),
        ModuleNames.AnyWayTheWindBlows => GateDirector.IsInGate(Module.GateType.AnyWayTheWindBlows),
        ModuleNames.AirForceOne => Svc.ClientState.TerritoryType == 1335,
        ModuleNames.MiniCactpot => CactpotSessionActivity.IsMiniActive,
        ModuleNames.JumboCactpot => CactpotSessionActivity.IsJumboActive,
        ModuleNames.Mahjong => ownsMahjong && MahjongAutoPlay.Enabled,
        ModuleNames.KeyboundBrawler => playingKeys,
        ModuleNames.TripleTriad => playingCards,
        ArrivalRules.Leap => ownsLeap && LeapSession.Active,
        ArrivalRules.Rescue => ownsRescue && RescueSession.Active,
        _ => MachineName == key
    };

    internal static void Set(string key, bool on)
    {
        if (!ArrivalRules.Supports(key)) return;
        if (ArrivalRules.Listener(key)) C.SetModuleEnabled(key, on);
        else if (on) C.PlayOnArrival.Add(key);
        else
        {
            C.PlayOnArrival.Remove(key);
            Release(key);
        }
        C.Save();
    }

    internal static void DisarmAll()
    {
        Release();
        C.PlayOnArrival.Clear();
        foreach (var name in new[] { ModuleNames.SliceIsRight, ModuleNames.AnyWayTheWindBlows,
                     ModuleNames.AirForceOne, ModuleNames.MiniCactpot, ModuleNames.JumboCactpot })
            C.SetModuleEnabled(name, false);
    }

    // Do not stop a module another workflow has since acquired.
    internal static void Release(string? key = null)
    {
        if (key == null || key == MachineName) EndMachine();
        if (key == null || key == ModuleNames.Mahjong)
        {
            if (ownsMahjong && !MahjongSession.IsEnabled) MahjongAutoPlay.Enabled = false;
            ownsMahjong = false;
            MahjongEntry.Clear();
        }
        if (key == null || key == ModuleNames.KeyboundBrawler)
        {
            if (playingKeys && !C.IsModuleEnabled(ModuleNames.KeyboundBrawler)) KeyboundBrawlerAutomation.Reset();
            playingKeys = false;
            KeysEntry.Clear();
        }
        if (key == null || key == ModuleNames.TripleTriad)
        {
            playingCards = false;
            CardsEntry.Clear();
        }
        if (key == null || key == ArrivalRules.Leap)
        {
            if (ownsLeap && !LeapSession.OnTour) LeapSession.Stop();
            ownsLeap = false;
            LeapEntry.Clear();
        }
        if (key == null || key == ArrivalRules.Rescue)
        {
            if (ownsRescue && !RescueSession.OnTour) RescueSession.Stop();
            ownsRescue = false;
            RescueEntry.Clear();
        }
        if (key == null) character = 0;
    }

    private static bool OtherRun => ParkQuest.IsRunning || GoldSaucerGateRunner.IsRunning || RetainerBellTrip.IsActive ||
        AutoRetainerPause.IsBlocking || ChocoboRacing.ChocoboRacingSession.IsEnabled ||
        ChocoboBreeding.BreedingRun.IsRunning || ChocoboBreeding.StableErrand.IsRunning ||
        TriadRunSession.ModuleEnabled || TriadCardTour.IsRunning || TriadBattlehallCup.IsRunning ||
        TriadMapNavigation.IsNavigationActive || TriadSpareCards.IsRunning || TriadCupPrize.IsRunning ||
        MahjongSession.IsEnabled || C.IsModuleEnabled(ModuleNames.KeyboundBrawler) ||
        Verminion.VerminionRun.IsInMatch || Verminion.VerminionRun.IsStartingStage ||
        (LeapSession.Active && !ownsLeap) || (RescueSession.Active && !ownsRescue) ||
        HasNormalMachine();

    internal static void Tick()
    {
        if (C.PlayOnArrival.Count == 0) return;
        var id = Svc.ClientState.IsLoggedIn ? Svc.PlayerState.ContentId : 0UL;
        if (character != 0 && character != id) Release();
        if (id == 0) return;
        character = id;
        if (Svc.Condition[ConditionFlag.BetweenAreas] || Svc.Condition[ConditionFlag.BetweenAreas51] ||
            Svc.Objects.LocalPlayer == null)
        {
            EndMachine();
            return;
        }

        ownsLeap &= LeapSession.Active && !LeapSession.OnTour;
        ownsRescue &= RescueSession.Active && !RescueSession.OnTour;
        bool busy = OtherRun;
        // Only react once per actual entry, even when a run is stopped while still on the course.
        bool leap = Armed(ArrivalRules.Leap);
        bool inCourse = leap && LeapSession.InCourse;
        if (LeapEntry.Take(inCourse, leap, busy || LeapSession.Active || RescueSession.Active,
                inCourse && (LeapSession.Active || LeapSession.CanStartHere)))
            ownsLeap = LeapSession.StartHere();

        bool rescue = Armed(ArrivalRules.Rescue);
        var live = rescue ? RescueWorld.Read() : default;
        bool onCourse = live is { Site: not null, Joined: true, Finished: false } &&
            (ownsRescue || live.Site.NearCourse(Svc.Objects.LocalPlayer.Position));
        if (RescueEntry.Take(onCourse, rescue, busy || LeapSession.Active || RescueSession.Active))
            ownsRescue = RescueSession.StartHere();

        busy |= LeapSession.Active || RescueSession.Active;
        bool mahjong = Armed(ModuleNames.Mahjong);
        bool seated = mahjong && MahjongSession.IsInMatch;
        if (MahjongEntry.Take(seated, mahjong, busy) && MahjongGame.EnsureFunctions())
        {
            MahjongAutoPlay.Enabled = true;
            ownsMahjong = true;
        }
        if (ownsMahjong && (!seated || busy || !MahjongAutoPlay.Enabled))
        {
            if (!MahjongSession.IsEnabled) MahjongAutoPlay.Enabled = false;
            ownsMahjong = false;
        }
        busy |= seated;
        bool keys = Armed(ModuleNames.KeyboundBrawler);
        bool brawler = keys && KeyboundBrawlerAutomation.IsInActiveMinigame;
        if (KeysEntry.Take(brawler, keys, busy)) playingKeys = true;
        if (playingKeys && (busy || !brawler))
        {
            if (!C.IsModuleEnabled(ModuleNames.KeyboundBrawler)) KeyboundBrawlerAutomation.Reset();
            playingKeys = false;
        }
        if (playingKeys) KeyboundBrawlerAutomation.OnUpdate(allowQueue: false);

        // Manual challenge and deck selection belong to the user. Only the live board is ours.
        bool cards = Armed(ModuleNames.TripleTriad);
        bool board = cards && TriadUiState.IsBoardVisible();
        if (CardsEntry.Take(board, cards, busy || playingKeys)) playingCards = true;
        if (playingCards)
        {
            // Tick with the board closed once to discard the previous move snapshot.
            if (!busy && !playingKeys) TriadBoardAutomation.Tick();
            playingCards = board && !busy && !playingKeys;
        }

        if (busy || playingKeys || board) EndMachine();
        else CheckMachine();
    }
}
