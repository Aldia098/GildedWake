"""Rebuild only the quests used by TripleTriad.PreviousQuest and the covering unlock.
Run against a local PunishXIV/Questionable checkout, revision given in NOTICE.md.
The build itself needs neither this checkout nor a game installation.
"""
import json
import sys
from pathlib import Path

target = Path(__file__).resolve().parents[1] / "GildedWake/Quests"
ids = set(json.loads((target / "Ids.json").read_text(encoding="utf-8")))


def transform(step, sequence):
    kind = step["InteractionType"]
    result = {"Do": kind, "Zone": step.get("TerritoryId", sequence.get("TerritoryId"))}
    if not result["Zone"]:
        raise ValueError(step)
    for source, key in {
        "Position": "At", "DataId": "Object", "ItemId": "Item", "GroundTarget": "Ground",
        "PickUpQuestId": "SideQuest", "Emote": "Emote", "DialogueChoices": "Choices",
        "TargetTerritoryId": "Destination", "DelaySecondsAtStart": "Wait",
        "RequiredQuestAcceptedJob": "Jobs", "PointMenuChoices": "PointChoices",
    }.items():
        if source in step:
            result[key] = step[source]
    skip = step.get("SkipConditions", {}).get("StepIf", {})
    if "InTerritory" in skip:
        result["SkipZones"] = skip["InTerritory"]
    if "QuestsCompleted" in skip:
        result["SkipQuests"] = skip["QuestsCompleted"]
    if "Item" in skip:
        result["SkipWithItem"] = not skip["Item"]["NotInInventory"]
    if "CompletionQuestVariablesFlags" in step:
        mask = []
        for flag in step["CompletionQuestVariablesFlags"]:
            if isinstance(flag, dict):
                assert flag.get("Mode", "Bitwise") == "Bitwise"
                flag = flag.get("High", 0) * 16 + flag.get("Low", 0)
            mask.append(flag or 0)
        assert len(mask) == 6 and any(mask)
        result["Bits"] = mask
    return result


def convert(root):
    routes = {}
    for path in root.rglob("*.json"):
        key = path.stem.partition("_")[0]
        if not key.isdecimal() or int(key) not in ids:
            continue
        quest_id = int(key)
        raw = json.loads(path.read_text(encoding="utf-8-sig"))
        assert quest_id not in routes and not raw.get("Disabled")
        sequences = {}
        for seq in raw["QuestSequence"]:
            idx = seq["Sequence"]
            assert idx not in sequences
            items = [transform(item, seq) for item in seq.get("Steps", [])]
            if not items:
                # The two end points without overrides resolve to the issuer in the player's locale.
                items = [{"Do": {0: "AcceptQuest", 255: "CompleteQuest"}.get(idx, "WaitForManualProgress")}]
            sequences[idx] = items
        routes[quest_id] = {"Author": raw.get("Author"), "Source": path.relative_to(root).as_posix(), "Steps": sequences}

    # Additional CN quest waypoints from the local Quest / Level sheets. No shipped client files.
    for pvp in (2612, 2613):
        routes[pvp] = {"Author": "Aldia098", "Steps": {0: [{"Do": "AcceptQuest"}], 255: [{"Do": "CompleteQuest"}]}}
    routes[4088] = {"Author": "Aldia098", "Steps": {
        0: [{"Do": "AcceptQuest"}],
        1: [{"Do": "Interact", "Zone": 975, "Object": 1036657, "At": [697.971, 296.094, 678.711]}],
        2: [{"Do": "Combat", "Zone": 975, "Object": 2011555, "At": [175.921, 303.487, -233.356]}],
        3: [{"Do": "Interact", "Zone": 975, "Object": 2011614, "At": [175.930, 303.516, -233.335]}],
        4: [{"Do": "Interact", "Zone": 975, "Object": 1036746, "At": [681.330, 296.071, 636.072]}],
        5: [{"Do": "Interact", "Zone": 975, "Object": 1036746, "At": [681.330, 296.071, 636.072]}],
        6: [{"Do": "Interact", "Zone": 975, "Object": 1036747, "At": [677.926, 296.069, 636.388]}],
        7: [{"Do": "WaitForManualProgress"}],
        255: [{"Do": "CompleteQuest", "Zone": 915, "Object": 1032881, "At": [16.716, 0.037, -17.908]}]
    }}
    if routes.keys() != ids:
        raise ValueError(ids ^ routes.keys())
    return dict(sorted(routes.items()))


if __name__ == "__main__":
    result = convert(Path(sys.argv[1]) / "QuestPaths")
    with (target / "Routes.json").open("w", encoding="utf-8", newline="\n") as out:
        json.dump(result, out, indent=2, ensure_ascii=False)
        out.write("\n")
    print(f"{len(result)} routes")
