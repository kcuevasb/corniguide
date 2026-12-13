"""Dump the game's fish with the text keys of their names, descriptions and region hints.

Usage: python tools/dump_fish.py GAME_AA_FOLDER OUTPUT_JSON
GAME_AA_FOLDER is ..._Data/StreamingAssets/aa/StandaloneWindows64. Needs UnityPy 1.25.4
(developers only; use a virtual environment). The dump describes the game: do not commit it.

Each fish item names its region (the game's own hint about where it lives) by a reference, so
the regions are read first. Output: {"Reelbug X": {"name": [sheet, key], "hint": [sheet, key],
"region": "Moss"}, ...}.
"""
import json
import pathlib
import sys
import warnings

import UnityPy

UnityPy.config.FALLBACK_UNITY_VERSION = "6000.0.50f1"


def main(folder, output):
    warnings.simplefilter("ignore")
    root = pathlib.Path(folder)
    scripts = str(next(root.glob("*_monoscripts.bundle")))
    regions, fish = {}, []
    for path in (root / "dataassets_assets_assets").rglob("*.bundle"):
        for obj in UnityPy.load(str(path), scripts).objects:
            if obj.type.name != "MonoBehaviour":
                continue
            try:
                mb = obj.read(check_read=False)
                kind = mb.m_Script.read().m_ClassName
                if kind == "ReelbugRegion":
                    tree = obj.read_typetree()
                    regions[obj.path_id] = (mb.m_Name, tree["hintDescription"])
                elif kind == "CollectableItemReelbug":
                    fish.append(obj.read_typetree())
            except Exception:
                continue
    result = {}
    for tree in fish:
        name, hint = regions.get(tree["region"]["m_PathID"], ("", {"Sheet": "", "Key": ""}))
        result[tree["m_Name"]] = {
            "name": [tree["displayName"]["Sheet"], tree["displayName"]["Key"]],
            "hint": [hint["Sheet"], hint["Key"]],
            "region": name,
        }
    pathlib.Path(output).write_text(json.dumps(result, indent=1), encoding="utf-8")
    print(len(result), "fish,", len(regions), "regions")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
