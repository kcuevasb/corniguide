"""Match the graph's events to the objects the game remembers in the save.

Usage: py tools/map_save_events.py SAVED_OBJECTS_JSON   (from tools/dump_saved_objects.py)

An event is later read as done only when every object matched to it is, so a doubtful
extra object can only make the guide ask again, as it does without this table.
"""
import collections
import json
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parents[1]

FIGHTS = {"gauntlet", "boss", "miniboss"}

# Object names that can stand for each kind of event.
NAMES = {
    "switch": r"lever|pressure[ _]?plate|^plate$|gate_ring|propeller|shortcut|bell_toll_machine|chain drop platform",
    "blockade": r"break(able)?[ _](wall|floor|hang)|one ?way|explode_wall|[ _]wall\b|wall_|vines?$|vinewall"
                r"|silk vines|vine platform|collaps|plank|junk_pile|shortcut",
    "lock": r"lock|bell_toll_machine|lever|gate_ring",
}
BATTLE = r"^battle( cloaked)? scene"
NEVER = r"remasker|mask|collectable|black_thread|cluster$|fake|act ?3"

# How far outside an area an object may sit and still belong to it.
MARGIN = 4


def family(name, kind):
    pattern = BATTLE if kind in FIGHTS else NAMES.get(kind)
    plain = re.sub(r"\s*\(\d+\)$", "", name).lower()
    if not pattern or not re.search(pattern, plain):
        return False
    # "plank_wall_cluster" is a wall; "Moss Vine Cluster" is scenery.
    return not re.search(NEVER, plain)


def inside(node, row):
    return (abs(row["x"] - node["x"]) <= node["w"] / 2 + MARGIN
            and abs(row["y"] - node["y"]) <= node["h"] / 2 + MARGIN)


def match(graph, rows):
    nodes = {node["id"]: node for node in graph["nodes"]}
    scenes = {node["scene"].lower(): node["scene"] for node in graph["nodes"]}

    rooms = collections.defaultdict(list)
    for row in rows:
        if row["semi"] or row["type"] != "PersistentBoolItem":
            continue
        bundle = row["bundle"].lower()
        # Added scenes such as bone_01_boss save under their room's name.
        while bundle not in scenes and "_" in bundle:
            bundle = bundle.rsplit("_", 1)[0]
        if bundle in scenes:
            rooms[scenes[bundle]].append(row)

    def group(event):
        kind = event["kind"]
        return (nodes[event["node"]]["scene"], kind)

    # What only appears in Act 3 must not make an earlier object look doubtful.
    def late(event):
        return bool(event.get("any")) and all("act3" in clause for clause in event["any"])

    events = [event for event in graph["events"] if not late(event)]
    shared = collections.Counter(group(event) for event in events)

    table = {}
    for event in events:
        node, kind = nodes[event["node"]], event["kind"]
        found = [row for row in rooms[node["scene"]] if family(row["name"], kind)]
        alone = shared[group(event)] == 1
        if kind in FIGHTS:
            # Which battle is which: sure for a room's only fight, or for its only
            # gauntlet when nothing bigger than a minor fight shares the room.
            room = [other["kind"] for other in events
                    if other["kind"] in FIGHTS and nodes[other["node"]]["scene"] == node["scene"]]
            alone = len(room) == 1 or (kind == "gauntlet" and room.count("gauntlet") == 1 and "boss" not in room)
        placed = None not in (node["x"], node["y"], node["w"], node["h"])
        if kind in FIGHTS:
            # A battle's own position says little, so only a room's single fight is sure.
            found = found if alone else []
        elif placed:
            found = [row for row in found if inside(node, row)]
        elif not alone:
            found = []
        keys = sorted({(row["scene"] or node["scene"], row["id"] or row["name"]) for row in found})
        if keys:
            table[event["id"]] = [list(key) for key in keys]
    return distinct(table, {event["id"]: event["kind"] for event in events})


def distinct(table, kinds):
    """Drop events that cannot be told from another of their kind: one lever never stands
    for two switches. Sharing is sound only when all want the same objects, one each."""
    owners = collections.defaultdict(set)
    for event, keys in table.items():
        for key in keys:
            owners[kinds[event], tuple(key)].add(event)

    def sound(event):
        sharers = set().union(*(owners[kinds[event], tuple(key)] for key in table[event]))
        return len(sharers) == 1 or (len(sharers) <= len(table[event])
                                     and all(table[other] == table[event] for other in sharers))

    return {event: keys for event, keys in table.items() if sound(event)}


def main(dump_path):
    graph = json.loads((ROOT / "data" / "graph.json").read_text(encoding="utf-8"))
    rows = json.loads(pathlib.Path(dump_path).read_text(encoding="utf-8"))
    table = match(graph, rows)
    output = ROOT / "data" / "save_events.json"
    output.write_text(json.dumps(table, separators=(",", ":"), sort_keys=True), encoding="utf-8")

    gating = {token for row in graph["edges"] + graph["events"] for clause in row["any"] for token in clause}
    for title, wanted in (("all", lambda e: True), ("opening a way", lambda e: e["id"] in gating)):
        total, done = collections.Counter(), collections.Counter()
        for event in graph["events"]:
            if event["kind"] in FIGHTS | set(NAMES) and wanted(event):
                total[event["kind"]] += 1
                done[event["kind"]] += event["id"] in table
        parts = ", ".join(f"{kind} {done[kind]}/{total[kind]}" for kind in sorted(total))
        print(f"{title}: {sum(done.values())}/{sum(total.values())} ({parts})")


if __name__ == "__main__":
    main(sys.argv[1])
