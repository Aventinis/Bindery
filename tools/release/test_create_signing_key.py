import tempfile
import unittest
from pathlib import Path

from create_signing_key import (
    PASSWORD_FILE,
    PASSWORD_VARIABLE,
    SetupError,
    existing_key_secrets,
    is_inside,
    keytool_command,
    missing_policies,
    read_existing,
    sha256_fingerprint,
)


class KeytoolTests(unittest.TestCase):
    def test_the_password_never_appears_on_the_command_line(self):
        command = keytool_command(Path("/keys/bindery-release.keystore"))

        self.assertIn("-storepass:env", command)
        self.assertIn("-keypass:env", command)
        self.assertEqual(PASSWORD_VARIABLE, command[command.index("-storepass:env") + 1])

    def test_creates_a_pkcs12_rsa_key(self):
        command = keytool_command(Path("/keys/k"))

        self.assertEqual("PKCS12", command[command.index("-storetype") + 1])
        self.assertEqual("RSA", command[command.index("-keyalg") + 1])
        self.assertEqual("bindery", command[command.index("-alias") + 1])

    def test_reads_the_sha256_fingerprint(self):
        listing = "Alias name: bindery\nCertificate fingerprints:\n\t SHA1: 11:22\n\t SHA256: AA:BB:CC\n"

        self.assertEqual("AA:BB:CC", sha256_fingerprint(listing))


class EnvironmentTests(unittest.TestCase):
    def test_adds_only_the_missing_deployment_policies(self):
        existing = [{"name": "dev", "type": "branch"}, {"name": "v*", "type": "branch"}]

        missing = missing_policies(existing)

        self.assertEqual([{"name": "main", "type": "branch"}, {"name": "v*", "type": "tag"}], missing)

    def test_finds_existing_key_secrets(self):
        names = ["OTHER", "BINDERY_KEYSTORE_PASSWORD"]

        self.assertEqual(["BINDERY_KEYSTORE_PASSWORD"], existing_key_secrets(names))


class FolderTests(unittest.TestCase):
    def test_a_folder_inside_the_repository_is_refused(self):
        repository = Path("/home/anna/Bindery")

        self.assertTrue(is_inside(repository / "keys", repository))
        self.assertTrue(is_inside(repository, repository))
        self.assertFalse(is_inside(Path("/home/anna/bindery-release-key"), repository))

    def test_use_existing_needs_keystore_and_password(self):
        with tempfile.TemporaryDirectory() as directory:
            folder = Path(directory)
            (folder / PASSWORD_FILE).write_text("secret\n", encoding="utf-8")

            with self.assertRaises(SetupError):
                read_existing(folder)


if __name__ == "__main__":
    unittest.main()
