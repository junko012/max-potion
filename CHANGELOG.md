# Changelog — Max Potion (app)

Format: [SemVer](https://semver.org/). The database has its own changelog in
[max-potion-database](https://github.com/junko012/max-potion-database).

## [1.1.0]

### Changed
- Now runs on .NET 10 (still bundled; nothing to install).
- macOS 14 or newer is required.
- Updated the save engine to PKHeX.Core 26.10.18.
- Legends: Z-A: Mewtwo, Espeon, Umbreon, Pupitar, Hoopa, Volcanion and Zygarde (50% and 10% forms), plus Galarian Stunfisk and Hisuian Avalugg, Sliggoo and Goodra, can now be created (they are legal in the new PKHeX).

- Uses database schema 2 (data version 2026.12.0, rebuilt from PKHeX.Core 26.10.18): which species and forms are offered when creating a Pokémon now follows the new engine. Apps of the 1.0.x line keep using schema 1.

### Added
- **About** now shows the loaded `pokemon.db` version next to PKHeX.Core, Avalonia and .NET.
- **Version indicator.** The top bar of the main window (left of Tips, Notebook and Save) shows a Poké Ball with a green top when you run the latest release and an amber top with "Version X is available" when there is a newer one (click to open the releases page); the same indicator appears in About. The app asks GitHub once when it starts (and again when you open About if there was no answer). Without a connection nothing is shown. No other network request is made and nothing about you or your saves is sent.
- The Pokémon picker now shows how many results are species and how many are form cards (for example "328 species · 88 forms"); the species number matches the total of the Pokédex.

### Fixed
- The legality panel and the review window now react to ribbons you tick or untick (before, a ribbon that made a Pokémon illegal was only flagged after exporting and reopening the save).

## [1.0.3]

### Fixed
- The loading screen now shows the real app version (it was always `v0.1.0`).
- The `.deb` package accepts `libicu78`, the ICU version shipped by Ubuntu 26.04.

## [1.0.2]

### Fixed
- **Bag changes were not saved.** In 1.0.0 and 1.0.1, items added, changed or removed in the bag (including PC item storage) appeared in the review window and the export reported success, but the exported save kept the old items. All games were affected.
- After opening another save or discarding edits, the bag could keep showing the previous quantities.
- A value changed back to its original after an export is now saved by the next export.
- Cancelling the save dialog during an export no longer applies the pending edits to the open save.
- Legends Z-A: items that the bundled PKHeX.Core version cannot store are no longer offered in the bag.

### Added
- If a bag item cannot be saved (for example, the pocket is full), the export is cancelled and the affected items are listed in the status bar.

## [1.0.1]

### Added
- Adjustable interface size (90% to 200%): − / + buttons in the status bar, Preferences → Interface size, or Ctrl +/−/0. The setting is remembered between sessions. Dropdown menus and tooltips are not scaled.

### Fixed
- The `.rpm` signature now verifies on older rpm versions (rpm 4.x, e.g. openSUSE Leap). The 1.0.0 `.rpm` was signed, but with the newer rpm 6 signature format, which older rpm versions reported as "unsigned". 1.0.1 adds the classic signature, and the release workflow now stops if it is missing. (`SHA256SUMS.txt.asc` was already valid in 1.0.0.)

## [1.0.0] — first public release

- Native Linux Pokémon save file editor (Avalonia / .NET 9 / PKHeX.Core); also available for Windows and macOS.
- Party, boxes, Pokémon (IVs/EVs, moves, nature, ability, held item, ribbons, origin…), bag and trainer.
- Interface in 13 languages.
- Bundled database (`pokemon.db`); the app checks its compatibility at startup and falls back to read-only mode if needed.
- Numeric and date fields limited to the valid type and range.
- Packages: `.tar.gz`, `.deb`, `.rpm` (Linux), `.zip` (Windows) and `.dmg` (macOS, not notarized).
