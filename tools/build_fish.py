"""Build data/fish.json: the fish the game lets the player catch.

Usage: py tools/build_fish.py FISH_ITEMS_JSON
FISH_ITEMS_JSON maps each "Reelbug ..." inventory item to its name and description text keys,
read from the game's item definitions (the same way tools/dump_pickups.py reads them).
Only technical ids and text keys are kept; the names themselves are read from the game
while it runs, in the language it is set to. The dump describes the game: do not commit it.
"""
import json
import pathlib
import sys

ROOT = pathlib.Path(__file__).resolve().parents[1]


def fish(items):
    """The fish among the items: every "Reelbug" except the memento, by id."""
    found = []
    for name, (display, _description) in items.items():
        if name.startswith("Reelbug ") and name != "Reelbug Memento":
            found.append({"id": name, "sheet": display["Sheet"], "key": display["Key"]})
    return sorted(found, key=lambda entry: entry["id"])


def main(path):
    items = json.loads(pathlib.Path(path).read_text(encoding="utf-8"))
    data = {"fish": fish(items)}
    (ROOT / "data" / "fish.json").write_text(json.dumps(data, indent=1) + "\n", encoding="utf-8")
    print(len(data["fish"]), "fish")


if __name__ == "__main__":
    main(sys.argv[1])
