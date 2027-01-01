// SPDX-License-Identifier: AGPL-3.0-or-later
using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using Saucy.Framework;
using Flags = FFXIVClientStructs.FFXIV.Client.Game.GoldSaucer.GFateDirectorFlag;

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

    // Only the single-use bomb NPC belongs to this event. Its ground action
    // is instant, and the client can keep displaying the spent actor for seconds.
    internal static void ReadBombs(RescueSite site, List<RescueBomb> samples)
    {
        foreach (var obj in Svc.Objects)
        {
            if (obj.ObjectKind != ObjectKind.BattleNpc || obj.BaseId != RescueBomb.BaseId ||
                obj is not IBattleChara bomb || !site.NearCourse(bomb.Position)) continue;
            samples.Add(new(bomb.EntityId, bomb.Position, bomb.NameId, bomb.CurrentHp, bomb.MaxHp, bomb.IsDead));
        }
    }
}
