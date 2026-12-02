import json
import pathlib
import sys
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "tools"))

from map_save_events import FIGHTS, NAMES  # noqa: E402


class ReadmeTest(unittest.TestCase):
    def test_the_coverage_shown_first_is_the_real_one(self):
        graph = json.loads((ROOT / "data" / "graph.json").read_text(encoding="utf-8"))
        table = json.loads((ROOT / "data" / "save_events.json").read_text(encoding="utf-8"))
        events = [event["id"] for event in graph["events"] if event["kind"] in FIGHTS | set(NAMES)]
        percent = round(100 * sum(event in table for event in events) / len(events))
        top = (ROOT / "README.md").read_text(encoding="utf-8").split("\n## ")[0]
        self.assertIn(f"{percent} % of the map's levers, walls and fights", top)


if __name__ == "__main__":
    unittest.main()
