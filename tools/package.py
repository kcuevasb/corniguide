"""Build the downloadable zip: unpack it into the game folder.

Usage: py tools/package.py   (needs Local.props, like any build of the plugin)
"""
import pathlib
import re
import subprocess
import zipfile

ROOT = pathlib.Path(__file__).resolve().parents[1]
FOLDER = "BepInEx/plugins/SilksongGuide/"
# Build outputs by name: the game's own libraries must never ship.
BINARIES = ("SilksongGuide.dll", "Guide.Core.dll")
DATA = ("graph.json", "objectives.json", "save_events.json", "collectibles.json", "fish.json", "passages.json", "NOTICE.md")


def version():
    source = (ROOT / "src" / "Guide.Plugin" / "Plugin.cs").read_text(encoding="utf-8")
    return re.search(r'\[BepInPlugin\([^)]*"([\d.]+)"\)\]', source).group(1)


def zip_name():
    return f"Shakraguide-{version()}.zip"


def package(build, target):
    files = [(build / name, FOLDER + name) for name in BINARIES]
    files += [(ROOT / "data" / name, FOLDER + name) for name in DATA]
    files += [(png, FOLDER + "art/" + png.name) for png in sorted((ROOT / "art").glob("*.png"))]
    for path, _ in files[:len(BINARIES)]:
        if re.search(rb"[\\/]Users[\\/]", path.read_bytes()):
            raise ValueError(f"{path.name} names a user folder; build without debug symbols")
    target.parent.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED) as archive:
        for path, name in files:
            archive.write(path, name)
    return target


def main():
    # Debug symbols would put this machine's folders inside the binaries.
    subprocess.run(["dotnet", "build", str(ROOT / "src" / "Guide.Plugin"), "-c", "Release", "--no-incremental",
                    "-p:DebugType=none", "-p:DebugSymbols=false", "-p:PluginDeployDir="], check=True)
    build = ROOT / "src" / "Guide.Plugin" / "bin" / "Release" / "netstandard2.1"
    print("package written to", package(build, ROOT / "dist" / zip_name()))


if __name__ == "__main__":
    main()
