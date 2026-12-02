"""Dump the objects whose state the game keeps in the save, from the installed game's rooms.

Usage: python tools/dump_saved_objects.py GAME_AA_FOLDER OUTPUT_JSON
GAME_AA_FOLDER is ..._Data/StreamingAssets/aa/StandaloneWindows64. Needs UnityPy 1.25.4
(developers only; use a virtual environment). The dump describes the game: do not commit it.
"""
import json, pathlib, sys, warnings
from concurrent.futures import ProcessPoolExecutor
import UnityPy

UnityPy.config.FALLBACK_UNITY_VERSION = "6000.0.50f1"


def rotate(q, v):
    x, y, z, w = q.x, q.y, q.z, q.w
    tx, ty, tz = 2 * (y * v[2] - z * v[1]), 2 * (z * v[0] - x * v[2]), 2 * (x * v[1] - y * v[0])
    return (v[0] + w * tx + y * tz - z * ty,
            v[1] + w * ty + z * tx - x * tz,
            v[2] + w * tz + x * ty - y * tx)


def world(transform):
    p = transform.m_LocalPosition
    point, path = (p.x, p.y, p.z), []
    parent = transform.m_Father
    while parent:
        t = parent.read()
        s, o = t.m_LocalScale, t.m_LocalPosition
        r = rotate(t.m_LocalRotation, (point[0] * s.x, point[1] * s.y, point[2] * s.z))
        point = (r[0] + o.x, r[1] + o.y, r[2] + o.z)
        path.append(t.m_GameObject.read().m_Name)
        parent = t.m_Father
    return point, "/".join(reversed(path))


def scan(args):
    bundle, scripts = args
    warnings.simplefilter("ignore")
    rows, errors = [], 0
    env = UnityPy.load(bundle, scripts)
    for obj in env.objects:
        if obj.type.name != "MonoBehaviour":
            continue
        try:
            mb = obj.read(check_read=False)
            kind = mb.m_Script.read().m_ClassName
            if kind not in ("PersistentBoolItem", "PersistentIntItem"):
                continue
            data = obj.read_typetree()["itemData"]
            go = mb.m_GameObject.read()
            components, transform = [], None
            for pair in go.m_Component:
                part = pair.component
                name = part.type.name
                part = part.deref().read(check_read=False)

                if name in ("Transform", "RectTransform"):
                    transform = part
                elif name == "MonoBehaviour":
                    components.append(part.m_Script.read().m_ClassName)
                else:
                    components.append(name)
            (x, y, _), path = world(transform)
            rows.append({"bundle": pathlib.Path(bundle).stem, "type": kind, "name": go.m_Name, "path": path,
                         "id": data["ID"], "scene": data["SceneName"], "semi": bool(data["IsSemiPersistent"]),
                         "x": round(x, 2), "y": round(y, 2), "components": sorted(set(components))})
        except Exception:
            errors += 1
    return rows, errors


if __name__ == "__main__":
    root, out = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2])
    scripts = str(next(root.glob("*_monoscripts.bundle")))
    bundles = sorted((root / "scenes_scenes_scenes").glob("*.bundle"))
    rows, errors, failed = [], 0, []
    with ProcessPoolExecutor(6) as pool:
        futures = [(b, pool.submit(scan, (str(b), scripts))) for b in bundles]
        for bundle, future in futures:
            try:
                found, bad = future.result()
                rows += found
                errors += bad
            except Exception as error:
                failed.append(f"{bundle.name}: {type(error).__name__}")
    out.write_text(json.dumps(rows), encoding="utf-8")
    print(f"bundles={len(bundles)} items={len(rows)} object_errors={errors} failed={failed[:5]}")
