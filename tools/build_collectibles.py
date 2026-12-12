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


def tools(graph, pickups, rows, skipped=None):
    """Tools lying in the world: what each pickup gives, one entry for each tool of a room.

    A pickup is remembered by its name in its room. When that name is shared with anything
    else, or with a pickup of another tool, the save cannot tell them apart: left out.
    """
    scenes = {n["scene"].lower(): n["scene"] for n in graph["nodes"]}
    named = {}
    for row in rows:
        if row["type"] == "PersistentBoolItem":
            named[row["bundle"], row["name"]] = named.get((row["bundle"], row["name"]), 0) + 1
    gives = {}
    for pick in pickups:
        gives.setdefault((pick["bundle"], pick["name"]), set()).add(pick["item"])
    wanted = [p for p in pickups if p["kind"].startswith("ToolItem")]
    groups = {}
    for pick in wanted:
        groups.setdefault((pick["bundle"], pick["item"]), []).append(pick)

    found = []
    for (bundle, item), group in groups.items():
        keys = sorted({pick["name"] for pick in group})
        total = {name: sum(1 for p in pickups if p["bundle"] == bundle and p["name"] == name) for name in keys}
        if any(len(gives[bundle, name]) > 1 or named.get((bundle, name), 0) > total[name] for name in keys):
            continue
        scene = room_or_skip(bundle, scenes, skipped)
        if scene is None:
            continue
        nodes = [n for n in graph["nodes"] if n["scene"] == scene]
        found.append({"id": f"tool:{scene}:{item}", "scene": scene, "item": item,
                      "node": area_of(nodes, group[0])["id"], "x": round(group[0]["x"], 2),
                      "y": round(group[0]["y"], 2), "any": len(keys) > 1,
                      "saved": [[scene, name] for name in keys]})
    return sorted(found, key=lambda entry: entry["id"])


def main(dump_path, pickups_path):
    graph = json.loads((ROOT / "data" / "graph.json").read_text(encoding="utf-8"))
    rows = json.loads(pathlib.Path(dump_path).read_text(encoding="utf-8"))
    pickups = json.loads(pathlib.Path(pickups_path).read_text(encoding="utf-8"))
    skipped = []
    data = {"masks": masks(graph, rows), "spools": spools(graph, rows, skipped),
            "tools": tools(graph, pickups, rows, skipped)}
    output = ROOT / "data" / "collectibles.json"
    output.write_text(json.dumps(data, indent=1, sort_keys=True) + "\n", encoding="utf-8")
    print(", ".join(f"{len(items)} {kind}" for kind, items in data.items()), "| rooms not on the map:", skipped)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
