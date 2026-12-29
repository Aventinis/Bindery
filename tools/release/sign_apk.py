"""Signs a release APK with the release key and checks it before it is published (#20).

    BINDERY_KEYSTORE_PASSWORD=... python3 sign_apk.py --apk built.apk --keystore release.keystore \
        --output dist/Bindery-0.2.0.apk

The build signs its APK with a debug key; apksigner replaces that signature. The script then

- verifies the signature and prints the certificate's SHA-256,
- fails if the APK asks for a network permission (Bindery is offline, the release manifest removes them),
- writes <output>.sha256 next to the APK ("<hash>  <file name>", as sha256sum -c expects).

Uses apksigner, zipalign and aapt2 from the newest Android build-tools under $ANDROID_HOME.
"""

import argparse
import hashlib
import os
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

ALIAS = "bindery"
PASSWORD_VARIABLE = "BINDERY_KEYSTORE_PASSWORD"
FORBIDDEN_PERMISSIONS = ("android.permission.INTERNET", "android.permission.ACCESS_NETWORK_STATE")
_PERMISSION = re.compile(r"uses-permission(?:-sdk-23)?: name='([^']+)'")
_CERTIFICATE_SHA256 = re.compile(r"certificate SHA-256 digest: ([0-9a-f]+)")
_HASH_CHUNK = 1024 * 1024


class SigningError(Exception):
    pass


def newest_build_tools(versions: list[str]) -> str:
    """The highest build-tools version, compared by numbers (34.0.0 before 35.0.0, rc versions last)."""
    if not versions:
        raise SigningError("no Android build-tools found - is ANDROID_HOME set?")

    return max(versions, key=_version_key)


def _version_key(version: str) -> tuple:
    numbers = re.findall(r"\d+", version)
    is_final = "rc" not in version
    return tuple(int(number) for number in numbers[:3]) + (is_final,)


def permissions(aapt2_output: str) -> list[str]:
    return _PERMISSION.findall(aapt2_output)


def forbidden(requested: list[str]) -> list[str]:
    return [permission for permission in requested if permission in FORBIDDEN_PERMISSIONS]


def certificate_sha256(apksigner_output: str) -> str:
    match = _CERTIFICATE_SHA256.search(apksigner_output)
    return match[1] if match else ""


def checksum_line(digest: str, file_name: str) -> str:
    return f"{digest}  {file_name}\n"


def sha256_of(path: Path) -> str:
    digest = hashlib.sha256()

    with path.open("rb") as file:
        for chunk in iter(lambda: file.read(_HASH_CHUNK), b""):
            digest.update(chunk)

    return digest.hexdigest()


def build_tools_directory() -> Path:
    sdk = os.environ.get("ANDROID_HOME") or os.environ.get("ANDROID_SDK_ROOT")

    if not sdk:
        raise SigningError("ANDROID_HOME is not set")

    root = Path(sdk) / "build-tools"
    versions = [entry.name for entry in root.iterdir() if entry.is_dir()] if root.is_dir() else []
    return root / newest_build_tools(versions)


def run(command: list[str]) -> str:
    result = subprocess.run(command, capture_output=True, text=True)

    if result.returncode != 0:
        raise SigningError(f"{Path(command[0]).name} failed: {(result.stderr or result.stdout).strip()}")

    return result.stdout


def aligned_copy(tools: Path, apk: Path, directory: Path) -> Path:
    """apksigner needs a 4-byte aligned APK; the build's output usually is, else it is aligned again."""
    check = subprocess.run([str(tools / "zipalign"), "-c", "-p", "4", str(apk)], capture_output=True)

    if check.returncode == 0:
        return apk

    aligned = directory / "aligned.apk"
    run([str(tools / "zipalign"), "-p", "-f", "4", str(apk), str(aligned)])
    return aligned


def sign(apk: Path, keystore: Path, output: Path) -> str:
    if PASSWORD_VARIABLE not in os.environ:
        raise SigningError(f"{PASSWORD_VARIABLE} is not set")

    tools = build_tools_directory()
    output.parent.mkdir(parents=True, exist_ok=True)

    with tempfile.TemporaryDirectory() as work:
        source = aligned_copy(tools, apk, Path(work))
        run([
            str(tools / "apksigner"), "sign",
            "--ks", str(keystore),
            "--ks-key-alias", ALIAS,
            "--ks-pass", f"env:{PASSWORD_VARIABLE}",
            "--key-pass", f"env:{PASSWORD_VARIABLE}",
            # No .idsig file: the v4 signature is only for incremental installs over adb.
            "--v4-signing-enabled", "false",
            "--out", str(output),
            str(source),
        ])

    verification = run([str(tools / "apksigner"), "verify", "--print-certs", str(output)])
    requested = permissions(run([str(tools / "aapt2"), "dump", "permissions", str(output)]))
    bad = forbidden(requested)

    if bad:
        output.unlink()
        raise SigningError(f"the APK asks for {', '.join(bad)} - Bindery must stay offline")

    checksum = output.with_name(output.name + ".sha256")
    checksum.write_text(checksum_line(sha256_of(output), output.name), encoding="utf-8")
    return certificate_sha256(verification)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--apk", required=True, type=Path, help="the APK the build produced")
    parser.add_argument("--keystore", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path, help="the signed APK to write")
    arguments = parser.parse_args()

    if shutil.which("java") is None:
        print("::error::apksigner needs Java on the PATH", file=sys.stderr)
        return 1

    try:
        certificate = sign(arguments.apk, arguments.keystore, arguments.output)
    except SigningError as error:
        print(f"::error::{error}", file=sys.stderr)
        return 1

    print(f"Signed {arguments.output.name} (certificate SHA-256 {certificate})")
    return 0


if __name__ == "__main__":
    sys.exit(main())
