"""List the collectibles the guide can send the player to, from the installed game's rooms.

Usage: py tools/build_collectibles.py SAVED_OBJECTS_JSON PICKUPS_JSON
(from tools/dump_saved_objects.py and tools/dump_pickups.py)

Writes data/collectibles.json. Mask shards, silk spool fragments and tools lying in the world
are objects the game saves on its own, so the guide can tell which ones are taken. What has no
object of its own (shop goods, quest rewards, crests) is not listed. The dumps describe the
game: do not commit them.
"""
import json
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parents[1]

SHARD = re.compile(r"^Heart Piece( \(\d+\))?$")


def room_of(bundle, scenes):
    # Added scenes such as bone_01_boss save under their room's name.
    name = bundle.lower()
    while name not in scenes and "_" in name:
        name = name.rsplit("_", 1)[0]
    if name not in scenes:
        raise ValueError(f"the map has no room for {bundle}")
    return scenes[name]


def area_of(nodes, row):
    """The area that holds the object, else the nearest one, else the room's first."""
    measured = [n for n in nodes if None not in (n["x"], n["y"], n["w"], n["h"])]
    for n in measured:
        if abs(row["x"] - n["x"]) <= n["w"] / 2 and abs(row["y"] - n["y"]) <= n["h"] / 2:
            return n
    if not measured:
        return nodes[0]
    return min(measured, key=lambda n: (row["x"] - n["x"]) ** 2 + (row["y"] - n["y"]) ** 2)


def known_place(graph, scene):
    """Where the map already puts a mask shard of this room, when it puts exactly one."""
    nodes = {n["id"]: n for n in graph["nodes"]}
    places = {e["node"] for e in graph.get("events", [])
              if e["kind"] == "collectible" and re.search(r"mask", e["label"], re.I)
              and not re.search(r"remask", e["label"], re.I) and nodes[e["node"]]["scene"] == scene}
    return places.pop() if len(places) == 1 else None


def masks(graph, rows):
    scenes = {n["scene"].lower(): n["scene"] for n in graph["nodes"]}
    found = []
    shards = [row for row in rows if row["type"] == "PersistentBoolItem" and SHARD.match(row["name"])]
    alone = {}
    for row in shards:
        scene = room_of(row["bundle"], scenes)
        alone[scene] = alone.get(scene, 0) + 1
    for row in shards:
        scene = room_of(row["bundle"], scenes)
        nodes = [n for n in graph["nodes"] if n["scene"] == scene]
        suffix = row["name"][len("Heart Piece"):]
        # With two shards in a room the map's place could belong to either.
        place = known_place(graph, scene) if alone[scene] == 1 else None
        found.append({"id": f"mask:{scene}{suffix}", "scene": scene, "node": place or area_of(nodes, row)["id"],
                      "x": round(row["x"], 2), "y": round(row["y"], 2), "saved": [[scene, row["name"]]]})
    return sorted(found, key=lambda item: item["id"])


def spools(graph, rows, skipped=None):
    """Silk spool fragments: objects the game saves on their own, named "Silk Spool"."""
    scenes = {n["scene"].lower(): n["scene"] for n in graph["nodes"]}
    found = []
    for row in rows:
        if row["type"] != "PersistentBoolItem" or not re.match(r"^Silk Spool( \(\d+\))?$", row["name"]):
            continue
        scene = room_or_skip(row["bundle"], scenes, skipped)
        if scene is None:
            continue
        nodes = [n for n in graph["nodes"] if n["scene"] == scene]
        found.append({"id": f"spool:{scene}{row['name'][len('Silk Spool'):]}", "scene": scene,
                      "node": area_of(nodes, row)["id"], "x": round(row["x"], 2), "y": round(row["y"], 2),
                      "saved": [[scene, row["name"]]]})
    return sorted(found, key=lambda item: item["id"])


def room_or_skip(bundle, scenes, skipped):
    try:
        return room_of(bundle, scenes)
    except ValueError:
        if skipped is not None and bundle not in skipped:
            skipped.append(bundle)
        return None


def tools(graph, pickups, skipped=None):
    """Tools lying in the world: one entry for each tool of a room.

    The game keeps tools in a list of its own, by name, so what a pickup gives is all
    that is needed: the save says whether the tool is owned, however it was got.
    """
    scenes = {n["scene"].lower(): n["scene"] for n in graph["nodes"]}
    groups = {}
    for pick in pickups:
        if pick["kind"].startswith("ToolItem"):
            groups.setdefault((pick["bundle"], pick["item"]), []).append(pick)

    found = []
    for (bundle, item), group in groups.items():
        scene = room_or_skip(bundle, scenes, skipped)
        if scene is None:
            continue
        nodes = [n for n in graph["nodes"] if n["scene"] == scene]
        found.append({"id": f"tool:{scene}:{item}", "scene": scene, "item": item,
                      "node": area_of(nodes, group[0])["id"], "x": round(group[0]["x"], 2),
                      "y": round(group[0]["y"], 2), "saved": [["@tool", item]]})
    return sorted(found, key=lambda entry: entry["id"])


# What the save remembers by a yes/no flag of its own, with the place the map gives for it.
# Only what has a reliable place is here: a shop or room the map names, or a flag that names its room.
BOUGHT = {
    "masks": [("mask:shop:Pebb", "PurchasedBonebottomHeartPiece", "bone-bottom/bone-bottom-town#ground-level")],
    "spools": [
        ("spool:shop:Grindle", "purchasedGrindleSpoolPiece", "blasted-steps/blasted-steps-grindle#upper-half"),
        ("spool:shop:Frey", "PurchasedBelltownSpoolSegment", "bellhart/belltown#lower-area"),
        ("spool:shop:Jubilana", "MerchantEnclaveSpoolPiece", "choral-chambers/songclave#base"),
        # The caravan leader hands it over the first time they talk there.
        ("spool:gift:FleaCaravan", "MetCaravanTroupeLeaderJudge", "blasted-steps/last-judge-arena#room"),
        # Not tookGreymoor17Spool: the save has the flag, but Greymoor_17 holds no spool fragment.
    ],
}


# Rewards the save remembers only as a finished quest, by the quest's own name.
# The race is agreed on by several guides and the owner's save (race accepted, not finished,
# two shards short); the map names the room where it is run.
QUEST_REWARDS = {
    "masks": [("mask:race:Sprintmaster", "Sprintmaster Race", "far-fields/sprintmaster-cave#the-race")],
    "spools": [("spool:gift:Sherma", "Save Sherma", "whiteward/whiteward-sherma-gauntlet#room")],
}

# When the game starts to offer it, read from its shop lists, rooms and code. Until then the
# guide does not send the player there.
OFFERED = {
    "spool:shop:Frey": [["@quest", "Save Courier Short"]],
    "spool:shop:Jubilana": [["@quest", "Save City Merchant Bridge"]],
    "spool:gift:FleaCaravan": [["@flag", "CaravanTroupeLocation>=2"]],  # CoralJudge
    "spool:gift:Sherma": [["@flag", "shermaQuestActive"]],
}


def bought(graph):
    nodes = {n["id"]: n for n in graph["nodes"]}
    found = {}
    for source, table in (("@flag", BOUGHT), ("@quest", QUEST_REWARDS)):
        for kind, entries in table.items():
            found.setdefault(kind, []).extend(
                {"id": id_, "scene": nodes[node]["scene"], "node": node, "saved": [[source, name]],
                 **({"needs": OFFERED[id_]} if id_ in OFFERED else {})}
                for id_, name, node in entries)
    return found


def main(dump_path, pickups_path):
    graph = json.loads((ROOT / "data" / "graph.json").read_text(encoding="utf-8"))
    rows = json.loads(pathlib.Path(dump_path).read_text(encoding="utf-8"))
    pickups = json.loads(pathlib.Path(pickups_path).read_text(encoding="utf-8"))
    skipped = []
    extra = bought(graph)
    data = {"masks": sorted(masks(graph, rows) + extra["masks"], key=lambda item: item["id"]),
            "spools": sorted(spools(graph, rows, skipped) + extra["spools"], key=lambda item: item["id"]),
            "tools": tools(graph, pickups, skipped)}
    output = ROOT / "data" / "collectibles.json"
    output.write_text(json.dumps(data, indent=1, sort_keys=True) + "\n", encoding="utf-8")
    print(", ".join(f"{len(items)} {kind}" for kind, items in data.items()), "| rooms not on the map:", skipped)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
