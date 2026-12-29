import unittest

from ui import find_by_description, find_counter, parse_nodes

DUMP = """<?xml version='1.0' encoding='UTF-8' standalone='yes' ?><hierarchy rotation="0">
<node index="0" text="Test book" resource-id="" class="android.widget.TextView" content-desc="" bounds="[198,140][432,214]" />
<node index="1" text="12 photos · 23 pages" resource-id="" class="android.widget.TextView" content-desc="" bounds="[33,300][593,352]" />
<node index="2" text="" resource-id="" class="android.widget.Button" content-desc="Capture" bounds="[441,1949][639,2110]" />
<node index="3" text="Retake" resource-id="" class="android.widget.Button" content-desc="" bounds="[717,1940][1047,2039]" />
</hierarchy>"""


class ParseNodesTests(unittest.TestCase):
    def test_reads_text_description_and_centre(self):
        nodes = parse_nodes(DUMP)

        self.assertEqual(len(nodes), 4)
        self.assertEqual(nodes[2].description, "Capture")
        self.assertEqual(nodes[2].center, (540, 2029))

    def test_skips_nodes_without_bounds(self):
        self.assertEqual(parse_nodes('<node text="x" content-desc="" />'), [])


class FindTests(unittest.TestCase):
    def test_finds_shutter_by_any_description(self):
        node = find_by_description(parse_nodes(DUMP), ["Aufnehmen", "Capture"])

        self.assertIsNotNone(node)
        self.assertEqual(node.center, (540, 2029))

    def test_returns_none_when_description_is_missing(self):
        self.assertIsNone(find_by_description(parse_nodes(DUMP), ["Shutter"]))

    def test_reads_photo_and_page_count(self):
        self.assertEqual(find_counter(parse_nodes(DUMP), "photos"), (12, 23))

    def test_reads_german_counter(self):
        dump = DUMP.replace("12 photos · 23 pages", "3 Fotos · 5 Seiten")

        self.assertEqual(find_counter(parse_nodes(dump), "Fotos"), (3, 5))

    def test_returns_none_without_counter(self):
        self.assertIsNone(find_counter(parse_nodes(DUMP), "Fotos"))


if __name__ == "__main__":
    unittest.main()
