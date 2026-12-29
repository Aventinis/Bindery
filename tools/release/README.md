# Release tools

Scripts used by the release workflow (`.github/workflows/release.yml`) and, once, by the maintainer.
Standard library only. The whole process is described in [docs/releasing.md](../../docs/releasing.md).

| Script | Used by | Does |
|---|---|---|
| `release_version.py` | workflow | Version name, version code and tag of a build; refuses a release that does not fit |
| `sign_apk.py` | workflow | Signs the APK with `apksigner`, checks the signature and that no network permission is requested, writes the `.sha256` file |
| `create_signing_key.py` | maintainer, once | Creates the release key, the GitHub environment `release` and its secrets |

Tests:

```bash
python3 -m unittest
```
