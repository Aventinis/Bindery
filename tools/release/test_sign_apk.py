import tempfile
import unittest
from pathlib import Path

from sign_apk import (
    SigningError,
    certificate_sha256,
    checksum_line,
    forbidden,
    newest_build_tools,
    permissions,
    sha256_of,
)

AAPT2_OUTPUT = """package: io.github.aventinis.bindery
uses-permission: name='android.permission.CAMERA'
uses-permission: name='android.permission.INTERNET'
uses-permission-sdk-23: name='android.permission.ACCESS_NETWORK_STATE'
permission: io.github.aventinis.bindery.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION
"""


class BuildToolsTests(unittest.TestCase):
    def test_picks_the_highest_version_by_number(self):
        self.assertEqual("35.0.0", newest_build_tools(["34.0.0", "35.0.0", "9.0.0"]))

    def test_prefers_a_final_version_over_its_release_candidate(self):
        self.assertEqual("36.0.0", newest_build_tools(["36.0.0-rc1", "36.0.0"]))

    def test_fails_without_build_tools(self):
        with self.assertRaises(SigningError):
            newest_build_tools([])


class PermissionTests(unittest.TestCase):
    def test_reads_requested_permissions(self):
        self.assertEqual(
            [
                "android.permission.CAMERA",
                "android.permission.INTERNET",
                "android.permission.ACCESS_NETWORK_STATE",
            ],
            permissions(AAPT2_OUTPUT),
        )

    def test_finds_network_permissions(self):
        self.assertEqual(
            ["android.permission.INTERNET", "android.permission.ACCESS_NETWORK_STATE"],
            forbidden(permissions(AAPT2_OUTPUT)),
        )

    def test_an_offline_app_passes(self):
        self.assertEqual([], forbidden(["android.permission.CAMERA"]))


class OutputTests(unittest.TestCase):
    def test_reads_the_certificate_digest(self):
        output = "Signer #1 certificate DN: CN=Bindery\nSigner #1 certificate SHA-256 digest: 0a1b2c\n"

        self.assertEqual("0a1b2c", certificate_sha256(output))

    def test_checksum_line_matches_sha256sum(self):
        self.assertEqual("abc  Bindery-0.2.0.apk\n", checksum_line("abc", "Bindery-0.2.0.apk"))

    def test_hashes_a_file(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "a.apk"
            path.write_bytes(b"abc")

            self.assertEqual(
                "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad",
                sha256_of(path),
            )


if __name__ == "__main__":
    unittest.main()
