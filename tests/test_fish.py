import json
import pathlib
import sys
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "tools"))

from build_fish import fish, ZONES  # noqa: E402


def item(name, sheet="Bay", key="INV_NAME_RB_X"):
    return name, ({"Sheet": sheet, "Key": key}, {"Sheet": sheet, "Key": key.replace("NAME", "DESC")})


class FishTests(unittest.TestCase):
    def test_only_the_fish_items_are_listed_in_order(self):
        found = fish(dict([item("Reelbug Worm"), item("Reelbug Angel"), item("Reelbug Memento"), item("Shard Pouch")]))

        self.assertEqual(["Reelbug Angel", "Reelbug Worm"], [entry["id"] for entry in found])

    def test_each_fish_keeps_the_text_key_of_its_name(self):
        found = fish(dict([item("Reelbug Worm", "Bay", "INV_NAME_RB_WORM")]))

        self.assertEqual({"id": "Reelbug Worm", "sheet": "Bay", "key": "INV_NAME_RB_WORM",
                          "zone": "Drowned Depths", "lure": "standard"}, found[0])

    def test_every_fish_the_game_has_a_place_and_the_table_has_no_stranger(self):
        data = json.loads((ROOT / "data" / "fish.json").read_text(encoding="utf-8"))

        ids = {entry["id"] for entry in data["fish"]}
        self.assertEqual(ids, set(ZONES))
        for entry in data["fish"]:
            self.assertTrue(entry["zone"], entry["id"])
            self.assertIn(entry["lure"], ("standard", "lava", "lifeblood"), entry["id"])

    def test_the_real_list_has_sixty_fish(self):
        data = json.loads((ROOT / "data" / "fish.json").read_text(encoding="utf-8"))

        self.assertEqual(60, len(data["fish"]))
        self.assertEqual(60, len({entry["id"] for entry in data["fish"]}))
        for entry in data["fish"]:
            self.assertTrue(entry["id"].startswith("Reelbug "), entry["id"])
            self.assertTrue(entry["sheet"] and entry["key"], entry["id"])


if __name__ == "__main__":
    unittest.main()
