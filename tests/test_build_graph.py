import json
import pathlib
import sys
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "tools"))

from build_graph import convert, move_fights, open_seen, resolve  # noqa: E402

TOKENS = {
    "exact": {"capability:free": "always", "item:cling-grip": "clingGrip"},
    "prefix": {"mapper:dash-direction:": "dash"},
    "keep": ["event:"],
}


def requirement(*alternatives):
    return {"mode": "expression", "dnf": [list(a) for a in alternatives]}


def room_graph(dnf):
    def port(room, alias, target):
        return {
            "id": f"{room}@{alias}",
            "source_node_id": f"{room}#floor",
            "target": {"port_id": target},
            "requirement": requirement(*dnf),
            "logic_status": "active",
        }

    return {"rooms": [
        {"id": "a/one", "nodes": [{"id": "a/one#floor"}], "connections": [],
         "transitions": [port("a/one", "r", "a/two@l")]},
        {"id": "a/two", "nodes": [{"id": "a/two#floor"}], "connections": [],
         "transitions": [port("a/two", "l", "a/one@r")]},
    ]}


MAP_LOGIC = {"room_geometry": {"rooms": [
    {"id": "a/one", "in_game_id": "One", "nodes": [
        {"id": "a/one#floor", "annotation_enabled": True, "annotation_x": 10,
         "annotation_y": 0, "annotation_width": 4, "annotation_height": 2}]},
    {"id": "a/two", "in_game_id": "Two", "nodes": [{"id": "a/two#floor"}]},
]}}


def edges_for(*dnf):
    return convert(room_graph(dnf), MAP_LOGIC, TOKENS)["edges"]


class ConvertTests(unittest.TestCase):
    def test_unmapped_token_drops_alternative(self):
        edge = edges_for(["mystery:token"], ["item:cling-grip"])[0]
        self.assertEqual(edge["any"], [["clingGrip"]])

    def test_edge_with_no_alternative_is_omitted(self):
        self.assertEqual(edges_for(["mystery:token"]), [])

    def test_always_token_is_removed_from_clause(self):
        edge = edges_for(["capability:free", "mapper:dash-direction:left"])[0]
        self.assertEqual(edge["any"], [["dash"]])

    def test_event_token_is_kept_so_objectives_can_grant_it(self):
        edge = edges_for(["event:door-opened"])[0]
        self.assertEqual(edge["any"], [["event:door-opened"]])

    def test_empty_requirement_is_free(self):
        self.assertEqual(edges_for([])[0]["any"], [[]])

    def test_node_carries_scene_bounds_centre_and_size(self):
        nodes = {n["id"]: n for n in convert(room_graph([[]]), MAP_LOGIC, TOKENS)["nodes"]}
        self.assertEqual(nodes["a/one#floor"],
                         {"id": "a/one#floor", "scene": "One", "x": 12, "y": 1, "w": 4, "h": 2})
        self.assertIsNone(nodes["a/two#floor"]["x"])

    def test_enabled_bounds_with_missing_numbers_have_no_centre(self):
        map_logic = {"room_geometry": {"rooms": [
            {"id": "a/one", "in_game_id": "One", "nodes": [
                {"id": "a/one#floor", "annotation_enabled": True, "annotation_x": 10,
                 "annotation_y": 0, "annotation_width": None, "annotation_height": 2}]},
        ]}}
        node = convert(room_graph([[]]), map_logic, TOKENS)["nodes"][0]
        self.assertEqual((node["x"], node["y"]), (None, None))


class EventTests(unittest.TestCase):
    def events(self, *dnf):
        data = room_graph([[]])
        data["rooms"][0]["events"] = [{
            "id": "event:lever", "node_id": "a/one#floor", "kind": "switch",
            "label": "pull the lever", "logic_status": "active",
            "requirement": requirement(*dnf),
        }]
        return convert(data, MAP_LOGIC, TOKENS)["events"]

    def test_event_carries_its_node_kind_and_requirement(self):
        self.assertEqual(self.events(["item:cling-grip"]), [{
            "id": "event:lever", "node": "a/one#floor", "kind": "switch",
            "label": "pull the lever", "any": [["clingGrip"]]}])

    def test_event_that_cannot_be_done_is_omitted(self):
        self.assertEqual(self.events(["mystery:token"]), [])


class TokenTests(unittest.TestCase):
    def test_act_two_ways_need_act_two(self):
        tokens = json.loads((ROOT / "data" / "tokens.json").read_text(encoding="utf-8"))
        for token in ("mapper:act-2", "state:act-2"):
            self.assertEqual("act2", resolve(token, tokens), token)
        self.assertEqual("act3", resolve("state:act-3", tokens))

    def test_each_melody_opens_what_asks_for_it(self):
        tokens = json.loads((ROOT / "data" / "tokens.json").read_text(encoding="utf-8"))
        for name, ability in (("Architect", "melodyArchitect"), ("Conductor", "melodyConductor"),
                              ("Vaultkeeper", "melodyVaultkeeper")):
            self.assertEqual(ability, resolve(f"received:{name}'s Melody", tokens))


class ActThreeTokenTests(unittest.TestCase):
    def test_what_act_three_gives_opens_what_asks_for_it(self):
        tokens = json.loads((ROOT / "data" / "tokens.json").read_text(encoding="utf-8"))
        expected = {
            "received:Diving Bell Key": "event:mapper/e8d8f7a6-b18b-4e25-9b2a-db6f51820926",
            "received:Elegy of the Deep": "elegy",
            "mapper:elegy-of-the-deep:none": "elegy",
            "received:Pollen Heart": "heartFlower",
            "received:Hunter's Heart": "heartHunter",
            "received:Encrusted Heart": "heartCoral",
            "received:Conjoined Heart": "heartClover",
            "received:Everbloom": "everbloom",
            "event:mapper/owned/everbloom": "everbloom",
        }
        for token, ability in expected.items():
            self.assertEqual(ability, resolve(token, tokens), token)


class PogoTests(unittest.TestCase):
    # The source's own rules: pogo difficulty "none" asks for no technique.
    def test_a_pogo_without_difficulty_is_free(self):
        for token in ("mapper:enemy-pogo:none", "mapper:enemy-type-pogo:Peaks Drifter:none"):
            self.assertEqual("always", resolve(token, TOKENS), token)

    def test_a_pogo_with_difficulty_stays_out(self):
        for token in ("mapper:enemy-pogo:easy", "mapper:enemy-type-pogo:Peaks Drifter:hard",
                      "mapper:scuttlebrace:none"):
            self.assertEqual("never", resolve(token, TOKENS), token)


class SeenWayTests(unittest.TestCase):
    def test_a_way_seen_in_play_becomes_free(self):
        graph = {"edges": [{"from": "a", "to": "b", "exitScene": None, "any": [["clingGrip"]]}]}

        open_seen(graph, [{"from": "a", "to": "b"}])

        self.assertEqual([[]], graph["edges"][0]["any"])

    def test_a_way_may_open_with_what_the_player_has_by_then(self):
        graph = {"edges": [{"from": "a", "to": "b", "exitScene": None, "any": [["doubleJump"]]}]}
        for _ in range(2):  # Doing it again changes nothing.
            open_seen(graph, [{"from": "a", "to": "b", "with": ["clingGrip", "dash"]}])
            self.assertEqual([["doubleJump"], ["clingGrip", "dash"]], graph["edges"][0]["any"])

    def test_a_seen_way_the_map_no_longer_has_is_an_error(self):
        with self.assertRaises(ValueError):
            open_seen({"edges": []}, [{"from": "a", "to": "b"}])


class MovedFightTests(unittest.TestCase):
    FIGHT = {"event": "boss", "node": "arena", "way": {"from": "arena", "to": "beyond"}, "or": ["gone"]}

    def test_the_fight_moves_and_closes_the_way_behind_it(self):
        graph = {"nodes": [{"id": "arena"}], "events": [{"id": "boss", "node": "elsewhere"}],
                 "edges": [{"from": "arena", "to": "beyond", "any": [["dash"]]},
                           {"from": "beyond", "to": "arena", "any": [[]]}]}
        for _ in range(2):  # Doing it again changes nothing.
            move_fights(graph, [self.FIGHT])
            self.assertEqual("arena", graph["events"][0]["node"])
            self.assertEqual([["boss", "dash"], ["dash", "gone"]], graph["edges"][0]["any"])
            self.assertEqual([[]], graph["edges"][1]["any"])

    def test_a_fight_the_map_no_longer_has_is_an_error(self):
        with self.assertRaises(ValueError):
            move_fights({"nodes": [{"id": "arena"}], "events": [], "edges": []}, [self.FIGHT])


class GeneratedGraphTests(unittest.TestCase):
    def test_transition_edge_carries_exit_scene(self):
        graph = json.loads((ROOT / "data" / "graph.json").read_text(encoding="utf-8"))
        scene = {n["id"]: n["scene"] for n in graph["nodes"]}
        exits = {(scene[e["from"]], e["exitScene"]) for e in graph["edges"] if e["exitScene"]}
        self.assertIn(("Tut_01", "Tut_02"), exits)


if __name__ == "__main__":
    unittest.main()
