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

## Devices

Deploying to Xiaomi/MIUI phones fails with `INSTALL_FAILED_USER_RESTRICTED` if the phone's screen is
locked or *Install via USB* is disabled in the developer options – unlock the phone and confirm the
install prompt.

Development happens on Linux (Fedora). iOS/Mac Catalyst cannot be built here – do not add them as
targets unless explicitly requested.
