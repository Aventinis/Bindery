import unittest

from logcat_events import MAX_MESSAGE, classify, parse_line

PACKAGE = "io.github.aventinis.bindery.debug"


def event(line: str):
    parsed = parse_line(line)
    return classify(parsed, PACKAGE) if parsed else None


class ParseLineTests(unittest.TestCase):
    def test_reads_a_threadtime_line(self):
        line = parse_line("12-05 07:26:23.648  2563 11724 E AuthPII : something failed\n")

        self.assertEqual("12-05 07:26:23.648", line.timestamp)
        self.assertEqual(2563, line.pid)
        self.assertEqual("E", line.level)
        self.assertEqual("AuthPII", line.tag)
        self.assertEqual("something failed", line.message)

    def test_ignores_lines_that_are_not_log_lines(self):
        self.assertIsNone(parse_line("--------- beginning of main"))


class ClassifyTests(unittest.TestCase):
    def test_finds_a_crash_of_the_app(self):
        found = event(f"12-05 07:26:23.648  4000  4000 E AndroidRuntime: Process: {PACKAGE}, PID: 4000")

        self.assertEqual("crash", found.kind)

    def test_ignores_the_crash_of_another_app(self):
        self.assertIsNone(event("12-05 07:26:23.648  4000  4000 E AndroidRuntime: Process: com.other, PID: 4000"))

    def test_finds_an_anr(self):
        found = event(f"12-05 07:26:23.648  1500  1600 E ActivityManager: ANR in {PACKAGE} (MainActivity)")

        self.assertEqual("anr", found.kind)

    def test_finds_a_native_crash(self):
        found = event(f"12-05 07:26:23.648  5000  5000 F DEBUG   : Cmdline: {PACKAGE}")

        self.assertEqual("crash", found.kind)

    def test_finds_a_start_of_the_app(self):
        found = event(
            f"12-05 08:25:36.751  1475  1526 I am_proc_start: [0,18561,10247,{PACKAGE},pre-top-activity,"
            f"{{{PACKAGE}/crc64.MainActivity}}]"
        )

        self.assertEqual("start", found.kind)

    def test_ignores_starts_of_the_web_view_helper(self):
        found = event(
            "12-05 07:26:21.043  1475  1526 I am_proc_start: [0,17172,99072,com.google.android.webview:sandboxed_"
            f"process0,,{{{PACKAGE}/org.chromium.Service}}]"
        )

        self.assertIsNone(found)

    def test_finds_a_kill_with_its_reason(self):
        found = event(f"12-05 08:26:06.877  1475  3251 I am_kill : [0,18561,{PACKAGE},0,stop {PACKAGE} due to x]")

        self.assertEqual("killed", found.kind)
        self.assertEqual(f"stop {PACKAGE} due to x", found.message)

    def test_finds_the_process_dying(self):
        found = event(f"12-05 08:26:06.877  1475  3251 I am_proc_died: [0,18561,{PACKAGE},900,17]")

        self.assertEqual("died", found.kind)
        self.assertEqual("oom_adj 900, process state 17", found.message)

    def test_finds_a_kill_by_the_low_memory_killer(self):
        found = event(
            f"12-29 20:38:55.103   427   427 I killinfo: [15026,{PACKAGE},10247,501,201,428376,12,2758004,72188]"
        )

        self.assertEqual("killed", found.kind)
        self.assertEqual("low memory killer (lmkd): oom_adj 501, size 418 MiB", found.message)

    def test_ignores_low_memory_kills_of_other_apps(self):
        found = event("12-29 20:47:38.866   427   427 I killinfo: [27923,com.miui.core,10108,800,201,67048,10]")

        self.assertIsNone(found)

    def test_ignores_low_memory_kills_without_a_process_name(self):
        found = event("12-29 20:47:38.866   427   427 I killinfo: [27923,10108,800,201,67048,10]")

        self.assertIsNone(found)

    def test_finds_app_errors_and_warnings(self):
        self.assertEqual("error", event("12-05 07:26:23.648  4000  4100 E Bindery : Export failed.").kind)
        self.assertEqual("warning", event("12-05 07:26:23.648  4000  4100 W Bindery : Saving failed.").kind)

    def test_ignores_app_information(self):
        self.assertIsNone(event("12-05 07:26:23.648  4000  4100 I Bindery : Book exported."))

    def test_shortens_long_messages(self):
        found = event("12-05 07:26:23.648  4000  4100 E Bindery : " + "x" * 500)

        self.assertEqual(MAX_MESSAGE, len(found.message))


if __name__ == "__main__":
    unittest.main()
