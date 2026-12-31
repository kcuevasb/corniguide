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
BATTLE = r"battle( cloaked)? scene"
# Names of what the game only puts in place in Act 3.
LATER = r"act ?3|black[ _]thread"
NEVER = r"remasker|mask|collectable|cluster$|fake"

# How far outside an area an object may sit and still belong to it.
MARGIN = 4


def family(name, kind, late=False):
    plain = re.sub(r"\s*\(\d+\)$", "", name).lower()
    later = re.search(LATER, plain)
    if later and not late:
        return False
    if kind in FIGHTS:
        # An Act 3 battle may carry its mark in front: "Black Thread Battle Scene".
        found = re.search(BATTLE, plain) if later else re.match(BATTLE, plain)
    else:
        found = kind in NAMES and re.search(NAMES[kind], plain)
    # "plank_wall_cluster" is a wall; "Moss Vine Cluster" is scenery.
    return bool(found) and not re.search(NEVER, plain)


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

    # What only appears in Act 3 must not make an earlier object look doubtful, so the
    # earlier events are matched first, as if it did not exist.
    def late(event):
        return bool(event.get("any")) and all("act3" in clause for clause in event["any"])

    def scene_of(event):
        return nodes[event["node"]]["scene"]

    def keys_of(event, found):
        return {(row["scene"] or scene_of(event), row["id"] or row["name"]) for row in found}

    def nearby(event, after):
        """The objects of its room that could stand for this event."""
        node, kind = nodes[event["node"]], event["kind"]
        found = [row for row in rooms[node["scene"]] if family(row["name"], kind, after)]
        # A battle's own position says little.
        if kind not in FIGHTS and None not in (node["x"], node["y"], node["w"], node["h"]):
            found = [row for row in found if inside(node, row)]
        return found

    earlier = [event for event in graph["events"] if not late(event)]
    # Whatever an earlier event could take, matched or not, is never an Act 3 event's.
    claimable = {(event["kind"], key) for event in earlier for key in keys_of(event, nearby(event, False))}
    fought = {scene_of(event) for event in earlier if event["kind"] in FIGHTS}

    def pass_over(events, after):
        shared = collections.Counter((scene_of(event), event["kind"]) for event in events)
        table = {}
        for event in events:
            node, kind = nodes[event["node"]], event["kind"]
            found = nearby(event, after)
            alone = shared[node["scene"], kind] == 1
            if kind in FIGHTS:
                # Which battle is which: sure for a room's only fight, or for its only
                # gauntlet when nothing bigger than a minor fight shares the room.
                room = [other["kind"] for other in events
                        if other["kind"] in FIGHTS and scene_of(other) == node["scene"]]
                alone = len(room) == 1 or (kind == "gauntlet" and room.count("gauntlet") == 1 and "boss" not in room)
                if not alone:
                    found = []
                # After an earlier fight, only a battle made for Act 3 is surely this one.
                elif after and node["scene"] in fought:
                    found = [row for row in found if re.search(LATER, row["name"].lower())]
            elif not alone and None in (node["x"], node["y"], node["w"], node["h"]):
                found = []
            if after:
                found = [row for row in found
                         if not any((kind, key) in claimable for key in keys_of(event, [row]))]
            keys = sorted(keys_of(event, found))
            if keys:
                table[event["id"]] = [list(key) for key in keys]
        return distinct(table, {event["id"]: event["kind"] for event in events})

    return {**pass_over(earlier, False), **pass_over([event for event in graph["events"] if late(event)], True)}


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


def by_hand(found):
    """What was looked up one by one: a flag of the save, or [room, object]."""
    return {event: [["@flag", where] if isinstance(where, str) else where] for event, where in found.items()}


def main(dump_path):
    graph = json.loads((ROOT / "data" / "graph.json").read_text(encoding="utf-8"))
    rows = json.loads(pathlib.Path(dump_path).read_text(encoding="utf-8"))
    table = match(graph, rows)
    # What the save marks with a flag of its own, or with an object whose name says little.
    flags = json.loads((ROOT / "data" / "save_flags.json").read_text(encoding="utf-8"))
    table.update(by_hand(flags))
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
