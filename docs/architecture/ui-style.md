# UI style

The app's visual language: colour and size tokens, shared styles and icons. Read it before changing a screen's XAML
or adding a control.

Part of the project documentation; [CLAUDE.md](../../CLAUDE.md) says when to read it. Keep it current: a change
that alters what is described here updates this file in the same branch.

## Rules

- **Screens use tokens and styles, never values.** Feature XAML takes colours from `Resources/Styles/Colors.xaml`
  and font sizes from `Resources/Styles/Dimensions.xaml`, mostly through the styles in `Styles.xaml`. Code that
  needs a colour uses `AppColors.Get("<token>")`. `StyleRulesTests` in `Bindery.Architecture.Tests` fails on
  hex colours, named colours other than `Transparent`, and numeric font sizes in `Features/**/*.xaml` and
  `AppShell.xaml`, and on `Color.From…`/`Colors.…` in feature code.
- **The one exception: the reader's palettes.** `ReaderPalette.cs` holds the light, sepia and night colours of
  the book page. They are content the user chooses (#16), not app chrome. Reader chrome drawn on them (the settings
  panel) uses the palette's own ink and `NeutralFill`, which suits all three.
- **Light and dark.** Every themed token exists as `<Name>Light` and `<Name>Dark`. Use it through
  `{AppThemeBinding Light={StaticResource <Name>Light}, Dark={StaticResource <Name>Dark}}`, or through a style
  that does. Colours over the camera preview and photos (`OnOverlay`, `Overlay…`, `PhotoBackground`) and marks drawn
  into photos (`PhotoMark…`) stay the same in both themes.
- **Spacing** tokens (`Space1`–`Space6`: 4–32) exist. Screens still use numbers for padding and margins; they move
  to the tokens in the screen pass of #69.

## Colours

Ink blue, in Material 3 roles; all text/background pairs below reach WCAG AA (at least 5.6:1).

| Token | Light | Dark | Used for |
|---|---|---|---|
| `Primary` / `OnPrimary` | #2D5F8A / #FFFFFF | #9FCAFF / #003258 | filled buttons, selection, part badges |
| `PrimaryContainer` / `OnPrimaryContainer` | #D2E4FF / #001D36 | #0F4A73 / #D2E4FF | tonal buttons, arrows |
| `Surface` / `OnSurface` | #FAF9F6 / #1A1C1E | #121416 / #E2E2E6 | page background, text |
| `SurfaceContainer` | #ECEDF0 | #1F2123 | placeholders behind covers and thumbnails |
| `OnSurfaceVariant` | #43474E | #C3C6CF | secondary text (`Caption`), icons |
| `Outline` / `OutlineVariant` | #73777F / #C3C6CF | #8D9199 / #43474E | outlined buttons, borders |
| `InverseSurface` / `InverseOnSurface` | #2F3033 / #F1F0F4 | #E2E2E6 / #2F3033 | neutral badges |
| `Warning` / `OnWarning` | #9A5200 / #FFFFFF | #FFB870 / #2E1500 | uncertain words and pages, outdated e-book |
| `Error` / `OnError` | #BA1A1A / #FFFFFF | #FFB4AB / #690005 | errors, failed pages, missing text |

The Android status bar is set in `Platforms/Android/Resources/values/colors.xml` (#1B4468). The app icon and
splash background are set in `Bindery.App.csproj` and `Resources/AppIcon/appicon.svg` (#2D5F8A).

## Type scale and sizes

`FontSizeLabel` 11 (badges), `FontSizeBodySmall` 13 (hints, states), `FontSizeBody` 14 (default),
`FontSizeBodyLarge` 16 (list titles, input), `FontSizeTitle` 18, `FontSizeTitleLarge` 22, `FontSizeHeadline` 24,
`FontSizeIcon` 24. Corner radii: `CornerSmall` 4, `CornerMedium` 8, `CornerLarge` 16, `CornerButton` 20 (pill
buttons), `CornerIconButton` 24. Touch targets: `TouchTarget` 48; `CompactButtonHeight` 36 is kept for buttons
inside a line of text until the accessibility pass of #69.

## Styles

Implicit styles cover Page, Shell, Label, Button (filled, primary), Entry, Editor, Picker, Switch, CheckBox,
ActivityIndicator, ProgressBar and Border. An explicit style replaces the implicit one instead of adding to it.
The named styles are therefore based on `BaseLabel` or `BaseButton`; a new named style should be too.

- Labels: `SubHeadline` (the largest text of a screen), `RowTitle`, `Caption`, `WarningText`, `ErrorText`,
  `OverlayText`, `OverlayMessage`, badges (`Badge`, `PrimaryBadge`, `WarningBadge`, `ErrorBadge`, `OverlayBadge`).
- Buttons:
  - the implicit filled button for the main action;
  - `TonalButton` and `OutlinedButton` beside it;
  - `CompactButton`, `CompactTonalButton` and `CompactOutlinedButton` inside a line of text;
  - `WarningChip` for uncertain words;
  - `IconButton` and `TonalIconButton`;
  - for the camera: `OverlayButton`, `OverlayIconButton` and `ShutterButton`.
- Others: `Placeholder` (Border), `PhotoArea` and `OverlayStrip` (Grid), `OverlayActivity`.

## Icons

Icons come from a bundled font: Material Symbols Outlined (Apache 2.0, see `THIRD-PARTY-NOTICES.md`). The font is
reduced to the glyphs in `IconGlyphs`. Adding an icon means building the font again (docs/development.md).

- **Buttons:** `Style="{StaticResource IconButton}"` (or another icon style) and
  `Text="{x:Static styles:IconGlyphs.<Name>}"`. Always add `SemanticProperties.Description` with the action's
  string, so TalkBack reads it.
- **Toolbar items:** `IconImageSource="{controls:Icon Glyph={x:Static styles:IconGlyphs.<Name>}}"`. Keep `Text`:
  Android shows it on a long press and reads it out. Rare or destructive actions stay text items with
  `Order="Secondary"` in the overflow menu.
- Main actions with a label (export, share, save, next uncertain word) stay text buttons.
