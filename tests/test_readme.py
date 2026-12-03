import json
import pathlib
import sys
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "tools"))

from map_save_events import FIGHTS, NAMES  # noqa: E402
from package import version, zip_name  # noqa: E402


class ReadmeTest(unittest.TestCase):
    def test_the_coverage_shown_first_is_the_real_one(self):
        graph = json.loads((ROOT / "data" / "graph.json").read_text(encoding="utf-8"))
        table = json.loads((ROOT / "data" / "save_events.json").read_text(encoding="utf-8"))
        events = [event["id"] for event in graph["events"] if event["kind"] in FIGHTS | set(NAMES)]
        percent = round(100 * sum(event in table for event in events) / len(events))
        top = (ROOT / "README.md").read_text(encoding="utf-8").split("\n## ")[0]
        self.assertIn(f"{percent} % of the map's levers, walls and fights", top)


class NameTest(unittest.TestCase):
    def test_nothing_shipped_or_read_by_players_still_says_the_old_name(self):
        files = [ROOT / "README.md", ROOT / "tools" / "package.py", ROOT / "tools" / "make_art.py"]
        files += (ROOT / ".github" / "ISSUE_TEMPLATE").glob("*.yml")
        files += (ROOT / "src").glob("*/*.cs")
        for path in files:
            # The plugin's identifier stays, so players keep their settings, and the
            # repository address stays until the repository itself is renamed.
            text = path.read_text(encoding="utf-8").replace("kepa.silksong.guide", "")
            text = text.replace("kcuevasb/corniguide", "")
            self.assertNotIn("kepa", text.lower(), path.name)
            self.assertNotIn("corniguide", text.lower(), path.name)

    def test_the_download_and_the_plugin_take_the_new_name(self):
        self.assertEqual(f"Shakraguide-{version()}.zip", zip_name())
        source = (ROOT / "src" / "Guide.Plugin" / "Plugin.cs").read_text(encoding="utf-8")
        self.assertIn('[BepInPlugin("kepa.silksong.guide", "Shakraguide",', source)


if __name__ == "__main__":
    unittest.main()
