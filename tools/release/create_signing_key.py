"""Creates Bindery's release signing key once and hands it to GitHub Actions (#20).

    python3 tools/release/create_signing_key.py

1. Generates a keystore with one RSA key (alias "bindery") and a random password, in a folder outside the
   repository (default ~/bindery-release-key).
2. Creates the GitHub environment "release", usable only from dev, main and v* tags.
3. Stores the keystore and its password as secrets of that environment. They go to gh on stdin and are
   never printed.

Every release must be signed with this key: Android installs an update only over an app signed with the
same key. Back up the folder (keystore + password file) in your password manager. A lost key means
users have to uninstall Bindery, and lose their books, to install a newer release.

The script refuses to replace a key: it stops if the keystore file or the secrets already exist. With
--use-existing it uploads a keystore created earlier, e.g. after a failed upload.
"""

import argparse
import base64
import json
import os
import secrets
import shutil
import subprocess
import sys
from pathlib import Path

ENVIRONMENT = "release"
ALIAS = "bindery"
KEYSTORE_SECRET = "BINDERY_KEYSTORE_BASE64"
PASSWORD_SECRET = "BINDERY_KEYSTORE_PASSWORD"
SECRET_NAMES = (KEYSTORE_SECRET, PASSWORD_SECRET)
KEYSTORE_FILE = "bindery-release.keystore"
PASSWORD_FILE = "bindery-release.password"
PASSWORD_VARIABLE = "BINDERY_KEYSTORE_PASSWORD"
DEFAULT_FOLDER = Path.home() / "bindery-release-key"
# Runs of the release workflow may use the environment's secrets only from these refs.
DEPLOYMENT_POLICIES = (
    {"name": "dev", "type": "branch"},
    {"name": "main", "type": "branch"},
    {"name": "v*", "type": "tag"},
)
VALIDITY_DAYS = 36500
KEY_SIZE = 4096


class SetupError(Exception):
    """A reason to stop before anything is changed or replaced."""


def keytool_command(keystore: Path) -> list[str]:
    """Generates the key; the password comes from the environment variable, never the command line."""
    return [
        "keytool", "-genkeypair",
        "-keystore", str(keystore),
        "-storetype", "PKCS12",
        "-alias", ALIAS,
        "-keyalg", "RSA",
        "-keysize", str(KEY_SIZE),
        "-validity", str(VALIDITY_DAYS),
        "-dname", "CN=Bindery",
        "-storepass:env", PASSWORD_VARIABLE,
        "-keypass:env", PASSWORD_VARIABLE,
    ]


def fingerprint_command(keystore: Path) -> list[str]:
    return [
        "keytool", "-list", "-v",
        "-keystore", str(keystore),
        "-alias", ALIAS,
        "-storepass:env", PASSWORD_VARIABLE,
    ]


def sha256_fingerprint(keytool_listing: str) -> str:
    for line in keytool_listing.splitlines():
        label, _, value = line.strip().partition(":")

        if label.strip() == "SHA256":
            return value.strip()

    return ""


def missing_policies(existing: list[dict]) -> list[dict]:
    present = {(policy.get("name"), policy.get("type", "branch")) for policy in existing}
    return [policy for policy in DEPLOYMENT_POLICIES if (policy["name"], policy["type"]) not in present]


def existing_key_secrets(names: list[str]) -> list[str]:
    return [name for name in SECRET_NAMES if name in names]


def is_inside(folder: Path, repository: Path) -> bool:
    resolved = folder.resolve()
    root = repository.resolve()
    return resolved == root or root in resolved.parents


class Commands:
    """Runs keytool and gh; the only part that touches the outside world."""

    def __init__(self, repository: str) -> None:
        self.repository = repository

    def run(self, command: list[str], stdin: str | None = None, env: dict | None = None) -> str:
        result = subprocess.run(command, input=stdin, capture_output=True, text=True, env=env)

        if result.returncode != 0:
            raise SetupError(f"{command[0]} {command[1]} failed: {result.stderr.strip()}")

        return result.stdout

    def gh_api(self, path: str, method: str = "GET", body: dict | None = None) -> dict:
        command = ["gh", "api", "--method", method, f"repos/{self.repository}/{path}"]

        if body is not None:
            command += ["--input", "-"]

        output = self.run(command, json.dumps(body) if body is not None else None)
        return json.loads(output) if output.strip() else {}

    def secret_names(self) -> list[str]:
        command = ["gh", "secret", "list", "--env", ENVIRONMENT, "--repo", self.repository, "--json", "name"]
        result = subprocess.run(command, capture_output=True, text=True)

        # The environment does not exist yet, so it holds no secrets.
        if result.returncode != 0:
            return []

        return [entry["name"] for entry in json.loads(result.stdout or "[]")]

    def set_secret(self, name: str, value: str) -> None:
        self.run(["gh", "secret", "set", name, "--env", ENVIRONMENT, "--repo", self.repository], stdin=value)


def password_environment(password: str) -> dict:
    environment = dict(os.environ)
    environment[PASSWORD_VARIABLE] = password
    return environment


def check_tools() -> None:
    for tool in ("keytool", "gh"):
        if shutil.which(tool) is None:
            raise SetupError(f"{tool} is not on the PATH (keytool comes with the JDK, gh is the GitHub CLI)")


def create_keystore(commands: Commands, folder: Path) -> str:
    keystore = folder / KEYSTORE_FILE
    password_file = folder / PASSWORD_FILE

    if keystore.exists() or password_file.exists():
        raise SetupError(f"{folder} already holds a key - use --use-existing to upload it, never replace it")

    folder.mkdir(mode=0o700, parents=True, exist_ok=True)
    password = secrets.token_urlsafe(32)
    commands.run(keytool_command(keystore), env=password_environment(password))
    keystore.chmod(0o600)
    password_file.write_text(password + "\n", encoding="utf-8")
    password_file.chmod(0o600)
    return password


def read_existing(folder: Path) -> str:
    keystore = folder / KEYSTORE_FILE
    password_file = folder / PASSWORD_FILE

    if not keystore.exists() or not password_file.exists():
        raise SetupError(f"{folder} holds no {KEYSTORE_FILE} with {PASSWORD_FILE}")

    return password_file.read_text(encoding="utf-8").strip()


def prepare_environment(commands: Commands) -> None:
    commands.gh_api(
        f"environments/{ENVIRONMENT}",
        "PUT",
        {"deployment_branch_policy": {"protected_branches": False, "custom_branch_policies": True}},
    )
    listing = commands.gh_api(f"environments/{ENVIRONMENT}/deployment-branch-policies")

    for policy in missing_policies(listing.get("branch_policies", [])):
        commands.gh_api(f"environments/{ENVIRONMENT}/deployment-branch-policies", "POST", policy)


def upload(commands: Commands, folder: Path, password: str) -> None:
    keystore = (folder / KEYSTORE_FILE).read_bytes()
    commands.set_secret(KEYSTORE_SECRET, base64.b64encode(keystore).decode("ascii"))
    commands.set_secret(PASSWORD_SECRET, password)


def repository_name() -> str:
    result = subprocess.run(
        ["gh", "repo", "view", "--json", "nameWithOwner", "--jq", ".nameWithOwner"],
        capture_output=True,
        text=True,
    )

    if result.returncode != 0:
        raise SetupError("gh cannot tell the repository - run this inside the clone or pass --repo")

    return result.stdout.strip()


def setup(arguments: argparse.Namespace) -> str:
    check_tools()
    folder = arguments.folder.expanduser()

    if is_inside(folder, Path(__file__).resolve().parents[2]):
        raise SetupError(f"{folder} is inside the repository - keep the key out of it")

    commands = Commands(arguments.repo or repository_name())
    already = existing_key_secrets(commands.secret_names())

    if already:
        raise SetupError(
            f"the environment '{ENVIRONMENT}' already has {', '.join(already)} - a release key exists. "
            "Replacing it would stop updates from installing; delete the secrets on GitHub only on purpose"
        )

    password = read_existing(folder) if arguments.use_existing else create_keystore(commands, folder)
    prepare_environment(commands)
    upload(commands, folder, password)
    listing = commands.run(fingerprint_command(folder / KEYSTORE_FILE), env=password_environment(password))
    return sha256_fingerprint(listing)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--folder", type=Path, default=DEFAULT_FOLDER, help="where the keystore is kept")
    parser.add_argument("--repo", help="owner/name of the GitHub repository (default: this clone's)")
    parser.add_argument("--use-existing", action="store_true", help="upload the keystore already in --folder")
    arguments = parser.parse_args()

    try:
        fingerprint = setup(arguments)
    except SetupError as error:
        print(f"Stopped: {error}", file=sys.stderr)
        return 1

    # Only names and places are printed, never the password or the keystore.
    folder = arguments.folder.expanduser()
    print("Release key ready. Both secrets are set in the GitHub environment 'release'.")
    print(f"Certificate SHA-256: {fingerprint}")
    print()
    print(f"Back up the folder {folder} now (keystore and password file),")
    print("e.g. as an attachment and a note in your password manager. Without them no update can be signed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
