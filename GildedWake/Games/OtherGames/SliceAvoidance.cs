// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Conditions;
using Saucy.IPC;
using Movement = SirenBox.LeapOfFaith.Movement;

namespace Saucy.OtherGames;

internal static class SliceAvoidance
{
    private static Movement? drive;
    private static Vector2? target;
    private static long checkAt;
    private static bool yielded;

    internal static void Tick(IReadOnlyList<SliceHazard> hazards)
    {
        if (yielded) return;
        if (drive?.UserInput == true)
        {
            Stop();
            Svc.Chat.Print("金碟夜航　已手动接管快刀斩魔，本场只显示范围。");
            return;
        }
        var player = Svc.Objects.LocalPlayer;
        if (player == null || player.IsDead || MappingTheRealm.IsPathing() || hazards.Count == 0 ||
            Svc.Condition[ConditionFlag.BetweenAreas] || Svc.Condition[ConditionFlag.BetweenAreas51] ||
            Svc.Condition[ConditionFlag.OccupiedInCutSceneEvent] || Svc.Condition[ConditionFlag.WatchingCutscene])
        {
            Release();
            return;
        }
        var here = new Vector2(player.Position.X, player.Position.Z);
        if (Vector2.DistanceSquared(here, SlicePlanner.Center) > SlicePlanner.StageRadius * SlicePlanner.StageRadius)
        {
            Release();
            return;
        }

        var now = Environment.TickCount64;
        if (now >= checkAt)
        {
            target = SlicePlanner.Pick(here, hazards, target);
            checkAt = now + 80;
        }
        if (target is not { } to || Vector2.DistanceSquared(here, to) <= 0.09f)
        {
            drive?.Release();
            target = null;
            return;
        }
        // Only borrow movement while a dodge is in progress. Never walk the navigation mesh over a stage edge.
        drive ??= new Movement();
        drive.Drive(to - here);
    }

    private static void Release()
    {
        target = null;
        checkAt = 0;
        drive?.Release();
    }

    internal static void Stop()
    {
        yielded = true;
        try { Release(); }
        finally
        {
            var old = drive;
            drive = null;
            old?.Dispose();
        }
    }

    internal static void Reset()
    {
        if (drive != null) Stop();
        yielded = false;
    }
}
