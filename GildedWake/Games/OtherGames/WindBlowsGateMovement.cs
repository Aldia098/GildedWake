// SPDX-License-Identifier: AGPL-3.0-or-later
using Dalamud.Game.ClientState.Conditions;
using Saucy.IPC;
using System;
using System.Numerics;
using Movement = SirenBox.LeapOfFaith.Movement;

namespace Saucy.OtherGames;

internal static class WindBlowsGateMovement
{
    internal const float CloseRange = 0.25f;
    private const float StageHeightTolerance = 0.5f;
    private static Movement? drive;
    private static bool yielded;

    // The GATE has already placed the player on the platform. Do not start a world route
    // or wait for a mesh here. A straight segment stays on the circular platform.
    public static void MoveTo(Vector3 destination)
    {
        if (yielded) return;
        try
        {
            if (drive?.UserInput == true)
            {
                Stop();
                Svc.Chat.Print("金碟夜航　已手动接管喷风，本场只显示安全点。");
                return;
            }
            var player = Svc.Objects.LocalPlayer;
            if (player == null || player.IsDead || MappingTheRealm.IsPathing() ||
                Svc.Condition[ConditionFlag.BetweenAreas] || Svc.Condition[ConditionFlag.BetweenAreas51] ||
                Svc.Condition[ConditionFlag.OccupiedInCutSceneEvent] || Svc.Condition[ConditionFlag.WatchingCutscene])
            {
                Release();
                return;
            }
            var offset = destination - player.Position;
            var delta = new Vector2(offset.X, offset.Z);
            if (!(MathF.Abs(offset.Y) <= StageHeightTolerance && delta.LengthSquared() is > CloseRange * CloseRange and < 29 * 29))
            {
                Release();
                return;
            }
            drive ??= new Movement();
            drive.Drive(delta);
        }
        catch (Exception ex)
        {
            Stop();
            Svc.Log.Error(ex, "[夜航] 喷风自动走位暂停。");
            Svc.Chat.PrintError("金碟夜航　喷风移动异常，请手动前往安全点。");
        }
    }

    internal static void Release() => drive?.Release();

    public static void Stop()
    {
        yielded = true;
        var old = drive;
        drive = null;
        try { old?.Release(); }
        finally { old?.Dispose(); }
    }

    internal static void Reset()
    {
        if (drive != null) Stop();
        yielded = false;
    }
}
