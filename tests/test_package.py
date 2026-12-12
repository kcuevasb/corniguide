import pathlib
import sys
import tempfile
import unittest
import zipfile

ROOT = pathlib.Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "tools"))

from package import package, version  # noqa: E402

PLUGIN = "BepInEx/plugins/SilksongGuide/"


class PackageTests(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.folder = pathlib.Path(folder.name)
        self.build = self.folder / "build"
        self.build.mkdir()
        for name in ("SilksongGuide.dll", "Guide.Core.dll", "UnityEngine.dll"):
            (self.build / name).write_bytes(b"binary")

    def test_zip_unpacks_into_the_game_folder_with_only_the_mod(self):
        target = package(self.build, self.folder / "out.zip")
        with zipfile.ZipFile(target) as archive:
            names = set(archive.namelist())
        art = {PLUGIN + "art/" + png.name for png in (ROOT / "art").glob("*.png")}
        self.assertEqual(names, art | {PLUGIN + name for name in (
            "SilksongGuide.dll", "Guide.Core.dll", "graph.json", "objectives.json", "save_events.json", "collectibles.json", "fish.json", "passages.json", "NOTICE.md")})

    def test_a_binary_naming_a_user_folder_is_refused(self):
        (self.build / "SilksongGuide.dll").write_bytes(b"x C:\\Users\\someone\\a.pdb")
        with self.assertRaises(ValueError):
            package(self.build, self.folder / "out.zip")
        self.assertFalse((self.folder / "out.zip").exists())

    def test_version_comes_from_the_plugin(self):
        self.assertRegex(version(), r"^\d+\.\d+\.\d+$")


if __name__ == "__main__":
    unittest.main()
