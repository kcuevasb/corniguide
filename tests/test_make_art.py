import pathlib
import sys
import tempfile
import unittest

from PIL import Image

ROOT = pathlib.Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "tools"))

from make_art import build  # noqa: E402

EMBLEMS = ["boss", "bell", "ability", "lever", "lock"]


def needle_pixel(image, x, y):
    """Pixel at needle units: canvas x -96..96, y -16..16, four pixels per unit."""
    return image.getpixel((round((x + 96) * 4), round((y + 16) * 4)))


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
        sizes = {"needle": (768, 128), "flourish": (800, 96), "banner": (636, 1020), "logo": (336, 288)}
        sizes.update({f"emblem_{kind}": (128, 128) for kind in EMBLEMS})
        for name, size in sizes.items():
            self.assertEqual(self.load(name).size, size, name)

    def test_needle_points_right(self):
        needle = self.load("needle")
        self.assertGreater(needle_pixel(needle, 86, 0)[3], 200)
        self.assertEqual(needle_pixel(needle, 86, -10)[3], 0)

    def test_ring_is_hollow(self):
        self.assertEqual(needle_pixel(self.load("needle"), -65, 0)[3], 0)

    def test_three_red_wraps_sit_on_the_rear_metal(self):
        needle = self.load("needle")
        for x, y in [(-71, 0), (-69.2, -4.2), (-69.2, 4.2)]:
            red, green, blue, alpha = needle_pixel(needle, x, y)
            self.assertTrue(alpha > 200 and red > 150 and green < 100, (x, y, red, green, blue, alpha))

    def test_logo_is_a_white_head_with_rimmed_glasses_and_a_long_nose(self):
        logo = self.load("logo")

        def alpha(x, y):
            # Logo coordinates: five of them make a unit; canvas from (52, 27), two pixels per unit.
            return logo.getpixel((round((x / 5 - 52) * 2), round((y / 5 - 27) * 2)))[3]

        self.assertGreater(alpha(532, 370), 200)  # forehead
        self.assertGreater(alpha(428, 495), 200)  # glass of the left lens
        self.assertLess(alpha(391, 495), 30)      # its rim cuts through
        self.assertEqual(alpha(632, 493), 0)      # right rim
        self.assertGreater(alpha(510, 680), 200)  # nose
        self.assertGreater(alpha(893, 400), 200)  # right antenna
        self.assertEqual(alpha(320, 700), 0)      # empty below the left antenna

    def test_emblems_are_red_on_transparent(self):
        for kind in EMBLEMS:
            image = self.load(f"emblem_{kind}")
            self.assertEqual(image.getpixel((0, 0))[3], 0, kind)
            opaque = [pixel for pixel in image.getdata() if pixel[3] > 200]
            self.assertTrue(opaque, kind)
            self.assertTrue(all(pixel[0] > pixel[1] for pixel in opaque), kind)


if __name__ == "__main__":
    unittest.main()
