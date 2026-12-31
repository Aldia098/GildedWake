using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.GameHelpers;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Common.Math;
using Saucy.Framework;
using Vec2 = System.Numerics.Vector2;
using BattleChara = FFXIVClientStructs.FFXIV.Client.Game.Character.BattleChara;
using EventObject = FFXIVClientStructs.FFXIV.Client.Game.Object.EventObject;
using System;
using System.Collections.Generic;
using ObjectKind = Dalamud.Game.ClientState.Objects.Enums.ObjectKind;
namespace Saucy.OtherGames;

public unsafe class SliceIsRight : Module
{
    public override string InternalName => ModuleNames.SliceIsRight;
    private const float MaxDistance = 30f;

    private const uint GimmickSingleRect = 2010777;
    private const uint GimmickDoubleRect = 2010778;
    private const uint GimmickCircle = 2010779;

    private static uint colourBlue;
    private static uint colourGreen;
    private static uint colourRed;
    private static bool coloursInitialized;
    private static readonly Dictionary<ulong, SliceMarker> Markers = [];
    private static readonly HashSet<ulong> Seen = [];
    private static readonly List<SliceHazard> Hazards = [];
    private static bool movementFailed;
    private static readonly List<ulong> DespawnedIds = [];
    public override string Name => "Slice is Right";

    private static float HalfPi => MathF.PI / 2;

    public override void Enable()
    {
        Svc.Framework.Update += OnUpdate;
        Svc.PluginInterface.UiBuilder.Draw += Draw;
    }

    public override void Disable()
    {
        Svc.Framework.Update -= OnUpdate;
        Svc.PluginInterface.UiBuilder.Draw -= Draw;
        ClearTrackedObjects();
        movementFailed = false;
        SliceAvoidance.Reset();
    }

    private void OnUpdate(IFramework _)
    {
        if (!IsInGate(GateType.SliceIsRight))
        {
            ClearTrackedObjects();
            SliceAvoidance.Reset();
            movementFailed = false;
            return;
        }

        try
        {
            ObserveObjects(Environment.TickCount64);
            if (!GoldSaucerGateRunner.DodgeSlices) SliceAvoidance.Reset();
            else if (!movementFailed) SliceAvoidance.Tick(Hazards);
        }
        catch (Exception ex)
        {
            SliceAvoidance.Stop();
            if (movementFailed) return;
            movementFailed = true;
            Svc.Log.Error(ex, "[夜航] 快刀斩魔自动避让暂停。");
            Svc.Chat.PrintError("金碟夜航　快刀斩魔移动异常，请手动避让。");
        }
    }

    private static void ObserveObjects(long now)
    {
        Seen.Clear();
        Hazards.Clear();
        foreach (var obj in Svc.Objects)
        {
            if (!obj.IsValid() || obj.Address == 0 || !(Player.DistanceTo(obj) <= MaxDistance)) continue;
            var at = new Vec2(obj.Position.X, obj.Position.Z);
            if (obj.BaseId == 0x25AC && obj.ObjectKind == ObjectKind.BattleNpc)
            {
                var cast = ((BattleChara*)obj.Address)->GetCastInfo();
                if (cast == null || !cast->IsCasting) continue;
                if (cast->ActionId is 18335 or 18336)
                {
                    var destination = new Vec2(cast->TargetLocation.X, cast->TargetLocation.Z);
                    if (Vec2.DistanceSquared(destination, at) <= 35 * 35)
                        Hazards.Add(SliceHazard.Charge(at, destination));
                }
                else if (cast->ActionId == 18337)
                    Hazards.Add(SliceHazard.Cone(at, obj.Rotation));
                continue;
            }
            if (!TryGetSliceHelperType(obj, out var type)) continue;
            var id = obj.GameObjectId;
            Seen.Add(id);
            var state = obj.ObjectKind == ObjectKind.EventObj ? ((EventObject*)obj.Address)->SharedTimelineState : (ushort)0;
            if (!Markers.TryGetValue(id, out var marker)) marker = SliceMarker.Start(now);
            marker = Markers[id] = marker.Observe(state, now);
            if (marker.Spawning(now)) Hazards.Add(SliceHazard.Circle(at, 3f));
            if (marker.Falling(now))
                Hazards.Add(type == GimmickCircle ? SliceHazard.Circle(at, 11f)
                    : SliceHazard.Bamboo(at, obj.Rotation, type == GimmickDoubleRect));
        }
        DespawnedIds.Clear();
        foreach (var id in Markers.Keys)
            if (!Seen.Contains(id)) DespawnedIds.Add(id);
        foreach (var id in DespawnedIds) Markers.Remove(id);
    }

    public void Draw()
    {
        if (!IsInGate(GateType.SliceIsRight))
        {
            ClearTrackedObjects();
            return;
        }

        EnsureColours();

        using var overlay = new ImGuiLayout.FullscreenOverlayScope("slice", (ImGuiWindowFlags)787337);
        if (!overlay.Success)
        {
            return;
        }

        var drawList = ImGui.GetWindowDrawList();
        foreach (var gameObject in Svc.Objects)
        {
            if (!(Player.DistanceTo(gameObject) <= MaxDistance))
            {
                continue;
            }

            if (TryGetSliceHelperType(gameObject, out var helperType))
            {
                RenderObject(drawList, gameObject, helperType);
            }
        }
    }

    private static bool TryGetSliceHelperType(IGameObject gameObject, out uint helperType)
    {
        helperType = 0;
        if (!gameObject.IsValid())
        {
            return false;
        }

        if (gameObject.BaseId is >= GimmickSingleRect and <= GimmickCircle)
        {
            helperType = gameObject.BaseId;
            return true;
        }

        if (gameObject.ObjectKind == ObjectKind.EventObj &&
            ((GameObject*)gameObject.Address)->GimmickId is var gimmickId and >= GimmickSingleRect and <= GimmickCircle)
        {
            helperType = gimmickId;
            return true;
        }

        return false;
    }

    private static void RenderObject(ImDrawListPtr drawList, IGameObject gameObject, uint helperType)
    {
        if (!Markers.TryGetValue(gameObject.GameObjectId, out var marker)) return;
        var now = Environment.TickCount64;
        if (marker.Spawning(now)) DrawFilledCircleWorld(drawList, gameObject, 3f, colourRed);
        if (!marker.Falling(now)) return;
        switch (helperType)
        {
            case GimmickSingleRect:
                DrawRectWorld(drawList, gameObject, gameObject.Rotation + HalfPi, 28f, 5f, colourBlue);
                break;
            case GimmickDoubleRect:
                DrawRectWorld(drawList, gameObject, gameObject.Rotation + HalfPi, 28f, 5f, colourGreen);
                DrawRectWorld(drawList, gameObject, gameObject.Rotation - HalfPi, 28f, 5f, colourGreen);
                break;
            case GimmickCircle:
                DrawFilledCircleWorld(drawList, gameObject, 11f, colourRed);
                break;
        }
    }

    private static void ClearTrackedObjects()
    {
        Markers.Clear();
        Seen.Clear();
        Hazards.Clear();
    }

    private static void EnsureColours()
    {
        if (coloursInitialized)
        {
            return;
        }

        colourBlue = ImGui.GetColorU32(ImGui.ColorConvertFloat4ToU32(new Vector4(0.0f, 0.0f, 1f, 0.15f)));
        colourGreen = ImGui.GetColorU32(ImGui.ColorConvertFloat4ToU32(new Vector4(0.0f, 1f, 0.0f, 0.15f)));
        colourRed = ImGui.GetColorU32(ImGui.ColorConvertFloat4ToU32(new Vector4(1f, 0.0f, 0.0f, 0.4f)));
        coloursInitialized = true;
    }

    private static void DrawRectWorld(ImDrawListPtr drawList, IGameObject gameObject, float rotation, float length, float width, uint colour)
    {
        var position = gameObject.Position;
        var io = ImGui.GetIO();
        var vector21 = io.DisplaySize;
        var vector31 = new Vector3(position.X + width / 2f * (float)Math.Sin(HalfPi + rotation), position.Y, position.Z + width / 2f * (float)Math.Cos(HalfPi + rotation));
        var vector32 = new Vector3(position.X + width / 2f * (float)Math.Sin(rotation - HalfPi), position.Y, position.Z + width / 2f * (float)Math.Cos(rotation - HalfPi));
        var vector33 = new Vector3(position.X, position.Y, position.Z);
        const int num1 = 20;
        var num2 = length / num1;
        for (var index = 1; index <= num1; ++index)
        {
            var vector34 = new Vector3(vector31.X + num2 * (float)Math.Sin(rotation), vector31.Y, vector31.Z + num2 * (float)Math.Cos(rotation));
            var vector35 = new Vector3(vector32.X + num2 * (float)Math.Sin(rotation), vector32.Y, vector32.Z + num2 * (float)Math.Cos(rotation));
            var vector36 = new Vector3(vector33.X + num2 * (float)Math.Sin(rotation), vector33.Y, vector33.Z + num2 * (float)Math.Cos(rotation));
            var flag = false;
            var vector3Array = new[]
            {
                vector35, vector36, vector34, vector31, vector33, vector32
            };
            foreach (var vector37 in vector3Array)
            {
                flag |= Svc.GameGui.WorldToScreen(vector37, out var vector22);
                if (vector22.X > 0.0 & (double)vector22.X < vector21.X || vector22.Y > 0.0 & (double)vector22.Y < vector21.Y)
                {
                    drawList.PathLineTo(vector22);
                }
            }

            if (flag)
            {
                drawList.PathFillConvex(colour);
            }
            else
            {
                drawList.PathClear();
            }

            vector31 = vector34;
            vector32 = vector35;
            vector33 = vector36;
        }
    }

    private static void DrawFilledCircleWorld(ImDrawListPtr drawList, IGameObject gameObject, float radius, uint colour)
    {
        var position = gameObject.Position;
        const int num = 100;
        var flag = false;
        for (var index = 0; index <= 2 * num; ++index)
        {
            flag |= Svc.GameGui.WorldToScreen(new Vector3(position.X + radius * (float)Math.Sin(Math.PI / num * index), position.Y, position.Z + radius * (float)Math.Cos(Math.PI / num * index)), out var vector2);
            drawList.PathLineTo(vector2);
        }

        if (flag)
        {
            drawList.PathFillConvex(colour);
        }
        else
        {
            drawList.PathClear();
        }
    }
}
