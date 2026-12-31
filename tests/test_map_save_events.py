import pathlib
import sys
import unittest

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[1] / "tools"))

from map_save_events import by_hand, match  # noqa: E402


def graph(*events, area=True):
    box = {"x": 10, "y": 10, "w": 20, "h": 20} if area else {"x": None, "y": None, "w": None, "h": None}
    return {"nodes": [{"id": "n", "scene": "Bone_01", **box}],
            "events": [{"id": f"e{i}", "node": "n", "kind": kind} for i, kind in enumerate(events)]}


def item(name, x=10, y=10, **extra):
    return {"bundle": "bone_01", "type": "PersistentBoolItem", "name": name, "id": "", "scene": "",
            "semi": False, "x": x, "y": y, **extra}


def acts(*clauses, kind):
    """One event of the kind per clause: [] open from the start, ["act3"] only in Act 3."""
    built = graph(*[kind] * len(clauses))
    for event, clause in zip(built["events"], clauses):
        event["any"] = [clause]
    return built


class MatchTest(unittest.TestCase):
    def test_a_lever_in_the_area_belongs_to_the_switch(self):
        self.assertEqual({"e0": [["Bone_01", "Bone Lever"]]}, match(graph("switch"), [item("Bone Lever")]))

    def test_explicit_id_and_scene_win_over_the_names(self):
        rows = [item("Bone Lever", id="lever_a", scene="Bone_01_room")]
        self.assertEqual({"e0": [["Bone_01_room", "lever_a"]]}, match(graph("switch"), rows))

    def test_scenery_and_other_families_are_not_taken(self):
        rows = [item("Remasker New"), item("Breakable Wall"), item("Collectable Item Pickup")]
        self.assertEqual({}, match(graph("switch"), rows))

    def test_walls_belong_to_blockades(self):
        rows = [item("Breakable Wall (1)"), item("Moss Vine Cluster"), item("Bone Lever")]
        self.assertEqual({"e0": [["Bone_01", "Breakable Wall (1)"]]}, match(graph("blockade"), rows))

    def test_objects_outside_the_area_are_not_taken(self):
        self.assertEqual({}, match(graph("switch"), [item("Bone Lever", x=60)]))

    def test_things_that_come_back_are_not_taken(self):
        self.assertEqual({}, match(graph("switch"), [item("Bone Lever", semi=True)]))

    def test_a_node_without_area_takes_the_room_only_when_it_has_one_such_event(self):
        rows = [item("Bone Lever", x=60)]
        self.assertEqual({"e0": [["Bone_01", "Bone Lever"]]}, match(graph("switch", area=False), rows))
        self.assertEqual({}, match(graph("switch", "switch", area=False), rows))

    def test_the_only_fight_of_a_room_takes_its_battle_wherever_it_sits(self):
        rows = [item("Battle Scene", x=0, y=999), item("Battle Scene Act3")]
        self.assertEqual({"e0": [["Bone_01", "Battle Scene"]]}, match(graph("gauntlet"), rows))

    def test_two_fights_in_a_room_cannot_be_told_apart(self):
        self.assertEqual({}, match(graph("gauntlet", "boss"), [item("Battle Scene")]))

    def test_a_minor_fight_does_not_hide_the_rooms_only_gauntlet(self):
        self.assertEqual({"e0": [["Bone_01", "Battle Scene"]]},
                         match(graph("gauntlet", "miniboss"), [item("Battle Scene")]))

    def test_one_lever_cannot_stand_for_two_switches(self):
        self.assertEqual({}, match(graph("switch", "switch"), [item("Bone Lever")]))

    def test_two_switches_with_two_levers_wait_for_both(self):
        both = [["Bone_01", "Bone Lever"], ["Bone_01", "Bone Lever (1)"]]
        self.assertEqual({"e0": both, "e1": both},
                         match(graph("switch", "switch"), [item("Bone Lever"), item("Bone Lever (1)")]))

    def test_a_switch_whose_levers_are_partly_anothers_is_left_out(self):
        two = graph("switch", "switch")
        two["nodes"].append({"id": "far", "scene": "Bone_01", "x": 22, "y": 10, "w": 20, "h": 20})
        two["events"][1]["node"] = "far"
        self.assertEqual({}, match(two, [item("Bone Lever"), item("Bone Lever (1)", x=34)]))

    def test_an_act_three_fight_does_not_hide_the_earlier_one(self):
        both = graph("gauntlet", "gauntlet")
        both["events"][0]["any"] = [[]]
        both["events"][1]["any"] = [["act3"]]
        self.assertEqual({"e0": [["Bone_01", "Battle Scene"]]}, match(both, [item("Battle Scene")]))

    def test_an_act_three_object_is_not_part_of_an_earlier_fight(self):
        rows = [item("Battle Scene"), item("Battle Scene Black Thread")]
        self.assertEqual({"e0": [["Bone_01", "Battle Scene"]]}, match(graph("gauntlet"), rows))

    def test_an_act_three_fight_takes_the_object_made_for_act_three(self):
        both = acts([], ["act3"], kind="gauntlet")
        for name in ("Battle Scene Act3", "Black Thread Battle Scene"):
            self.assertEqual({"e0": [["Bone_01", "Battle Scene"]], "e1": [["Bone_01", name]]},
                             match(both, [item("Battle Scene"), item(name)]), name)

    def test_an_act_three_fight_never_takes_the_plain_battle_of_a_room_with_an_earlier_one(self):
        # Two earlier fights: neither can be told apart, yet the battle may well be theirs.
        three = acts([], [], ["act3"], kind="gauntlet")
        self.assertEqual({}, match(three, [item("Battle Scene")]))

    def test_the_only_fight_of_a_room_may_be_an_act_three_one(self):
        self.assertEqual({"e0": [["Bone_01", "Battle Scene"]]},
                         match(acts(["act3"], kind="gauntlet"), [item("Battle Scene")]))

    def test_an_act_three_lever_takes_a_lever_no_earlier_one_could_claim(self):
        two = acts([], ["act3"], kind="switch")
        two["nodes"].append({"id": "far", "scene": "Bone_01", "x": 60, "y": 10, "w": 20, "h": 20})
        two["events"][1]["node"] = "far"
        rows = [item("Bone Lever"), item("Bone Lever (1)", x=60)]
        self.assertEqual({"e0": [["Bone_01", "Bone Lever"]], "e1": [["Bone_01", "Bone Lever (1)"]]},
                         match(two, rows))

    def test_an_act_three_lever_cannot_take_what_an_earlier_one_could_claim(self):
        # Neither earlier switch gets the lever, and the Act 3 one must not either.
        self.assertEqual({}, match(acts([], [], ["act3"], kind="switch"), [item("Bone Lever")]))

    def test_what_was_looked_up_by_hand_is_a_flag_or_an_object_of_a_room(self):
        self.assertEqual({"a": [["@flag", "visited"]], "b": [["Weave_12", "power"]]},
                         by_hand({"a": "visited", "b": ["Weave_12", "power"]}))

    def test_objects_of_an_added_scene_belong_to_its_room(self):
        rows = [item("Battle Scene", bundle="bone_01_boss")]
        self.assertEqual({"e0": [["Bone_01", "Battle Scene"]]}, match(graph("boss"), rows))


if __name__ == "__main__":
    unittest.main()
