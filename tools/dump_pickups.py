"""Dump the things the player can pick up in the installed game's rooms, with what each one is.

Usage: python tools/dump_pickups.py GAME_AA_FOLDER OUTPUT_JSON
GAME_AA_FOLDER is ..._Data/StreamingAssets/aa/StandaloneWindows64. Needs UnityPy 1.25.4
(developers only; use a virtual environment). The dump describes the game: do not commit it.

Each pickup names the item it gives by a reference into the game's item definitions, so the
definitions are read first. Rows hold the room, the object's name and place, the item's kind
and name, and the saved object that remembers it (name and id as the game stores them).
"""
import json
import pathlib
import sys
import warnings
from concurrent.futures import ProcessPoolExecutor

import UnityPy

UnityPy.config.FALLBACK_UNITY_VERSION = "6000.0.50f1"

sys.path.insert(0, str(pathlib.Path(__file__).parent))
from dump_saved_objects import world  # noqa: E402


def definitions(root, scripts):
    """Every scripted object of the game's data bundles, by the id a reference points at."""
    table = {}
    for path in (root / "dataassets_assets_assets").rglob("*.bundle"):
        env = UnityPy.load(str(path), scripts)
        for obj in env.objects:
            if obj.type.name != "MonoBehaviour":
                continue
            try:
                mb = obj.read(check_read=False)
                table[obj.path_id] = (mb.m_Script.read().m_ClassName, mb.m_Name)
            except Exception:
                continue
    return table


def scan(args):
    bundle, scripts, table = args
    warnings.simplefilter("ignore")
    rows, errors = [], 0
    env = UnityPy.load(bundle, scripts)
    objects = {obj.path_id: obj for obj in env.objects}
    for obj in env.objects:
        if obj.type.name != "MonoBehaviour":
            continue
        try:
            mb = obj.read(check_read=False)
            if mb.m_Script.read().m_ClassName != "CollectableItemPickup":
                continue
            tree = obj.read_typetree()
            kind, name = table.get(tree["item"]["m_PathID"], ("?", "?"))
            saved = objects.get(tree["persistent"]["m_PathID"])
            data = saved.read_typetree()["itemData"] if saved is not None else None
            go = mb.m_GameObject.read()
            transform = next(pair.component.deref().read(check_read=False) for pair in go.m_Component
                             if pair.component.type.name in ("Transform", "RectTransform"))
            (x, y, _), path = world(transform)
            rows.append({"bundle": pathlib.Path(bundle).stem, "name": go.m_Name, "path": path,
                         "x": round(x, 2), "y": round(y, 2), "item": name, "kind": kind,
                         "id": data["ID"] if data else None, "scene": data["SceneName"] if data else None})
        except Exception:
            errors += 1
    return rows, errors


if __name__ == "__main__":
    root, out = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2])
    scripts = str(next(root.glob("*_monoscripts.bundle")))
    table = definitions(root, scripts)
    bundles = sorted((root / "scenes_scenes_scenes").glob("*.bundle"))
    rows, errors, failed = [], 0, []
    with ProcessPoolExecutor(6) as pool:
        futures = [(b, pool.submit(scan, (str(b), scripts, table))) for b in bundles]
        for bundle, future in futures:
            try:
                found, bad = future.result()
                rows += found
                errors += bad
            except Exception as error:
                failed.append(f"{bundle.name}: {type(error).__name__}")
    out.write_text(json.dumps(rows), encoding="utf-8")
    print(f"definitions={len(table)} pickups={len(rows)} object_errors={errors} failed={failed[:5]}")
