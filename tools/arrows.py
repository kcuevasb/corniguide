"""Hornet's needle at its five levels and the mouse cursor, tip to the right and up-left.

Drawn by eye to look like the game's; nothing is traced or copied. Run through make_art.py.
"""
import math

from PIL import Image, ImageChops

from paint import Art, curve, smooth

RING = (-80.7, 0)
SHAFT = smooth([(-75.4, -1.6, 1), (-52, -1.15), (-32, -1.25), (-26.4, -2.8), (-23, -5), (-19.8, -7.5, 1),
                (-19.8, 7.7, 1), (-23, 5), (-26.4, 2.8), (-32, 1.35), (-52, 1.35), (-75.4, 1.8, 1)])
BLADE = [(-19.8, -7.5), (81, 0), (-19.8, 7.7)]
FLARE = [(-30, -9), (-19.8, -9), (-19.8, 9), (-30, 9)]

# ramp: along the blade from guard to tip, for the upper and the lower face
LOOKS = [
    {"top": ["#8e8785", "#a19a97", "#c2bbb7"], "low": ["#676160", "#7a7472", "#a9a29f"], "flare": "#5b5455",
     "metal": ["#a8a1a0", "#827b7a"], "glint": "#cfc8c4", "comb": None},
    {"top": ["#ab9ea3", "#d3c6c9", "#fdf3f1"], "low": ["#978a91", "#b3a5ab", "#e9dcdd"], "flare": "#675862",
     "metal": ["#eadde0", "#a8999f"], "glint": "#ffffff", "comb": None},
    {"top": ["#554e50", "#9c9394", "#fff6f3"], "low": ["#141112", "#2a2527", "#8d8486"], "flare": "#262123",
     "metal": ["#a99fa1", "#1f1b1c"], "glint": "#ffffff", "comb": None},
    {"top": ["#815a45", "#c7ad98", "#fff7e6"], "low": ["#150e0a", "#2a1a14", "#80503f"], "flare": "#2a1d13",
     "metal": ["#9c826f", "#1f140d"], "glint": "#fff0d8", "comb": "#f3e3cc"},
    {"top": ["#d4d4d7", "#f6f6f7", "#ffffff"], "low": ["#28282c", "#4e4e54", "#dcdce0"], "flare": "#333337",
     "metal": ["#f2f2f4", "#55555a"], "glint": "#ffffff", "comb": "#ffffff"},
]


def ramp(colours):
    return list(zip((0, 0.45, 1), colours))


def half(art, top):
    return art.shape([(-96, -20 if top else 0), (96, -20 if top else 0), (96, 0 if top else 20), (-96, 0 if top else 20)])


def line(art, mask, points, widths, colour, opacity=1.0, blur=0.0):
    art.fill(art.stroke(points, widths), colour, clip=mask, opacity=opacity, blur=blur)


def honeycomb(art, mask, colour, opacity):
    size = 2.05
    comb = art.blank()
    for column in range(-30, 32):
        x = column * size * 1.5
        for row in range(-4, 5):
            y = row * size * math.sqrt(3) + (column % 2) * size * math.sqrt(3) / 2
            corners = [(x + size * 0.96 * math.cos(math.radians(60 * i)),
                        y + size * 0.96 * math.sin(math.radians(60 * i))) for i in range(7)]
            if -92 < x < 80:
                comb = ImageChops.lighter(comb, art.stroke(corners, [0.42, 0.42]))
    fade = art.blank()
    art_x = lambda x: round(art.at((x, 0))[0])
    strip = Image.new("L", (art.full[0], 1))
    for pixel in range(art.full[0]):
        t = min(1, max(0, (pixel - art_x(-5)) / (art_x(55) - art_x(-5))))
        strip.putpixel((pixel, 0), round(255 * (1 - 0.85 * t)))
    fade = strip.resize(art.full)
    art.fill(ImageChops.multiply(comb, fade), colour, clip=mask, opacity=opacity)


def needle(art, level):
    look = LOOKS[level]
    ring = art.circle(RING, 6.4, hole=4.7)
    shaft = art.shape(SHAFT)
    blade = art.shape(BLADE)
    whole = ImageChops.lighter(ImageChops.lighter(ring, shaft), blade)
    art.base(whole, outline=1.1, shadow=1.6, point=[(71, -1.9), (88, 0), (71, 1.9)])

    light, shade = look["metal"]
    art.gradient(shaft, -2, 2, [(0, shade), (0.35, light), (0.55, light), (1, shade)], vertical=True)
    art.fill(shaft, look["flare"], clip=art.shape(FLARE), opacity=0.8)
    art.gradient(blade, -20, 81, ramp(look["top"]), clip=half(art, True))
    art.gradient(blade, -20, 81, ramp(look["low"]), clip=half(art, False))
    art.gradient(ring, -6.5, 6.5, [(0, light), (0.5, shade), (1, light)], vertical=True)
    line(art, ring, curve([(-86.3, 0.4), (-85, -3.6), (-80.7, -5.6), (-76.8, -4.1)]), [0.3, 0.8, 0.3], look["glint"])
    line(art, ring, curve([(-84, 4.5), (-80, 5.7), (-76.4, 3.8)]), [0.2, 0.6, 0.2], look["glint"], 0.65)

    if look["comb"]:
        metal = ImageChops.lighter(ImageChops.lighter(blade, shaft), ring)
        honeycomb(art, metal, look["comb"], 0.45 if level == 3 else 0.55)

    # The ridge, the bevels and the guard.
    line(art, blade, [(-19.8, 0), (80, 0)], [0.9, 0.2], look["glint"], 0.8)
    line(art, blade, [(-19.2, -6.5), (30, -2.9), (79, -0.1)], [1.0, 0.9, 0.2], look["glint"], 0.9, 0.1)
    line(art, blade, [(-19.2, 6.7), (30, 3), (79, 0.1)], [0.8, 0.7, 0.2], look["glint"], 0.6, 0.1)
    line(art, blade, [(-19.3, -7), (-19.3, 7)], [0.8, 0.8], look["glint"], 0.75)
    line(art, shaft, [(-75, -0.5), (-34, -0.4), (-24, -1.6)], [0.7, 0.7, 0.2], look["glint"], 0.65)

    if level == 0:
        # Worn metal: faint streaks, then the scratches, all kept inside the needle.
        for x0, x1, y, tone in ((-18, 6, -4.2, "#cbc4c0"), (-12, 24, 2.6, "#59534f"), (8, 38, -2.2, "#d5cec9"),
                                (-16, -2, 4.8, "#bdb6b2"), (26, 52, 1.6, "#bcb5b1"), (-70, -56, 0.4, "#59534f"),
                                (-46, -34, -0.7, "#cbc4c0"), (40, 58, -1.2, "#5f5955")):
            line(art, whole, [(x0, y), ((x0 + x1) / 2, y + 0.3), (x1, y)], [0.1, 0.9, 0.1], tone, 0.7)
        for points in ([(-23, -6.5), (-15, -2.6), (-8, 1.4), (3, 6.6)], [(21, -5), (30, -2), (40, 1.6), (49, 4)],
                       [(-49, -2), (-45, 0.4), (-39, 2)], [(55, -2.6), (64, -0.8), (72, 0.8)]):
            line(art, whole, curve(points), [0.9, 1.0, 0.3], "#231f20", 0.95)
    if level == 1:
        line(art, blade, [(-18, 2.8), (20, 2.2), (48, 1)], [1.3, 0.9, 0.1], "#85777f", 0.85, 0.15)
    if level == 2:
        inner = art.shape([(-18.4, -4.4), (-2, -3.8), (46, -0.5), (-18.4, -0.5)])
        art.gradient(inner, -18, 46, [(0, "#453e40"), (0.55, "#9a9193"), (1, "#efe5e3")])
        line(art, blade, [(-18, 3), (10, 2.5), (40, 1.2)], [1.6, 1.0, 0.1], "#6a6264", 0.9, 0.2)
        line(art, blade, [(-18.6, 5.6), (10, 3.9), (44, 1.9)], [0.6, 0.5, 0.1], "#b9b0b2", 0.55)
        line(art, blade, [(-6, -2.2), (24, -2.6), (54, -1.2)], [0.2, 1.5, 0.1], "#f2e9e7", 0.55, 0.2)
        line(art, shaft, [(-74, 0.9), (-30, 0.9)], [0.7, 0.7], "#0f0c0d", 0.8)


CURSOR = {
    "edge": [
        (1.2, 0.3, 1), (3.8, 2.4), (8, 6.4), (12, 9.2), (16, 11.6), (20, 13.4), (24, 14.9), (28, 15.7),
        (32, 16.2), (35.9, 15.7, 1), (35.8, 17, 1), (33.6, 18.4), (31, 19), (28, 19.1), (25.4, 18.8),
        (23.5, 18.4, 1), (23.5, 21), (23.8, 24), (24.5, 27), (25.6, 29), (27.4, 31.4, 1), (24.4, 29.9),
        (21.4, 28.1), (18, 26.5), (14.4, 25.4, 1), (13.9, 28), (13.6, 30.8), (12.8, 33.2), (11.3, 35.4),
        (9.4, 37.2, 1), (9.1, 36), (10.1, 33.2), (10.5, 29.6), (10.4, 25.6), (10, 21), (9.1, 15.8),
        (7.7, 11), (5.8, 6.6), (3.4, 2.8),
    ],
    "holes": [[
        (12, 13, 1), (16, 15.5), (20, 17), (21.1, 17.8, 1), (20.9, 20.4), (20.9, 23), (21, 24.6, 1),
        (17.4, 23.6), (13.7, 23, 1), (13.3, 20), (12.8, 16.4),
    ]],
}


def cursor(path):
    art = Art(-3, -3, 43, 43, 12)
    silhouette = art.shape(smooth(CURSOR["edge"]), holes=[smooth(h) for h in CURSOR["holes"]])
    art.base(silhouette, outline=1.1, shadow=1.2, strength=0.55)
    art.gradient(silhouette, 0, 37, [(0, "#ffffff"), (0.7, "#f6f7fb"), (1, "#dcdfe9")], vertical=True)
    art.save(path)


def build(folder):
    for level in range(5):
        art = Art(-96, -12, 192, 24, 6)
        needle(art, level)
        art.save(folder / f"needle_{level}.png")
    cursor(folder / "cursor.png")
