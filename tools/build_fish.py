"""Build data/fish.json: the fish the game lets the player catch.

Usage: py tools/build_fish.py FISH_JSON
FISH_JSON is the output of tools/dump_fish.py: each "Reelbug ..." item with the text key of its
name and of the hint the game gives about where it lives, and the game's own region for it.
Only technical ids, text keys, the game's region names and the fan guide's zone and lure are kept; the names themselves are read from the game
while it runs, in the language it is set to. The dump describes the game: do not commit it.
"""
import json
import pathlib
import sys

ROOT = pathlib.Path(__file__).resolve().parents[1]

# Where each fish is caught and with which lure, from a fan guide (sea-of-sorrow.com/fish-locations)
# read on 2026-12-12 and tied to the game's items by the names the game shows the player.
# The zone is the guide's own name for it. Several entries rest on a single source in the guide, and
# a few (Bone Worm, Cucumber, Muckbaby) were paired with their names by elimination.
ZONES = {
    "Reelbug Angel": ("High Halls", "standard"),
    "Reelbug Blue Jelly": ("Drowned Depths", "lifeblood"),
    "Reelbug Blue Prawn": ("Storm Cursed Gamorga", "lifeblood"),
    "Reelbug Blue Tock": ("Storm Cursed Gamorga", "lifeblood"),
    "Reelbug Bone Basic": ("The Marrow", "lava"),
    "Reelbug Bone Urchin": ("Far Fields", "standard"),
    "Reelbug Bone Worm": ("The Marrow", "lava"),
    "Reelbug Bone Worm Tiny": ("The Marrow", "lava"),
    "Reelbug Cauldron Bug": ("Underworks", "standard"),
    "Reelbug Chunky": ("Greymoor", "standard"),
    "Reelbug Cloverleaf": ("Memorium", "standard"),
    "Reelbug Coralnut": ("The Slab", "standard"),
    "Reelbug Cucumber": ("Saltbreak Manor", "standard"),
    "Reelbug Deep Fly": ("Drowned Depths", "standard"),
    "Reelbug Deep Jelly": ("Storm Cursed Gamorga", "lifeblood"),
    "Reelbug Deep Worm": ("Drowned Depths", "lifeblood"),
    "Reelbug Dragonfly": ("Moss Grotto", "standard"),
    "Reelbug Flit": ("Saltbreak Manor", "standard"),
    "Reelbug Gold Spindle": ("High Halls", "standard"),
    "Reelbug Goldsack": ("Bilewater", "standard"),
    "Reelbug Gourd": ("Putrified Ducts", "standard"),
    "Reelbug Grand Iceflake": ("Mount Fay", "standard"),
    "Reelbug Grand Jelly": ("Drowned Depths", "lifeblood"),
    "Reelbug Greyrag": ("Greymoor", "standard"),
    "Reelbug Hermit Basic": ("Sharpshoal Reef", "standard"),
    "Reelbug Hermit Pod": ("Sharpshoal Reef", "standard"),
    "Reelbug Hermit Point": ("Sharpshoal Reef", "standard"),
    "Reelbug Iceflake": ("Mount Fay", "standard"),
    "Reelbug Iceshard": ("Mount Fay", "standard"),
    "Reelbug Jelly": ("Drowned Depths", "standard"),
    "Reelbug Kelp Jelly": ("Drowned Depths", "standard"),
    "Reelbug Kite": ("Shellwood", "standard"),
    "Reelbug Long Kite": ("Putrified Ducts", "standard"),
    "Reelbug Mosquito Larva": ("Bilewater", "standard"),
    "Reelbug Mosquito Spit Larva": ("Putrified Ducts", "standard"),
    "Reelbug Moss": ("Moss Grotto", "standard"),
    "Reelbug Muckbaby": ("Bilewater", "standard"),
    "Reelbug Mucklip": ("Bilewater", "standard"),
    "Reelbug Pondskater": ("Shellwood", "standard"),
    "Reelbug Prawn Baby": ("Saltbreak Manor", "standard"),
    "Reelbug Red Crab": ("The Pillars", "standard"),
    "Reelbug Redleaf": ("Greymoor", "standard"),
    "Reelbug Redwing": ("Putrified Ducts", "standard"),
    "Reelbug Rock": ("The Marrow", "lava"),
    "Reelbug Rock Glow": ("Deep Docks", "lava"),
    "Reelbug Sail": ("Far Fields", "standard"),
    "Reelbug Scuttler": ("Shellwood", "standard"),
    "Reelbug Sea Crab": ("Clambite Cove", "standard"),
    "Reelbug Sea Slug": ("Drowned Depths", "standard"),
    "Reelbug Seahorse": ("Drowned Depths", "standard"),
    "Reelbug Servitor": ("Weavenest Atla", "standard"),
    "Reelbug Shardswimmer": ("Far Fields", "lava"),
    "Reelbug Spindle": ("The Pillars", "standard"),
    "Reelbug Stick Insect": ("Shellwood", "standard"),
    "Reelbug Swamp Worm": ("Bilewater", "standard"),
    "Reelbug Tar Slug": ("Deep Docks", "lava"),
    "Reelbug Urchin": ("The Salty Shell", "standard"),
    "Reelbug White Flit": ("Putrified Ducts", "standard"),
    "Reelbug Wispcroak": ("Wisp Thicket", "standard"),
    "Reelbug Worm": ("Drowned Depths", "standard"),
}


def fish(items):
    """The fish among the items: every "Reelbug" except the memento, by id."""
    found = []
    for name, info in items.items():
        if name.startswith("Reelbug ") and name != "Reelbug Memento":
            zone, lure = ZONES.get(name, ("", ""))
            found.append({"id": name, "sheet": info["name"][0], "key": info["name"][1], "zone": zone, "lure": lure,
                          "region": info["region"], "hintSheet": info["hint"][0], "hintKey": info["hint"][1]})
    return sorted(found, key=lambda entry: entry["id"])


def main(path):
    items = json.loads(pathlib.Path(path).read_text(encoding="utf-8"))
    data = {"fish": fish(items)}
    (ROOT / "data" / "fish.json").write_text(json.dumps(data, indent=1) + "\n", encoding="utf-8")
    print(len(data["fish"]), "fish")


if __name__ == "__main__":
    main(sys.argv[1])
