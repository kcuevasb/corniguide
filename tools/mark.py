"""The title mark: a fan drawing of Shakra, the map maker, facing the player with her rings.

Own shapes, painted from scratch. Units are tenths of the points written below.
"""
import math

from paint import Art, curve, smooth

DARK = (5, 4, 6)
# The pale sticker edge, so the black limbs do not vanish on the dark title screen.
CREAM = (214, 190, 150)
BLACK = "#08070a"
GOLD, GOLD_SHADE, GOLD_LIGHT = "#c4994c", "#94702c", "#dcbc88"
WINE, WINE_SHADE = "#88404e", "#602030"
SCROLL, SCROLL_SHADE = "#a89084", "#7d6a60"
RING, RING_SHADE = "#e0b890", "#aa8054"
# The middle line of the figure, for the parts drawn once and mirrored.
MIDDLE = 960


def p(*points):
    return [(x / 10, y / 10, *sharp) for x, y, *sharp in points]


def mirrored(points):
    return tuple((2 * MIDDLE - x, y, *sharp) for x, y, *sharp in points)


def oval(cx, cy, rx, ry, tilt=0):
    turn = math.radians(tilt)
    points = []
    for step in range(48):
        a = step * math.tau / 48
        x, y = rx * math.cos(a), ry * math.sin(a)
        points.append((cx + x * math.cos(turn) - y * math.sin(turn), cy + x * math.sin(turn) + y * math.cos(turn)))
    return p(*points)


def mark(path):
    art = Art(44, -15, 104, 224, 3)

    def blob(*points):
        return art.shape(smooth(p(*points)))

    def limb(widths, points):
        return art.stroke(curve(p(*points)), [w / 10 for w in widths])

    def line(width, points, colour=DARK, clip=None):
        art.fill(art.stroke(curve(p(*points)), [width / 20, width / 10, width / 20]), colour, clip=clip)

    pieces = []  # (mask, colour, details), back to front

    def piece(mask, colour, then=None):
        pieces.append((mask, colour, then))

    # The tail, crossing behind the legs.
    tail = blob((900, 1590, 1), (1050, 1630, 1), (900, 1780), (780, 1900), (668, 2000, 1), (726, 1884), (822, 1736))
    piece(tail, GOLD_SHADE, lambda: line(26, ((1010, 1650), (860, 1800), (730, 1920)), GOLD, tail))

    # The wrap on her back, with two rolled maps standing out of it.
    for roll in (((1180, 704, 1), (1272, 716, 1), (1250, 840, 1), (1160, 834, 1)),
                 ((1306, 690, 1), (1402, 718, 1), (1352, 868, 1), (1262, 838, 1))):
        mask = art.shape(p(*(point[:2] for point in roll)))
        piece(mask, SCROLL, lambda mask=mask, roll=roll: line(
            30, ((roll[1][0] - 20, roll[1][1]), (roll[2][0] - 20, roll[2][1])), SCROLL_SHADE, mask))
    wrap = blob((1100, 840, 1), (1200, 814), (1300, 832), (1386, 880, 1), (1346, 1100), (1282, 1348),
                (1200, 1580), (1130, 1730, 1), (1092, 1560), (1086, 1350), (1110, 1150))

    def folds():
        art.fill(blob((1060, 900), (1140, 960), (1140, 1300), (1150, 1500), (1100, 1760), (1060, 1500)),
                 WINE_SHADE, clip=wrap)
        line(40, ((1372, 900), (1300, 1240), (1170, 1650)), WINE_SHADE, wrap)

    piece(wrap, WINE, folds)

    # The long loops from the mask, the curls at the shoulders, arms, claws and legs.
    loop = ((878, 300), (826, 214), (766, 190), (720, 232), (702, 340), (712, 500), (752, 650), (820, 790), (846, 880))
    curl = ((820, 900), (770, 970), (690, 984), (622, 932), (604, 866), (636, 836), (662, 856))
    arm = ((800, 940), (760, 1120), (712, 1300), (676, 1424))
    claw = ((638, 1560), (608, 1650), (612, 1718))
    leg = ((846, 1610), (868, 1760), (884, 1900), (892, 1990))
    for side in (lambda points: points, mirrored):
        piece(limb((50, 40, 42, 46), side(loop)), BLACK)
        piece(limb((110, 80, 52, 40, 20), side(curl)), BLACK)
        piece(limb((90, 70, 56, 52), side(arm)), BLACK)
        piece(limb((66, 46, 36, 6), side(leg)), BLACK)

    piece(blob((928, 712, 1), (992, 712, 1), (1008, 826), (1062, 872), (1136, 940), (1128, 1090), (960, 1200),
               (792, 1090), (784, 940), (858, 872), (912, 826)), BLACK)

    belly = blob((960, 1296), (1052, 1366), (1134, 1478), (1140, 1580), (1062, 1660), (960, 1682),
                 (858, 1660), (780, 1580), (786, 1478), (868, 1366))
    piece(belly, GOLD, lambda: art.fill(
        art.shape(smooth(p((700, 1560), (840, 1622), (960, 1642), (1080, 1622), (1220, 1560), (960, 1800)))),
        GOLD_SHADE, clip=belly))

    chest = blob((960, 896, 1), (1052, 962), (1122, 1038, 1), (1106, 1126), (1070, 1202), (1020, 1272),
                 (960, 1336, 1), (900, 1272), (850, 1202), (814, 1126), (798, 1038, 1), (868, 962))

    def plates():
        line(22, ((806, 1042), (880, 962), (960, 906), (1040, 962), (1114, 1042)), GOLD_LIGHT, chest)
        line(46, ((850, 1196), (906, 1270), (960, 1326), (1014, 1270), (1070, 1196)), GOLD_SHADE, chest)
        chevron = ((836, 1192), (896, 1108), (960, 1046), (1024, 1108), (1084, 1192))
        line(34, tuple((x, y + 16) for x, y in chevron), GOLD_LIGHT, chest)
        line(20, chevron, DARK, chest)

    piece(chest, GOLD, plates)

    # Two rings in each hand, then the claws coming out under them.
    for side, tilt in ((lambda x: x, 9), (lambda x: 2 * MIDDLE - x, -9)):
        for x, y in ((660, 1452), (646, 1536)):
            mask = art.shape(oval(side(x), y, 134, 47, tilt))
            piece(mask, RING_SHADE, lambda x=side(x), y=y, tilt=tilt, mask=mask: art.fill(
                art.shape(oval(x, y - 22, 126, 30, tilt)), RING, clip=mask))
    for side in (lambda points: points, mirrored):
        piece(limb((50, 36, 6), side(claw)), BLACK)

    # The knot of the wrap, over the shoulder.
    knot = blob((1060, 852), (1096, 828), (1150, 830), (1176, 856, 1), (1142, 884), (1118, 936), (1124, 1012, 1),
                (1078, 944), (1060, 896))
    piece(knot, WINE, lambda: line(18, ((1066, 872), (1100, 884), (1140, 850)), DARK, knot))

    # The mask, its long horn and the two eyes.
    face = blob((958, -80, 1), (984, 40), (1004, 150), (1042, 262), (1098, 332), (1168, 352, 1), (1152, 480),
                (1108, 590), (1042, 678), (960, 732, 1), (878, 678), (812, 590), (768, 480), (752, 352, 1),
                (822, 332), (878, 262), (914, 150), (932, 40))

    def eyes():
        art.fill(art.shape(smooth(p((870, 684), (960, 712), (1050, 684), (960, 760)))), "#c6c6c8", clip=face)
        eye = ((820, 524, 1), (862, 592), (922, 656, 1), (888, 660), (850, 628), (828, 574))
        for side in (eye, mirrored(eye)):
            art.fill(blob(*side), DARK)

    piece(face, "#ffffff", eyes)

    everything = art.blank()
    for mask, _, _ in pieces:
        everything.paste(255, mask=mask)
    art.fill(art.grown(everything, 3.4), CREAM)
    for mask, colour, then in pieces:
        art.fill(art.grown(mask, 0.9), DARK)
        art.fill(mask, colour)
        if then:
            then()
    art.save(path)
