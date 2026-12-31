"""Convert the randomizer room data into the compact graph used by the mod.

Usage: py tools/build_graph.py ROOM_GRAPH_JSON MAP_LOGIC_JSON
"""
import collections
import json
import pathlib
import sys

ROOT = pathlib.Path(__file__).resolve().parents[1]


def resolve(token, tokens):
    """Return "always", "never" or the ability name a token stands for."""
    # The source's rules ask for no technique on an enemy pogo of difficulty "none".
    if token.startswith(("mapper:enemy-pogo:", "mapper:enemy-type-pogo:")) and token.endswith(":none"):
        return "always"
    if token in tokens["exact"]:
        return tokens["exact"][token]
    for prefix, value in tokens["prefix"].items():
        if token.startswith(prefix):
            return value
    if token.startswith(tuple(tokens["keep"])):
        return token
    return "never"


def alternatives(dnf, tokens):
    if not dnf:
        return [[]]
    result = []
    for clause in dnf:
        values = [resolve(token, tokens) for token in clause]
        if "never" in values:
            continue
        needed = sorted({value for value in values if value != "always"})
        if not needed:
            return [[]]
        if needed not in result:
            result.append(needed)
    return result


def convert(room_graph, map_logic, tokens):
    geometry = {room["id"]: room for room in map_logic["room_geometry"]["rooms"]}
    nodes = {}
    for room in room_graph["rooms"]:
        shape = geometry.get(room["id"])
        if shape is None or not shape.get("in_game_id"):
            continue
        bounds = {node["id"]: node for node in shape["nodes"]}
        for node in room["nodes"]:
            area = bounds.get(node["id"], {})
            x = y = w = h = None
            sizes = [area.get(f"annotation_{key}") for key in ("x", "y", "width", "height")]
            if area.get("annotation_enabled") and None not in sizes:
                x = round(area["annotation_x"] + area["annotation_width"] / 2, 2)
                y = round(area["annotation_y"] + area["annotation_height"] / 2, 2)
                w = round(area["annotation_width"], 2)
                h = round(area["annotation_height"], 2)
            nodes[node["id"]] = {"id": node["id"], "scene": shape["in_game_id"], "x": x, "y": y, "w": w, "h": h}

    ports = {port["id"]: port for room in room_graph["rooms"] for port in room["transitions"]}
    edges = []

    def add(row, source, target, exit_scene):
        if row.get("logic_status") != "active" or row["requirement"]["mode"] == "unresolved":
            return
        if source not in nodes or target not in nodes:
            return
        any_of = alternatives(row["requirement"]["dnf"], tokens)
        if any_of:
            edges.append({"from": source, "to": target, "exitScene": exit_scene, "any": any_of})

    for room in room_graph["rooms"]:
        for row in room["connections"]:
            add(row, row.get("source_node_id"), row.get("target_node_id"), None)
        for row in room["transitions"]:
            port = ports.get(row["target"].get("port_id"))
            target = port.get("source_node_id") if port else None
            if target in nodes:
                add(row, row.get("source_node_id"), target, nodes[target]["scene"])

    events = []
    for room in room_graph["rooms"]:
        for row in room.get("events", []):
            if row.get("logic_status") != "active" or row["requirement"]["mode"] == "unresolved":
                continue
            any_of = alternatives(row["requirement"]["dnf"], tokens)
            if row.get("node_id") in nodes and any_of:
                events.append({"id": row["id"], "node": row["node_id"], "kind": row["kind"],
                               "label": row["label"], "any": any_of})

    return {"nodes": list(nodes.values()), "edges": edges, "events": events}


def open_seen(graph, ways):
    """Free the ways the source asks something for but the owner was seen to pass without it.

    One with a "with" list opens for a player who can do all of that, besides what the source asks.
    """
    for way in ways:
        found = [e for e in graph["edges"] if e["from"] == way["from"] and e["to"] == way["to"]]
        if not found:
            raise ValueError(f"seen way not in the map: {way['from']} -> {way['to']}")
        for edge in found:
            if "with" not in way:
                edge["any"] = [[]]
            elif way["with"] not in edge["any"]:
                edge["any"].append(way["with"])


def move_fights(graph, fights):
    """Put a boss where the game first has it, closing the way behind it until it is beaten."""
    nodes = {node["id"] for node in graph["nodes"]}
    for fight in fights:
        events = [e for e in graph["events"] if e["id"] == fight["event"]]
        way = fight["way"]
        edges = [e for e in graph["edges"] if e["from"] == way["from"] and e["to"] == way["to"]]
        if not events or not edges or fight["node"] not in nodes:
            raise ValueError(f"moved fight not in the map: {fight['event']}")
        for event in events:
            event["node"] = fight["node"]
        # Beaten, or gone for another reason.
        opens = [fight["event"], *fight.get("or", [])]
        for edge in edges:
            plain = [[token for token in clause if token not in opens] for clause in edge["any"]]
            closed = []
            for opener in opens:
                for clause in plain:
                    needed = sorted({*clause, opener})
                    if needed not in closed:
                        closed.append(needed)
            edge["any"] = closed


def unmapped(room_graph, tokens):
    counts = collections.Counter(
        token
        for room in room_graph["rooms"]
        for row in room["connections"] + room["transitions"]
        for clause in row["requirement"]["dnf"]
        for token in clause
    )
    return [(t, n) for t, n in counts.most_common() if resolve(t, tokens) == "never"]


def load(path):
    return json.loads(pathlib.Path(path).read_text(encoding="utf-8"))


def main(room_graph_path, map_logic_path):
    room_graph = load(room_graph_path)
    tokens = load(ROOT / "data" / "tokens.json")
    graph = convert(room_graph, load(map_logic_path), tokens)
    open_seen(graph, load(ROOT / "data" / "seen_ways.json"))
    move_fights(graph, load(ROOT / "data" / "moved_fights.json"))
    output = ROOT / "data" / "graph.json"
    output.write_text(json.dumps(graph, separators=(",", ":")), encoding="utf-8")
    skipped = unmapped(room_graph, tokens)
    print(f"nodes={len(graph['nodes'])} edges={len(graph['edges'])} events={len(graph['events'])}")
    print(f"unmapped tokens={len(skipped)}; most frequent: {skipped[:8]}")


if __name__ == "__main__":
    main(*sys.argv[1:3])
