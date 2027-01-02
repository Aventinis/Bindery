# Development setup

Toolchain setup and device notes.

Part of the project documentation; [CLAUDE.md](../CLAUDE.md) says when to read it. Keep it current: a change
that alters what is described here updates this file in the same branch.

## Prerequisites

Prerequisites: .NET SDK 10.0.4xx, `maui-android` workload, Android SDK (default `~/Android/Sdk`), and a
**full JDK 17 or 21** (a JRE is not enough); for the reader's web part Node.js 22. If `JAVA_HOME` does not point to one, the build fails with
`XA5300`; the MAUI tooling can install Microsoft OpenJDK into a folder of your choice:

```bash
dotnet workload install maui-android
dotnet build src/Bindery.App -t:InstallAndroidDependencies -f net10.0-android \
  -p:AndroidSdkDirectory=$HOME/Android/Sdk -p:JavaSdkDirectory=$HOME/.local/share/java/microsoft-jdk \
  -p:AcceptAndroidSDKLicenses=True
export JAVA_HOME=$HOME/.local/share/java/microsoft-jdk   # e.g. in ~/.zshrc
```

## Icon font

The app's icons come from `src/Bindery.App/Resources/Fonts/MaterialSymbolsOutlined.ttf`. The file is not the whole
font: it is one instance (outlined, weight 400, 24 dp) of Material Symbols, reduced to the glyphs that
`src/Bindery.App/Resources/Styles/IconGlyphs.cs` lists. A new icon therefore needs three steps:

1. Look up its codepoint in the `.codepoints` file next to the font in
   [google/material-design-icons](https://github.com/google/material-design-icons/tree/master/variablefont).
2. Add a constant to `IconGlyphs` with that codepoint.
3. Build the font again with [fonttools](https://github.com/fonttools/fonttools) (MIT). Use a virtual environment,
   because it is only needed here and not by the app or `tools/`. Then update the commit in
   `THIRD-PARTY-NOTICES.md` if you took a newer font:

```bash
python3 -m venv /tmp/fonttools && /tmp/fonttools/bin/pip install fonttools
curl -sSfLo /tmp/symbols.ttf \
  "https://raw.githubusercontent.com/google/material-design-icons/<commit>/variablefont/MaterialSymbolsOutlined%5BFILL%2CGRAD%2Copsz%2Cwght%5D.ttf"
/tmp/fonttools/bin/fonttools varLib.instancer /tmp/symbols.ttf FILL=0 GRAD=0 opsz=24 wght=400 -o /tmp/static.ttf
/tmp/fonttools/bin/pyftsubset /tmp/static.ttf --no-hinting --layout-features='' \
  --unicodes="$(grep -oE '\\u[0-9a-f]{4}' src/Bindery.App/Resources/Styles/IconGlyphs.cs | sed 's/\\u/U+/' | paste -sd, -)" \
  --output-file=src/Bindery.App/Resources/Fonts/MaterialSymbolsOutlined.ttf
```

A glyph that is missing from the font shows as an empty box.

## Devices

Deploying to Xiaomi/MIUI phones fails with `INSTALL_FAILED_USER_RESTRICTED` if the phone's screen is
locked or *Install via USB* is disabled in the developer options – unlock the phone and confirm the
install prompt.

Never deploy a **Release** build with `-t:Install` or `-t:Run` to a phone whose data you want to keep: the
Release configuration deploys an app bundle, and the SDK uninstalls the app – data included – before it
installs the new one; if the install then fails, the app and its books are gone. To try the release
configuration, build an APK and install it over the existing app, which keeps the data:

```bash
dotnet build src/Bindery.App -f net10.0-android -c Release -t:SignAndroidPackage \
  -p:AndroidPackageFormats=apk -p:ApplicationId=io.github.aventinis.bindery.debug
adb install -r src/Bindery.App/bin/Release/net10.0-android/io.github.aventinis.bindery.debug-Signed.apk
```

The install only succeeds if the APK is signed with the same key as the installed app
(`apksigner verify --print-certs`). Run `dotnet clean src/Bindery.App -f net10.0-android` before the next
Debug deploy; a Debug build on top of Release artifacts can crash at start.

Development happens on Linux (Fedora). iOS/Mac Catalyst cannot be built here – do not add them as
targets unless explicitly requested.
