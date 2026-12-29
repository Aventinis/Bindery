# Releasing Bindery

Releases are built by GitHub Actions ([`.github/workflows/release.yml`](../.github/workflows/release.yml)).
Nobody builds or signs an APK by hand.

| Event | Result |
|---|---|
| A pull request is merged into `dev` | **Pre-release** `v<version>-dev.<n>` with a signed APK |
| A tag `vX.Y.Z` is pushed for a commit on `main` | **Release** `vX.Y.Z` with a signed APK, marked as latest |
| A pull request changes release files | Release build signed with a throwaway key; nothing is published |

Each release has `Bindery-<version>.apk` and `Bindery-<version>.apk.sha256`. The release notes list the
pull requests merged since the previous release; their titles are Conventional Commits.

## Versions

- **Version name:** `ApplicationDisplayVersion` in
  [`src/Bindery.App/Bindery.App.csproj`](../src/Bindery.App/Bindery.App.csproj) is the version of the
  *next* release. Pre-releases append `-dev.<n>`.
- **Version code:** the run number of the release workflow. It only grows, across pre-releases and
  releases alike, so every published APK installs over every earlier one. **Do not rename
  `release.yml`**: GitHub would start counting again from 1, and new APKs would be refused as downgrades.
- Local builds keep version code 1 and are never published.

The workflow refuses a pre-release when the version in the project file is already released, and a
release when the tag does not match the project file or is not on `main`.

## Debug and release builds

Release builds are `io.github.aventinis.bindery`, signed with the release key. Debug builds are a
separate app, `io.github.aventinis.bindery.debug` ("Bindery Dev"): Android refuses to install an app
over one signed with a different key, so the two must not share an application id. The developer tools
(`tools/acceptance`, `tools/scan_stress`, the OCR lab) work with the debug app, because `run-as` only
works with debuggable apps.

## The signing key

All releases are signed with one key. **If it is lost, no update can be installed over an existing
Bindery.** Users would have to uninstall the app, losing their books, and install again.

### Create it (once)

Needs a JDK (`keytool`) and the GitHub CLI, signed in with admin rights on the repository:

```bash
python3 tools/release/create_signing_key.py
```

The script:

1. generates `bindery-release.keystore` (PKCS12, RSA 4096, alias `bindery`) with a random password
   in `~/bindery-release-key/` – never inside the repository;
2. creates the GitHub environment `release`, whose secrets only runs from `dev`, `main` and `v*` tags
   can read;
3. stores `BINDERY_KEYSTORE_BASE64` and `BINDERY_KEYSTORE_PASSWORD` as secrets of that environment
   (through stdin, never printed);
4. prints the certificate's SHA-256 fingerprint.

It stops if a keystore or the secrets already exist. If only the upload failed, run it again with
`--use-existing`.

### Back it up

Put `bindery-release.keystore` and `bindery-release.password` from `~/bindery-release-key/` into your
password manager (as an attachment and a note), or into another encrypted backup. Note the certificate
fingerprint there too. The secrets on GitHub cannot be read back.

### How the workflow uses it

The build job compiles and tests without access to the key. The publish job runs only on pushes,
in the `release` environment. It decodes the keystore into the runner's temp folder, re-signs the APK with
`apksigner` ([`tools/release/sign_apk.py`](../tools/release/sign_apk.py)), deletes the keystore, and
creates the GitHub release. The signing script also fails if the APK requests a network permission:
release builds must stay offline.

## Making a release

1. **Version:** on `dev`, `ApplicationDisplayVersion` must be the version you want to release
   (e.g. `0.2.0`). If not, change it in a pull request into `dev`.
2. **Release PR:** open a pull request `dev` → `main`. The maintainer merges it.
3. **Tag** the merge commit on `main`:

   ```bash
   git fetch origin
   git tag v0.2.0 origin/main
   git push origin v0.2.0
   ```

   The workflow builds, signs and publishes release `v0.2.0`.
4. **Next version:** raise `ApplicationDisplayVersion` on `dev` (e.g. to `0.3.0`) in a pull request.
   Until then the pre-release build on `dev` stops with a hint, because `0.2.0` is already released.

## Checking a release

```bash
sha256sum -c Bindery-0.2.0.apk.sha256
apksigner verify --print-certs Bindery-0.2.0.apk   # certificate SHA-256 = the fingerprint you noted
```

Install it over the previous release on a phone (`adb install -r Bindery-0.2.0.apk`): the books must
still be there.
