// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using Saucy.Framework;
using SirenBox.LeapOfFaith;
using Flags = FFXIVClientStructs.FFXIV.Client.Game.GoldSaucer.GFateDirectorFlag;
using SheetAction = Lumina.Excel.Sheets.Action;

namespace Saucy;

// All game reads stay on the framework thread. There are no live pointers in the planner.
internal static unsafe class RescueWorld
{
    internal static RescueEvent Read()
    {
        if (!GateDirector.InSaucer || !GateDirector.TryGetDirector(out var director) ||
            (Module.GateType)director->GateType != Module.GateType.Cliffhanger) return default;
        var site = RescueSite.Identify((byte)director->GatePositionType, director->MapMarkerLevelId);
        return new(site, director->EndTimestamp, director->Flags.HasFlag(Flags.IsJoined),
            director->Flags.HasFlag(Flags.IsFinished));
    }

    internal static IGameObject? Find(RescueSite site, bool chick)
    {
        foreach (var obj in Svc.Objects)
            if (obj.ObjectKind == ObjectKind.EventNpc && obj.IsTargetable &&
                site.ExpectedNpc(chick, obj.BaseId, obj.Position))
                return obj;
        return null;
    }
}

internal sealed unsafe class RescueHazards
{
    private long nextScan;
    private readonly List<RescueBlast> blasts = [];

    internal bool Wait(RescueSite site, Runner runner, Vector3 pos, bool jumping, long tick)
    {
        if (jumping || runner.CommittedJump) return false;
        if (tick >= nextScan)
        {
            nextScan = tick + 90;
            Scan(site);
        }

        foreach (var b in blasts)
            if (b.Covers(pos)) return false;
        foreach (var b in blasts)
        {
            if (runner.WalkTarget is { } walk && b.Blocks(pos, walk, false, false)) return true;
            if (runner.JumpTarget is { } jump && b.Blocks(pos, jump, true, false)) return true;
        }
        return false;
    }

    private void Scan(RescueSite site)
    {
        blasts.Clear();
        foreach (var obj in Svc.Objects)
        {
            if (obj.ObjectKind is not (ObjectKind.BattleNpc or ObjectKind.EventObj or ObjectKind.EventNpc)) continue;
            var pos = obj.Position;
            if (Vector3.DistanceSquared(pos, site.Summit) > 38 * 38) continue;
            // Use the cast's reported point when available. Some area effects are instead
            // short lived objects whose names describe the charge, with no cast bar.
            if (obj is IBattleChara { IsCasting: true } caster && obj.ObjectKind == ObjectKind.BattleNpc)
            {
                var cast = ((BattleChara*)obj.Address)->GetCastInfo();
                if (cast != null && cast->IsCasting &&
                    Svc.Data.GetExcelSheet<SheetAction>().GetRowOrDefault(cast->ActionId) is { } action &&
                    (caster.NameId == 3099 || Explosive(action.Name.ToString())))
                {
                    var p = cast->TargetLocation;
                    Vector3 target = new(p.X, p.Y, p.Z);
                    if (!site.NearCourse(target) && action.CastType == 2) target = pos;
                    if (site.NearCourse(target))
                        blasts.Add(new(target, (action.EffectRange is > 0 and < 10 ? action.EffectRange : 3) + .45f));
                    continue;
                }
            }
            if (site.NearCourse(pos) && Explosive(obj.Name.TextValue)) blasts.Add(new(pos, 3.45f));
        }
    }

    internal static bool Explosive(string text) =>
        text.Contains("炸弹") || text.Contains("爆弹") || text.Contains("爆弾") ||
        text.Contains("炸彈") || text.Contains("爆彈") || text.Contains("bomb", StringComparison.OrdinalIgnoreCase);
}
