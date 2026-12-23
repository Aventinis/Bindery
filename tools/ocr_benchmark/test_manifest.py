import unittest
from pathlib import Path

from manifest import Sample, parse_manifest
from prepare_samples import Variant, build_command


class ParseManifestTests(unittest.TestCase):
    def test_parses_samples_and_skips_comments(self):
        samples = parse_manifest("# header\n\nA\t90\t0.1,0.2,0.9,0.8\tA\nB\t0\t-\t-\n")

        self.assertEqual(samples, [Sample("A", 90, (0.1, 0.2, 0.9, 0.8), "A"), Sample("B", 0, None, None)])

    def test_rejects_unknown_rotation(self):
        with self.assertRaises(ValueError):
            parse_manifest("A\t45\t-\t-")

    def test_rejects_inverted_crop(self):
        with self.assertRaises(ValueError):
            parse_manifest("A\t0\t0.9,0.1,0.1,0.8\t-")

    def test_rejects_missing_fields(self):
        with self.assertRaises(ValueError):
            parse_manifest("A\t0\t-")


class BuildCommandTests(unittest.TestCase):
    def test_rotates_crops_and_resizes(self):
        sample = Sample("A", 270, (0.25, 0.0, 0.75, 1.0), "A")

        command = build_command(Path("in.jpg"), Path("out.jpg"), sample, Variant(max_side=2048))

        self.assertEqual(command[:5], ["magick", "in.jpg", "-auto-orient", "-rotate", "270"])
        self.assertIn("50.00%x100.00%+%[fx:0.25*w]+%[fx:0.0*h]", command)
        self.assertIn("2048x2048>", command)
        self.assertEqual(command[-1], "out.jpg")

    def test_sideways_variant_turns_the_page_back(self):
        sample = Sample("A", 90, None, None)

        command = build_command(Path("in.jpg"), Path("out.jpg"), sample, Variant(sideways=True))

        self.assertEqual(command.count("-rotate"), 2)
        self.assertIn("270", command)
        self.assertNotIn("-resize", command)

    def test_turns_around_the_page_centre_before_cropping(self):
        sample = Sample("A", 90, (0.5, 0.0, 1.0, 1.0), "A")

        command = build_command(Path("in.jpg"), Path("out.jpg"), sample, Variant(max_side=2048, skew_degrees=5))

        distort = command.index("-distort")
        self.assertLess(command.index("-rotate"), distort)
        self.assertLess(distort, command.index("-crop"))
        self.assertEqual(command[distort - 2:distort], ["-virtual-pixel", "edge"])
        self.assertEqual(command[distort + 1:distort + 3], ["SRT", "%[fx:0.75*w],%[fx:0.5*h] 1 -5"])

    def test_turns_a_page_without_crop_around_the_photo_centre(self):
        sample = Sample("B", 0, None, None)

        command = build_command(Path("in.jpg"), Path("out.jpg"), sample, Variant(skew_degrees=-5))

        self.assertIn("%[fx:0.5*w],%[fx:0.5*h] 1 5", command)


if __name__ == "__main__":
    unittest.main()
