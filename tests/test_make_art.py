import pathlib
import sys
import tempfile
import unittest

from PIL import Image

ROOT = pathlib.Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "tools"))

from make_art import build, readme_banner  # noqa: E402

EMBLEMS = ["boss", "bell", "ability", "lever", "lock"]


NEEDLES = [f"needle_{level}" for level in range(5)]


def needle_pixel(image, x, y):
    """Pixel at needle units: canvas x -96..96, y -12..12, six pixels per unit."""
    return image.getpixel((round((x + 96) * 6), round((y + 12) * 6)))


class ArtTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.folder = tempfile.TemporaryDirectory()
        build(pathlib.Path(cls.folder.name))

    @classmethod
    def tearDownClass(cls):
        cls.folder.cleanup()

    def load(self, name):
        with Image.open(pathlib.Path(self.folder.name) / f"{name}.png") as image:
            return image.convert("RGBA")

    def test_every_image_has_its_size(self):
        sizes = {"cursor": (516, 516), "flourish": (800, 96), "banner": (636, 1020), "logo": (248, 268)}
        sizes.update({f"emblem_{kind}": (128, 128) for kind in EMBLEMS})
        sizes.update({name: (1152, 144) for name in NEEDLES})
        for name, size in sizes.items():
            self.assertEqual(self.load(name).size, size, name)

    def test_every_needle_points_right(self):
        for name in NEEDLES:
            needle = self.load(name)
            self.assertGreater(needle_pixel(needle, 76, 0)[3], 200, name)
            self.assertLess(needle_pixel(needle, 76, -7)[3], 60, name)

    def test_ring_is_hollow(self):
        for name in NEEDLES:
            self.assertLess(needle_pixel(self.load(name), -80.7, 0)[3], 90, name)

    def test_no_detail_leaves_the_needle(self):
        # Beyond the guard and its rim there is only soft shadow, if anything.
        for name in NEEDLES:
            alpha = self.load(name).getchannel("A")
            for band in (alpha.crop((0, 0, 1152, 6)), alpha.crop((0, 138, 1152, 144))):
                self.assertLess(band.getextrema()[1], 60, name)

    def test_each_level_looks_different(self):
        self.assertEqual(len({self.load(name).tobytes() for name in NEEDLES}), 5)

    def test_logo_is_a_white_mask_with_slit_eyes_and_curled_antennae(self):
        logo = self.load("logo")

        def alpha(x, y):
            # Logo units: two pixels each.
            return logo.getpixel((round(x * 2), round(y * 2)))[3]

        self.assertGreater(alpha(62, 26), 200)   # the horn
        self.assertGreater(alpha(62, 67), 200)   # forehead
        self.assertLess(alpha(48.8, 98.6), 30)   # an eye cuts through
        self.assertLess(alpha(75.2, 98.6), 30)   # and the other
        for x in (24, 100):                      # one antenna on each side
            self.assertGreater(alpha(x, 61), 200, x)
        self.assertEqual(alpha(29, 61), 0)       # open between antenna and mask
        self.assertEqual(alpha(62, 124), 0)      # nothing below the chin

    def test_logo_is_white_only(self):
        colours = {pixel[:3] for pixel in self.load("logo").getdata() if pixel[3] > 200}
        self.assertTrue(all(min(colour) > 240 for colour in colours))

    def test_emblems_are_red_on_transparent(self):
        for kind in EMBLEMS:
            image = self.load(f"emblem_{kind}")
            self.assertEqual(image.getpixel((0, 0))[3], 0, kind)
            opaque = [pixel for pixel in image.getdata() if pixel[3] > 200]
            self.assertTrue(opaque, kind)
            self.assertTrue(all(pixel[0] > pixel[1] for pixel in opaque), kind)


    def test_readme_banner_is_a_dark_card_with_the_name_and_red_silk(self):
        path = pathlib.Path(self.folder.name) / "readme.png"
        readme_banner(path)
        with Image.open(path) as image:
            card = image.convert("RGBA")
        self.assertEqual(card.size, (1200, 340))
        self.assertEqual(card.getpixel((0, 0))[3], 0)            # rounded corner
        self.assertEqual(card.getpixel((600, 20)), (11, 11, 15, 255))
        self.assertGreater(card.getpixel((382, 153))[1], 200)    # middle of the S
        self.assertTrue(any(r > 150 and g < 100 for r, g, b, a in card.getdata()))


if __name__ == "__main__":
    unittest.main()
