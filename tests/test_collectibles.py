import json
import pathlib
import sys
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "tools"))

from build_collectibles import masks, spools, tools, bought  # noqa: E402


def node(name, scene, x=None, y=None, w=None, h=None):
    return {"id": name, "scene": scene, "x": x, "y": y, "w": w, "h": h}


def piece(bundle, x, y, name="Heart Piece", kind="PersistentBoolItem"):
    return {"bundle": bundle, "name": name, "type": kind, "x": x, "y": y, "id": "", "scene": "", "semi": False}


GRAPH = {"nodes": [
    node("a/low", "Crawl_02", 10, 10, 20, 10),
    node("a/high", "Crawl_02", 10, 100, 20, 10),
    node("b/room", "Shadow_13"),
    node("c/one", "Dock_08", 0, 0, 10, 10),
]}


class MaskTests(unittest.TestCase):
    def test_a_shard_belongs_to_the_area_that_holds_it(self):
        found = masks(GRAPH, [piece("crawl_02", 12, 98)])

        self.assertEqual([{"id": "mask:Crawl_02", "scene": "Crawl_02", "node": "a/high", "x": 12, "y": 98,
                           "saved": [["Crawl_02", "Heart Piece"]]}], found)

    def test_outside_every_area_it_is_the_nearest(self):
        self.assertEqual("a/low", masks(GRAPH, [piece("crawl_02", 10, 40)])[0]["node"])

    def test_the_place_the_map_already_knows_wins(self):
        graph = {"nodes": GRAPH["nodes"], "events": [
            {"kind": "collectible", "label": "Mask Shard: Crawl", "node": "a/low"},
            {"kind": "collectible", "label": "rosary string", "node": "a/high"}]}

        self.assertEqual("a/low", masks(graph, [piece("crawl_02", 12, 98)])[0]["node"])

    def test_a_room_with_no_measures_uses_its_first_area(self):
        self.assertEqual("b/room", masks(GRAPH, [piece("shadow_13", 309, 63)])[0]["node"])

    def test_two_shards_in_one_room_keep_their_own_names(self):
        found = masks(GRAPH, [piece("dock_08", 1, 1), piece("dock_08", 2, 2, "Heart Piece (1)")])

        self.assertEqual(["mask:Dock_08", "mask:Dock_08 (1)"], [item["id"] for item in found])
        self.assertEqual([["Dock_08", "Heart Piece (1)"]], found[1]["saved"])

    def test_other_objects_are_not_shards(self):
        self.assertEqual([], masks(GRAPH, [piece("dock_08", 1, 1, "Heart Piece Door"),
                                           piece("dock_08", 1, 1, "Heart Piece", "PersistentIntItem")]))

    def test_a_room_the_map_does_not_know_is_an_error(self):
        with self.assertRaises(ValueError):
            masks(GRAPH, [piece("nowhere_01", 1, 1)])


def pickup(bundle, item, name="Collectable Item Pickup", kind="ToolItemBasic", x=1, y=1):
    return {"bundle": bundle, "name": name, "item": item, "kind": kind, "x": x, "y": y, "id": "", "scene": ""}


class SpoolTests(unittest.TestCase):
    def test_only_silk_spools_count(self):
        found = spools(GRAPH, [piece("dock_08", 1, 1, "Silk Spool"), piece("dock_08", 1, 1, "Silk Spool Cage"),
                               piece("dock_08", 1, 1, "Silk Spool", "PersistentIntItem")])

        self.assertEqual(["spool:Dock_08"], [item["id"] for item in found])
        self.assertEqual([["Dock_08", "Silk Spool"]], found[0]["saved"])

    def test_a_room_the_map_does_not_know_is_left_out_and_reported(self):
        left = []

        self.assertEqual([], spools(GRAPH, [piece("nowhere_01", 1, 1, "Silk Spool")], left))
        self.assertEqual(["nowhere_01"], left)


class ToolTests(unittest.TestCase):
    def test_a_tool_is_the_item_a_pickup_gives(self):
        found = tools(GRAPH, [pickup("dock_08", "Straight Pin")])

        self.assertEqual("tool:Dock_08:Straight Pin", found[0]["id"])
        self.assertEqual("Straight Pin", found[0]["item"])
        # The save keeps tools by name in its own list, not as an object of the room.
        self.assertEqual([["@tool", "Straight Pin"]], found[0]["saved"])

    def test_items_that_are_not_tools_are_ignored(self):
        self.assertEqual([], tools(GRAPH, [pickup("dock_08", "Rosary", kind="CollectableItemBasic")]))

    def test_two_pickups_of_one_tool_in_a_room_are_one_tool(self):
        found = tools(GRAPH, [pickup("dock_08", "Conch Drill", "Collectable Item Pickup Stand"),
                              pickup("dock_08", "Conch Drill", "Collectable Item Pickup Fling")])

        self.assertEqual(1, len(found))
        self.assertEqual([["@tool", "Conch Drill"]], found[0]["saved"])

    def test_a_pickup_name_shared_with_other_objects_does_not_matter(self):
        found = tools(GRAPH, [pickup("dock_08", "Sprintmaster")])

        self.assertEqual(["tool:Dock_08:Sprintmaster"], [item["id"] for item in found])


class BoughtTests(unittest.TestCase):
    def test_what_the_save_remembers_by_a_flag_is_listed_where_the_map_places_it(self):
        graph = json.loads((ROOT / "data" / "graph.json").read_text(encoding="utf-8"))
        found = bought(graph)

        masks_ = [item for item in found["masks"] if item["saved"] == [["@flag", "PurchasedBonebottomHeartPiece"]]]
        self.assertEqual(1, len(masks_))
        self.assertEqual("bone-bottom/bone-bottom-town#ground-level", masks_[0]["node"])
        flags = {item["saved"][0][1] for item in found["spools"]}
        self.assertEqual({"purchasedGrindleSpoolPiece", "PurchasedBelltownSpoolSegment", "MerchantEnclaveSpoolPiece",
                          "MetCaravanTroupeLeaderJudge", "Save Sherma"}, flags)
        for item in found["masks"] + found["spools"]:
            self.assertTrue(any(node["id"] == item["node"] and node["scene"] == item["scene"]
                                for node in graph["nodes"]), item["id"])


class NotOnOfferYetTests(unittest.TestCase):
    def test_what_is_only_offered_later_says_what_it_waits_for(self):
        graph = json.loads((ROOT / "data" / "graph.json").read_text(encoding="utf-8"))
        found = {item["id"]: item for item in bought(graph)["spools"]}

        self.assertEqual({
            "spool:shop:Frey": ("Belltown", [["@quest", "Save Courier Short"]]),
            "spool:shop:Jubilana": ("Song_Enclave", [["@quest", "Save City Merchant Bridge"]]),
            "spool:gift:FleaCaravan": ("Coral_Judge_Arena", [["@flag", "CaravanTroupeLocation>=2"]]),
            "spool:gift:Sherma": ("Ward_09", [["@flag", "shermaQuestActive"]]),
        }, {id_: (item["scene"], item["needs"]) for id_, item in found.items() if "needs" in item})
        self.assertNotIn("needs", found["spool:shop:Grindle"])


class NoPhantomTests(unittest.TestCase):
    def test_the_shipped_list_has_no_spool_in_a_room_without_one(self):
        # The save has a flag for Greymoor_17, but the room holds no spool fragment.
        items = json.loads((ROOT / "data" / "collectibles.json").read_text(encoding="utf-8"))
        self.assertNotIn("Greymoor_17", [item["scene"] for item in items["spools"]])
        self.assertEqual(18, len(items["spools"]))


class FinishedQuestTests(unittest.TestCase):
    def test_a_reward_for_a_finished_quest_is_listed_where_the_map_places_it(self):
        graph = json.loads((ROOT / "data" / "graph.json").read_text(encoding="utf-8"))

        race = [item for item in bought(graph)["masks"] if item["saved"] == [["@quest", "Sprintmaster Race"]]]

        self.assertEqual(1, len(race))
        self.assertEqual("far-fields/sprintmaster-cave#the-race", race[0]["node"])
        self.assertEqual("mask:race:Sprintmaster", race[0]["id"])


class DataTests(unittest.TestCase):
    def test_every_shard_points_at_an_area_of_the_map(self):
        graph = json.loads((ROOT / "data" / "graph.json").read_text(encoding="utf-8"))
        nodes = {n["id"]: n for n in graph["nodes"]}
        items = json.loads((ROOT / "data" / "collectibles.json").read_text(encoding="utf-8"))["masks"]

        # The 14 in the world, the one bought from Pebb and the one the race gives.
        self.assertEqual(16, len(items))
        everything = json.loads((ROOT / "data" / "collectibles.json").read_text(encoding="utf-8"))
        for kind in ("masks", "spools", "tools"):
            for item in everything[kind]:
                self.assertEqual(item["scene"], nodes[item["node"]]["scene"], item["id"])
        for item in items:
            self.assertEqual(item["scene"], nodes[item["node"]]["scene"], item["id"])
            self.assertTrue(item["saved"], item["id"])
            # Something bought has no place of its own in the room, so no dot is drawn for it.
            if item["saved"][0][0] not in ("@flag", "@quest"):
                self.assertIn("x", item)
                self.assertIn("y", item)


if __name__ == "__main__":
    unittest.main()
