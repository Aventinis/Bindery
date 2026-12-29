import tempfile
import unittest
from pathlib import Path

from run_files import append_row, read_rows, run_directory


class RunFilesTests(unittest.TestCase):
    def test_writes_the_header_once_and_appends(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "memory.tsv"

            append_row(path, ["time", "pid"], ["10:00", 1])
            append_row(path, ["time", "pid"], ["10:01", 2])

            self.assertEqual([{"time": "10:00", "pid": "1"}, {"time": "10:01", "pid": "2"}], read_rows(path))

    def test_reads_nothing_from_a_missing_file(self):
        self.assertEqual([], read_rows(Path("/nonexistent/memory.tsv")))

    def test_rejects_names_that_leave_the_runs_folder(self):
        for name in ("", "../x", "a/b", ".hidden"):
            with self.assertRaises(SystemExit):
                run_directory(name)


if __name__ == "__main__":
    unittest.main()
