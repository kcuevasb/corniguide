"""List the collectibles the guide can send the player to, from the installed game's rooms.

Usage: py tools/build_collectibles.py SAVED_OBJECTS_JSON   (from tools/dump_saved_objects.py)

Writes data/collectibles.json. Each mask shard is an object the game saves on its own, so the
guide can tell which ones are taken. The dump describes the game: do not commit it.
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


def main(dump_path):
    graph = json.loads((ROOT / "data" / "graph.json").read_text(encoding="utf-8"))
    rows = json.loads(pathlib.Path(dump_path).read_text(encoding="utf-8"))
    output = ROOT / "data" / "collectibles.json"
    output.write_text(json.dumps({"masks": masks(graph, rows)}, indent=1, sort_keys=True) + "\n",
                      encoding="utf-8")
    print(f"{len(masks(graph, rows))} mask shards")


if __name__ == "__main__":
    main(sys.argv[1])
