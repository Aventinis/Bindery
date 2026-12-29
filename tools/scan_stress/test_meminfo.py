import unittest

from meminfo import parse_app_summary

SAMPLE = """
** MEMINFO in pid 16873 [io.github.aventinis.bindery] **
                   Pss  Private  Private  SwapPss      Rss     Heap     Heap     Heap
 App Summary
                       Pss(KB)                        Rss(KB)
                        ------                         ------
           Java Heap:    20264                          30672
         Native Heap:    66616                          67696
                Code:    53304                         146872
               Stack:     1976                           1984
            Graphics:     6424                           6424
       Private Other:    50276
              System:    17065
             Unknown:                                   54376

           TOTAL PSS:   215925            TOTAL RSS:   308024       TOTAL SWAP PSS:      446
"""


class ParseAppSummaryTests(unittest.TestCase):
    def test_reads_totals(self):
        values = parse_app_summary(SAMPLE)

        self.assertEqual(values["total_pss_kib"], 215925)
        self.assertEqual(values["total_rss_kib"], 308024)

    def test_reads_pss_column_of_summary_rows(self):
        values = parse_app_summary(SAMPLE)

        self.assertEqual(values["java_heap_kib"], 20264)
        self.assertEqual(values["native_heap_kib"], 66616)
        self.assertEqual(values["graphics_kib"], 6424)
        self.assertEqual(values["private_other_kib"], 50276)

    def test_ignores_rows_without_pss_value(self):
        self.assertNotIn("unknown_kib", parse_app_summary(SAMPLE))

    def test_rejects_output_without_summary(self):
        with self.assertRaises(ValueError):
            parse_app_summary("No process found for: io.github.aventinis.bindery")

    def test_rejects_summary_without_totals(self):
        with self.assertRaises(ValueError):
            parse_app_summary(" App Summary\n   Java Heap:   1\n")


if __name__ == "__main__":
    unittest.main()
