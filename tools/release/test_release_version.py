import tempfile
import unittest
from pathlib import Path

from release_version import ReleaseError, compute, previous_release, project_version, release_tags

PROJECT = """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <ApplicationId>io.github.aventinis.bindery</ApplicationId>
    <ApplicationDisplayVersion>0.2.0</ApplicationDisplayVersion>
  </PropertyGroup>
  <PropertyGroup Condition="'$(Configuration)' == 'Debug'">
    <ApplicationDisplayVersion>9.9.9</ApplicationDisplayVersion>
  </PropertyGroup>
</Project>
"""


class ProjectVersionTests(unittest.TestCase):
    def test_reads_the_unconditional_version(self):
        with tempfile.TemporaryDirectory() as directory:
            project = Path(directory) / "App.csproj"
            project.write_text(PROJECT, encoding="utf-8")

            self.assertEqual("0.2.0", project_version(project))

    def test_fails_without_a_version(self):
        with tempfile.TemporaryDirectory() as directory:
            project = Path(directory) / "App.csproj"
            project.write_text("<Project><PropertyGroup /></Project>", encoding="utf-8")

            with self.assertRaises(ReleaseError):
                project_version(project)


class PrereleaseTests(unittest.TestCase):
    def test_names_the_build_after_the_next_version_and_the_run(self):
        release = compute("prerelease", "0.2.0", 14, ["v0.1.0", "v0.2.0-dev.13"])

        self.assertEqual("0.2.0-dev.14", release.name)
        self.assertEqual("v0.2.0-dev.14", release.tag)
        self.assertEqual(14, release.code)
        self.assertTrue(release.prerelease)

    def test_works_before_the_first_release(self):
        release = compute("prerelease", "0.1.0", 1, [])

        self.assertEqual("v0.1.0-dev.1", release.tag)

    def test_refuses_a_version_that_is_already_released(self):
        with self.assertRaisesRegex(ReleaseError, "raise ApplicationDisplayVersion"):
            compute("prerelease", "0.2.0", 15, ["v0.1.0", "v0.2.0"])

    def test_refuses_a_version_below_the_newest_release(self):
        with self.assertRaises(ReleaseError):
            compute("prerelease", "0.1.5", 15, ["v0.2.0"])


class ReleaseTests(unittest.TestCase):
    def test_takes_the_version_from_the_tag(self):
        release = compute("release", "0.2.0", 20, ["v0.1.0", "v0.2.0-dev.19", "v0.2.0"], "v0.2.0")

        self.assertEqual("0.2.0", release.name)
        self.assertEqual("v0.2.0", release.tag)
        self.assertEqual(20, release.code)
        self.assertFalse(release.prerelease)
        self.assertEqual("v0.1.0", release.notes_start)

    def test_refuses_a_tag_that_does_not_match_the_project(self):
        with self.assertRaisesRegex(ReleaseError, "does not match"):
            compute("release", "0.2.0", 20, [], "v0.3.0")

    def test_the_first_release_has_no_previous_one(self):
        release = compute("release", "0.1.0", 3, ["v0.1.0-dev.1", "v0.1.0"], "v0.1.0")

        self.assertEqual("", release.notes_start)


class CheckTests(unittest.TestCase):
    def test_a_check_build_is_never_a_release_name(self):
        release = compute("check", "0.2.0", 7, ["v0.2.0"])

        self.assertEqual("0.2.0-check.7", release.name)


class TagTests(unittest.TestCase):
    def test_orders_releases_by_version_not_by_text(self):
        self.assertEqual(["v0.2.0", "v0.10.0"], release_tags(["v0.10.0", "v0.2.0", "v0.3.0-dev.4", "x1.0.0"]))

    def test_previous_release_skips_newer_and_pre_releases(self):
        tags = ["v0.1.0", "v0.2.0-dev.9", "v0.2.0", "v0.3.0"]

        self.assertEqual("v0.1.0", previous_release("0.2.0", tags))


class InputTests(unittest.TestCase):
    def test_refuses_a_malformed_version(self):
        with self.assertRaises(ReleaseError):
            compute("prerelease", "0.2", 1, [])

    def test_refuses_a_run_number_below_one(self):
        with self.assertRaises(ReleaseError):
            compute("prerelease", "0.2.0", 0, [])

    def test_outputs_are_key_value_lines(self):
        lines = compute("prerelease", "0.2.0", 14, []).outputs()

        self.assertIn("name=0.2.0-dev.14", lines)
        self.assertIn("prerelease=true", lines)


if __name__ == "__main__":
    unittest.main()
