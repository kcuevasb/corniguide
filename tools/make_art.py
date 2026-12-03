"""Draw the mod's own art as PNG files. No game assets are used.

Usage: py tools/make_art.py
"""
import math
import pathlib
import re
import tempfile

from PIL import Image, ImageDraw

import arrows

ROOT = pathlib.Path(__file__).resolve().parents[1]
SUPERSAMPLE = 4

DARK = "#0b0b0f"
WHITE = "#eef3f6"
SILK = "#d13642"
EMBLEM_RED = "#e0525f"
CLOTH = "#4a121b"


def subpaths(data):
    """Split SVG-like path data (M L C Z, h v l V) into (points, closed) lists."""
    tokens = re.findall(r"[MLCZhvlVz]|-?\d+(?:\.\d+)?", data)
    paths, points, at, command, i = [], [], (0.0, 0.0), None, 0

    def take(count):
        nonlocal i
        values = [float(t) for t in tokens[i:i + count]]
        i += count
        return values

    while i < len(tokens):
        if tokens[i].isalpha():
            command = tokens[i]
            i += 1
        if command in "Zz":
            paths.append((points, True))
            points = []
            continue
        if command == "M":
            if points:
                paths.append((points, False))
            at = tuple(take(2))
            points, command = [at], "L"
            continue
        if not points:
            points = [at]
        if command == "L":
            at = tuple(take(2))
        elif command == "l":
            dx, dy = take(2)
            at = (at[0] + dx, at[1] + dy)
        elif command == "h":
            at = (at[0] + take(1)[0], at[1])
        elif command == "v":
            at = (at[0], at[1] + take(1)[0])
        elif command == "V":
            at = (at[0], take(1)[0])
        elif command == "C":
            x1, y1, x2, y2, x3, y3 = take(6)
            x0, y0 = at
            for step in range(1, 25):
                t = step / 24
                u = 1 - t
                points.append((u ** 3 * x0 + 3 * u * u * t * x1 + 3 * u * t * t * x2 + t ** 3 * x3,
                               u ** 3 * y0 + 3 * u * u * t * y1 + 3 * u * t * t * y2 + t ** 3 * y3))
            at = (x3, y3)
            continue
        points.append(at)
    if points:
        paths.append((points, False))
    return paths


class Canvas:
    """Draws in art units; saved at `scale` pixels per unit with smooth edges."""

    def __init__(self, left, top, width, height, scale):
        self.left, self.top = left, top
        self.size = (width * scale, height * scale)
        self.scale = scale * SUPERSAMPLE
        self.image = Image.new("RGBA", (width * self.scale, height * self.scale), (0, 0, 0, 0))
        self.draw = ImageDraw.Draw(self.image)

    def at(self, point):
        return ((point[0] - self.left) * self.scale, (point[1] - self.top) * self.scale)

    def line(self, points, width, colour):
        pixels = [self.at(p) for p in points]
        thickness = max(1, round(width * self.scale))
        self.draw.line(pixels, fill=colour, width=thickness, joint="curve")
        radius = thickness / 2
        for x, y in (pixels[0], pixels[-1]):
            self.draw.ellipse([x - radius, y - radius, x + radius, y + radius], fill=colour)

    def fill(self, points, colour):
        self.draw.polygon([self.at(p) for p in points], fill=colour)

    def stroke(self, data, width, colour):
        for points, closed in subpaths(data):
            self.line(points + points[:1] if closed else points, width, colour)

    def circle(self, centre, radius, width=None, colour=WHITE, fill=None):
        outer = radius + (width or 0) / 2
        x, y = self.at((centre[0] - outer, centre[1] - outer))
        side = 2 * outer * self.scale
        self.draw.ellipse([x, y, x + side, y + side], fill=fill,
                          outline=colour if width else None,
                          width=round(width * self.scale) if width else 0)

    def save(self, path):
        self.image.resize(self.size, Image.LANCZOS).save(path)


def needle(path):
    canvas = Canvas(-96, -16, 192, 32, 4)
    ring = (-65, 0)
    outline = [(92, 0), (-22, -7), (-34, -2.4), (-59, -2.4), (-59, 2.4), (-34, 2.4), (-22, 7)]
    canvas.circle(ring, 6, 5.4, DARK)
    canvas.line(outline + outline[:1], 2.6, DARK)
    canvas.fill([(92, 0), (-22, -7), (-34, -2.4), (-59, -2.4), (-59, 0)], "#f6f9fa")
    canvas.fill([(92, 0), (-22, 7), (-34, 2.4), (-59, 2.4), (-59, 0)], "#aab6bd")
    canvas.line([(-30, 0), (70, 0)], 0.8, "#6f7c84")
    canvas.circle(ring, 6, 2.8, "#e9eef0")
    # Three even wraps on the rear metal only.
    for degrees in (135, 180, 225):
        angle = math.radians(degrees)
        ends = [(ring[0] + math.cos(angle) * r, ring[1] + math.sin(angle) * r) for r in (4.4, 7.6)]
        canvas.line(ends, 2.7, DARK)
        canvas.line(ends, 1.8, SILK)
    canvas.save(path)


def flourish(path):
    canvas = Canvas(-100, -12, 200, 24, 4)
    right = ("M9 0 C22 9 34 -5 55 1 C72 6 88 7 96 -1 C101 -7 91 -10 89 -4"
             " M9 0 C12 -8 18 -9 22 -6")
    for points, _ in subpaths(right):
        canvas.line(points, 1.6, WHITE)
        canvas.line([(-x, y) for x, y in points], 1.6, WHITE)
    canvas.circle((0, 0), 6, 1.6)
    canvas.stroke("M-4 -1 h8 M-4 2 h8", 1, WHITE)
    canvas.save(path)


# Each emblem: path data and circles (centre, radius).
EMBLEMS = {
    "boss": ("M-6 -4 C-14 -8 -14 -16 -9 -18 C-10 -12 -6 -10 -3 -7"
             " M6 -4 C14 -8 14 -16 9 -18 C10 -12 6 -10 3 -7"
             " M-8 -4 C-4 -9 4 -9 8 -4 C9 5 4 12 0 13 C-4 12 -9 5 -8 -4 Z"
             " M-4 1 l2 3 M4 1 l-2 3", []),
    "bell": ("M-12 8 C-7 6 -8 -2 -7 -6 C-5 -13 5 -13 7 -6 C8 -2 7 6 12 8 Z"
             " M0 -12 v-5 M-4 -17 h8", [((0, 13), 2.4)]),
    "ability": ("M0 -17 L4 -4 L15 0 L4 4 L0 17 L-4 4 L-15 0 L-4 -4 Z", [((0, 0), 2.6)]),
    "lever": ("M-12 12 h24 M-7 12 C-7 4 7 4 7 12 M0 6 L10 -11", [((11, -13), 3.4)]),
    "lock": ("M0 -4 V15 M0 9 h6 M0 14 h5", [((0, -10), 6)]),
}


def emblem(kind, path):
    canvas = Canvas(-20, -20, 40, 40, 16)
    canvas.size = (128, 128)
    data, circles = EMBLEMS[kind]
    canvas.stroke(data, 2, EMBLEM_RED)
    for centre, radius in circles:
        canvas.circle(centre, radius, 2, EMBLEM_RED)
    canvas.save(path)


def banner(path):
    canvas = Canvas(460, 428, 212, 340, 3)
    canvas.stroke("M510 458 C530 442 552 434 566 434 C580 434 602 442 622 458", 0.9, WHITE)
    canvas.circle((566, 434), 3.4, 1.6)
    cloth = subpaths("M492 462 L640 462 L640 700 C628 694 616 700 608 712 C596 706 578 716 566 740"
                     " C554 716 536 706 524 712 C516 700 504 694 492 700 Z")[0][0]
    canvas.fill(cloth, CLOTH)
    canvas.line(cloth + cloth[:1], 2, DARK)
    canvas.stroke("M500 470 L632 470 L632 692 C620 690 610 696 604 702 C590 700 576 710 566 724"
                  " C556 710 542 700 528 702 C522 696 512 690 500 692 Z", 0.9, WHITE)
    canvas.line([(478, 461), (654, 461)], 3.6, "#c9d2d6")
    canvas.fill([(478, 461), (469, 455), (463, 461), (469, 467)], WHITE)
    canvas.fill([(654, 461), (663, 455), (669, 461), (663, 467)], WHITE)
    canvas.stroke("M504 488 C504 476 516 474 520 480 M628 488 C628 476 616 474 612 480", 1, WHITE)
    canvas.circle((566, 508), 24, 1.2, WHITE, fill="#0e0809")
    canvas.line([(566, 740), (566, 754)], 1, WHITE)
    canvas.fill([(566, 752), (571, 761), (566, 766), (561, 761)], WHITE)
    canvas.save(path)


def logo(path):
    """Title mark: a fan-drawn head with curled antennae, in homage to Shakra.

    White, solid and compact, to weigh as much as the studio mark it sits beside.
    """
    canvas = Canvas(0, 0, 124, 134, 2)
    white, clear = "#ffffff", (0, 0, 0, 0)

    def shape(data):
        """A path drawn around a middle line at x 440, turned into logo units."""
        return [((x - 440) / 6.8 + 62, (y + 135) / 6.8 + 3) for x, y in subpaths(data)[0][0]]

    def both(points):
        return points, [(124 - x, y) for x, y in points]

    # Antennae: out of the horn, down each side, ending in a small curl.
    antenna = shape("M362 160 C320 90 270 45 232 55 C190 68 176 140 180 230 C184 330 198 420 226 500"
                    " C248 562 284 590 284 636 C284 688 244 712 204 702 C164 692 144 656 158 626"
                    " C170 598 208 596 224 618 C234 636 224 654 206 654")
    for points in both(antenna):
        total = len(points)
        # Thinner towards its end, so the curl stays open.
        widths = [5.4 - 2.4 * max(0, i / total - 0.55) / 0.45 for i in range(total)]
        for i in range(total - 1):
            canvas.line(points[i:i + 2], widths[i], white)
        # Wide lines leave nicks at their joints; round each one off.
        for point, width in zip(points, widths):
            canvas.circle(point, width / 2, fill=white)
        canvas.circle(points[-1], 2.1, fill=white)

    # The mask: a long horn, a sharp corner at each side and a pointed chin.
    canvas.fill(shape("M440 -128 C446 40 500 224 650 230 C646 330 628 420 586 490 C546 550 494 590 440 610"
                      " C386 590 334 550 294 490 C252 420 234 330 230 230 C380 224 434 40 440 -128 Z"), white)
    # Eyes: drawing with a clear colour cuts them through the mask.
    eye = "M302 404 C328 452 362 496 402 536 C372 550 342 532 324 496 C308 464 300 434 302 404 Z"
    for points in both(shape(eye)):
        canvas.fill(points, clear)
    canvas.save(path)


# The name as line art, so no font is needed: each letter's path and width.
GLYPHS = {
    "C": ("M60 20 C50 4 38 0 30 0 C10 0 0 22 0 55 C0 88 10 110 30 110 C38 110 50 106 60 90", 60),
    "O": ("M33 0 C10 0 0 22 0 55 C0 88 10 110 33 110 C56 110 66 88 66 55 C66 22 56 0 33 0", 66),
    "R": ("M0 110 V0 C78 -4 78 66 0 62 M26 62 L60 110", 60),
    "N": ("M0 110 V0 L62 110 V0", 62),
    "I": ("M0 0 V110", 0),
    "G": ("M60 20 C50 4 38 0 30 0 C10 0 0 22 0 55 C0 88 10 110 32 110 C48 110 60 98 62 85 V62 h-26", 62),
    "U": ("M0 0 V72 C0 122 62 122 62 72 V0", 62),
    "D": ("M0 0 V110 h18 C74 110 74 0 18 0 h-18", 60),
    "E": ("M50 0 h-50 v110 h50 M0 55 h40", 50),
    "S": ("M56 16 C48 4 38 0 29 0 C12 0 2 10 2 27 C2 45 16 51 30 55 C48 60 58 68 58 83 "
          "C58 100 46 110 30 110 C18 110 8 106 0 94", 58),
    "H": ("M0 0 V110 M62 0 V110 M0 55 L62 55", 62),
    "A": ("M0 110 L31 0 L62 110 M13 70 L49 70", 62),
    "K": ("M0 0 V110 M58 0 L0 66 M20 46 L60 110", 60),
}
NAME = "SHAKRAGUIDE"


def readme_banner(path):
    """Header of the README: the head, the name, the needle and its silk."""
    canvas = Canvas(0, 0, 1200, 340, 1)
    canvas.draw.rounded_rectangle([0, 0, canvas.image.width - 1, canvas.image.height - 1],
                                  radius=24 * canvas.scale, fill=DARK)
    left, top, size, gap = 366, 123, 0.55, 22
    for letter in NAME:
        data, width = GLYPHS[letter]
        for points, _ in subpaths(data):
            placed = [(left + x * size, top + y * size) for x, y in points]
            canvas.line(placed, 8, WHITE)
            # Wide polylines leave nicks at their joints; round each one off.
            for point in placed:
                canvas.circle(point, 4, fill=WHITE)
        left += (width + gap) * size
    # Silk from the needle's ring back to the head.
    canvas.stroke("M852 140 C826 262 700 300 570 274 C450 250 360 312 262 286", 3, SILK)
    card = canvas.image.resize(canvas.size, Image.LANCZOS)

    with tempfile.TemporaryDirectory() as folder:
        def paste(draw, size, at):
            piece = pathlib.Path(folder) / "piece.png"
            draw(piece)
            with Image.open(piece) as image:
                card.alpha_composite(image.convert("RGBA").resize(size, Image.LANCZOS), at)

        paste(logo, (204, 220), (82, 62))
        paste(flourish, (440, 53), (363, 207))
        paste(needle, (384, 64), (790, 108))
    card.save(path)


def build(folder):
    folder.mkdir(parents=True, exist_ok=True)
    arrows.build(folder)
    flourish(folder / "flourish.png")
    banner(folder / "banner.png")
    logo(folder / "logo.png")
    for kind in EMBLEMS:
        emblem(kind, folder / f"emblem_{kind}.png")


if __name__ == "__main__":
    build(ROOT / "art")
    (ROOT / "docs").mkdir(exist_ok=True)
    readme_banner(ROOT / "docs" / "banner.png")
    print("art written to", ROOT / "art", "and", ROOT / "docs" / "banner.png")
