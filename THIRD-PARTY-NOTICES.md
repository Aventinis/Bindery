# Third-party notices

Bindery is MIT-licensed (see [LICENSE](LICENSE)). The app bundles the following third-party files besides its NuGet
packages, which `Directory.Packages.props` lists with their versions. Showing these notices in the app is tracked in #108.

## Material Symbols (icon font and notification icon)

- Files: `src/Bindery.App/Resources/Fonts/MaterialSymbolsOutlined.ttf`,
  `src/Bindery.App/Platforms/Android/Resources/drawable/ic_stat_processing.xml`
- Source: [google/material-design-icons](https://github.com/google/material-design-icons), commit
  `10ecc14790612ca8fd164e3f4ffe9c16fc50d5b7`, files `variablefont/MaterialSymbolsOutlined[FILL,GRAD,opsz,wght].ttf`
  and `symbols/web/document_scanner/materialsymbolsoutlined/document_scanner_24px.svg`
- Changes: the font is fixed to one instance (FILL 0, GRAD 0, opsz 24, wght 400) and reduced to the glyphs listed
  in `src/Bindery.App/Resources/Styles/IconGlyphs.cs` (see docs/development.md); the SVG path is converted to an
  Android vector drawable
- License: Apache License 2.0, Copyright Google LLC – https://www.apache.org/licenses/LICENSE-2.0

## Open Sans (text font)

- Files: `src/Bindery.App/Resources/Fonts/OpenSans-Regular.ttf`, `OpenSans-Semibold.ttf` (from the .NET MAUI
  project template)
- License: SIL Open Font License 1.1, Copyright The Open Sans Project Authors – https://openfontlicense.org
