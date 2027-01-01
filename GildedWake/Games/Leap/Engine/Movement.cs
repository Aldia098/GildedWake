// SPDX-License-Identifier: AGPL-3.0-or-later
// Adapted 2026-12-31 from SirenBox v0.2.1.2 by Siren. See ../NOTICE.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Numerics;
using Dalamud.Hooking;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using GameObject = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;

namespace SirenBox.LeapOfFaith;

/// <summary>接管角色的行走输入，只影响方向；速度、重力和碰撞仍由游戏自己计算。</summary>
public sealed unsafe class Movement : IDisposable
{
    private const uint JumpGeneralAction = 2;
    private const uint SprintGeneralAction = 4;

    private delegate void WalkInputDelegate(void* self, float* left, float* forward, float* turnLeft, byte* backwardOrStrafe, byte* a6, byte additive);

    private delegate bool InputEnabledDelegate(void* self);

    private readonly Hook<WalkInputDelegate> hook;
    private readonly InputEnabledDelegate inputEnabled1;
    private readonly InputEnabledDelegate inputEnabled2;
    private Vector2? direction;

    public Movement()
    {
        inputEnabled1 = Function("E8 ?? ?? ?? ?? 84 C0 75 10 38 43 3C");
        inputEnabled2 = Function("E8 ?? ?? ?? ?? 84 C0 75 03 88 47 3F");
        hook = Svc.Hook.HookFromSignature<WalkInputDelegate>("E8 ?? ?? ?? ?? 80 7B 3E 00 48 8D 3D", Detour);
    }

    /// <summary>玩家自己按了方向键（只在接管期间检测）。</summary>
    public bool UserInput { get; private set; }

    internal void ResetUserInput() => UserInput = false;

    /// <summary>世界坐标下的前进方向 (X, Z)；null 表示站住，不调用 <see cref="Release"/> 前玩家的输入不生效。</summary>
    public void Drive(Vector2? worldDirection)
    {
        direction = worldDirection is { } value && value.LengthSquared() > 1e-6f ? Vector2.Normalize(value) : null;
        if (!hook.IsEnabled)
        {
            UserInput = false;
            hook.Enable();
        }
    }

    /// <summary>把控制权还给玩家。</summary>
    public void Release()
    {
        direction = null;
        if (hook.IsEnabled)
            hook.Disable();
    }

    /// <summary>切换「走路」模式（和游戏里的走/跑切换键相同）；用来跳很短的距离。</summary>
    public static bool Walking
    {
        get => Control.Instance()->IsWalking;
        set => Control.Instance()->IsWalking = value;
    }

    /// <summary>按一次跳跃。</summary>
    public static bool Jump() => ActionManager.Instance()->UseAction(ActionType.GeneralAction, JumpGeneralAction);

    /// <summary>按一次冲刺。</summary>
    public static bool Sprint() => ActionManager.Instance()->UseAction(ActionType.GeneralAction, SprintGeneralAction);

    public void Dispose() => hook.Dispose();

    private static InputEnabledDelegate Function(string signature) =>
        System.Runtime.InteropServices.Marshal.GetDelegateForFunctionPointer<InputEnabledDelegate>(Svc.SigScanner.ScanText(signature));

    private void Detour(void* self, float* left, float* forward, float* turnLeft, byte* backwardOrStrafe, byte* a6, byte additive)
    {
        hook.Original(self, left, forward, turnLeft, backwardOrStrafe, a6, additive);
        if (additive != 0 || !inputEnabled1(self) || !inputEnabled2(self))
            return;

        if (!float.IsFinite(*left) || !float.IsFinite(*forward)) return;
        if (UserInput || MathF.Abs(*left) > .001f || MathF.Abs(*forward) > .001f)
        {
            UserInput = true;
            return;
        }

        *left = 0;
        *forward = 0;
        if (direction is not { } wanted)
            return;

        var angle = MathF.Atan2(wanted.X, wanted.Y);
        if (Svc.GameConfig.UiControl.TryGetUInt("MoveMode", out var mode) && mode == 1)
        {
            // 传统模式：输入相对于镜头。
            var camera = CameraManager.Instance()->GetActiveCamera();
            if (camera == null) return;
            var relative = angle - (camera->DirH + MathF.PI);
            *left = MathF.Sin(relative);
            *forward = MathF.Cos(relative);
            return;
        }

        // 标准模式：输入相对于角色朝向，侧移和后退会变慢，所以先转身再前进。
        if (Svc.Objects.LocalPlayer is { } player)
            ((GameObject*)player.Address)->SetRotation(angle);

        *forward = 1;
    }
}
