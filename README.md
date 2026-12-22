# Bindery

[![CI](https://github.com/Aventinis/Bindery/actions/workflows/ci.yml/badge.svg?branch=dev)](https://github.com/Aventinis/Bindery/actions/workflows/ci.yml?query=branch%3Adev)

Offline book digitizer for Android: scan your physical books two pages at a time, turn them into text via OCR and export them as EPUB e-books – then read them right in the same app. Page-by-page processing so 500-page books don't crash. Built with .NET MAUI.

## Building from source

Requirements:

- .NET SDK 10.0.4xx or later 10.0 feature band
- MAUI Android workload: `dotnet workload install maui-android`
- Android SDK (API 36) and a full JDK 17 or 21 (`JAVA_HOME` must point to it)

The MAUI tooling can install missing Android SDK packages and a JDK for you:

```bash
dotnet build src/Bindery.App -t:InstallAndroidDependencies -f net10.0-android \
  -p:AndroidSdkDirectory=$HOME/Android/Sdk -p:JavaSdkDirectory=$HOME/.local/share/java/microsoft-jdk \
  -p:AcceptAndroidSDKLicenses=True
```

Common commands:

```bash
dotnet test eng/Bindery.Libraries.slnf                       # libraries + tests, no Android toolchain needed
dotnet test                                              # everything
dotnet build src/Bindery.App -f net10.0-android -t:Run   # build and launch on a connected device
dotnet format --verify-no-changes                        # code style check
```

## License

[MIT](LICENSE)
