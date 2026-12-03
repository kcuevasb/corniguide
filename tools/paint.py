"""A small painter for the arrow art: smooth shapes, shading, outline and shadow.

All coordinates are drawing units. Nothing is traced from or copied out of a game image.
"""
import math

from PIL import Image, ImageChops, ImageDraw, ImageFilter

SUPERSAMPLE = 4
DARK = (11, 10, 16)


def smooth(points, steps=16):
    """A closed outline through the points; a point given as (x, y, 1) is a sharp corner."""
    total = len(points)
    result = []
    for i in range(total):
        before, start, end, after = (points[(i + k - 1) % total] for k in range(4))
        p1, p2 = start[:2], end[:2]
        p0 = p1 if len(start) > 2 else before[:2]
        p3 = p2 if len(end) > 2 else after[:2]
        for step in range(steps):
            t = step / steps
            result.append(tuple(
                0.5 * (2 * p1[a] + (p2[a] - p0[a]) * t + (2 * p0[a] - 5 * p1[a] + 4 * p2[a] - p3[a]) * t * t
                       + (3 * p1[a] - p0[a] - 3 * p2[a] + p3[a]) * t ** 3) for a in (0, 1)))
    return result


def curve(points, steps=20):
    """An open smooth line through the points."""
    result = []
    for i in range(len(points) - 1):
        p0, p1 = points[max(i - 1, 0)], points[i]
        p2, p3 = points[i + 1], points[min(i + 2, len(points) - 1)]
        for step in range(steps + 1):
            t = step / steps
            result.append(tuple(
                0.5 * (2 * p1[a] + (p2[a] - p0[a]) * t + (2 * p0[a] - 5 * p1[a] + 4 * p2[a] - p3[a]) * t * t
                       + (3 * p1[a] - p0[a] - 3 * p2[a] + p3[a]) * t ** 3) for a in (0, 1)))
    return result


class Art:
    def __init__(self, left, top, width, height, scale):
        self.left, self.top = left, top
        self.size = (width * scale, height * scale)
        self.scale = scale * SUPERSAMPLE
        self.full = (width * self.scale, height * self.scale)
        self.image = Image.new("RGBA", self.full, (0, 0, 0, 0))

    def at(self, point):
        return ((point[0] - self.left) * self.scale, (point[1] - self.top) * self.scale)

    # --- masks ---------------------------------------------------------------

    def blank(self):
        return Image.new("L", self.full, 0)

    def shape(self, *outlines, holes=()):
        mask = self.blank()
        draw = ImageDraw.Draw(mask)
        for outline in outlines:
            draw.polygon([self.at(p) for p in outline], fill=255)
        for hole in holes:
            draw.polygon([self.at(p) for p in hole], fill=0)
        return mask

    def circle(self, centre, radius, hole=0):
        mask = self.blank()
        draw = ImageDraw.Draw(mask)
        for r, value in ((radius, 255), (hole, 0)):
            if r:
                x, y = self.at(centre)
                s = r * self.scale
                draw.ellipse([x - s, y - s, x + s, y + s], fill=value)
        return mask

    def stroke(self, points, widths):
        """A line whose width runs through `widths` from its first point to its last."""
        mask = self.blank()
        draw = ImageDraw.Draw(mask)
        lengths = [0]
        for a, b in zip(points, points[1:]):
            lengths.append(lengths[-1] + math.dist(a, b))
        whole = lengths[-1] or 1

        def width_at(distance):
            place = distance / whole * (len(widths) - 1)
            i = min(int(place), len(widths) - 2)
            return widths[i] + (widths[i + 1] - widths[i]) * (place - i)

        for (a, b), start, end in zip(zip(points, points[1:]), lengths, lengths[1:]):
            count = max(1, int((end - start) * self.scale / 2))
            for k in range(count + 1):
                t = k / count
                x, y = self.at((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
                r = width_at(start + (end - start) * t) * self.scale / 2
                if r > 0:
                    draw.ellipse([x - r, y - r, x + r, y + r], fill=255)
        return mask

    # --- painting --------------------------------------------------------------

    def _put(self, layer, mask, clip, opacity):
        if clip is not None:
            mask = ImageChops.multiply(mask, clip)
        if opacity < 1:
            mask = mask.point(lambda v: round(v * opacity))
        layer.putalpha(ImageChops.multiply(layer.getchannel("A"), mask))
        self.image.alpha_composite(layer)

    def fill(self, mask, colour, clip=None, opacity=1.0, blur=0):
        if blur:
            mask = mask.filter(ImageFilter.GaussianBlur(blur * self.scale))
        layer = Image.new("RGBA", self.full, colour if isinstance(colour, str) else (*colour, 255))
        self._put(layer, mask, clip, opacity)

    def gradient(self, mask, start, end, stops, clip=None, opacity=1.0, vertical=False):
        """Colours along x (or y) from `start` to `end`; stops are (position 0..1, hex)."""
        axis = 1 if vertical else 0
        a = (start - (self.top if vertical else self.left)) * self.scale
        b = (end - (self.top if vertical else self.left)) * self.scale
        colours = [(p, tuple(int(c[i:i + 2], 16) for i in (1, 3, 5))) for p, c in stops]
        strip = Image.new("RGB", (self.full[axis], 1))
        for x in range(self.full[axis]):
            t = min(1, max(0, (x - a) / (b - a)))
            for (p0, c0), (p1, c1) in zip(colours, colours[1:]):
                if t <= p1:
                    k = 0 if p1 == p0 else max(0, (t - p0) / (p1 - p0))
                    strip.putpixel((x, 0), tuple(round(c0[i] + (c1[i] - c0[i]) * k) for i in range(3)))
                    break
            else:
                strip.putpixel((x, 0), colours[-1][1])
        if vertical:
            strip = strip.transpose(Image.ROTATE_270)
        self._put(strip.resize(self.full).convert("RGBA"), mask, clip, opacity)

    def grown(self, mask, by):
        """The mask widened evenly on every side."""
        soft = mask.filter(ImageFilter.GaussianBlur(by * self.scale / 1.6))
        wide = soft.point(lambda v: 255 if v > 14 else 0)
        # Blurring alone eats into sharp tips, so also stamp the shape around a small circle.
        for reach in (by * 0.75, by * 0.4):
            for step in range(24):
                angle = step * math.pi / 12
                shift = (round(math.cos(angle) * reach * self.scale), round(math.sin(angle) * reach * self.scale))
                wide = ImageChops.lighter(wide, ImageChops.offset(mask, *shift))
        return wide.filter(ImageFilter.GaussianBlur(SUPERSAMPLE / 3))

    def base(self, silhouette, outline=1.5, shadow=1.8, strength=0.65, point=None):
        """The soft shadow and the dark rim that go under a piece."""
        rim = self.grown(silhouette, outline)
        if point:
            rim = ImageChops.lighter(rim, self.shape(point))
        self.fill(rim, DARK, opacity=strength, blur=shadow)
        self.fill(rim, DARK)

    def save(self, path):
        self.image.resize(self.size, Image.LANCZOS).save(path)
