# Changelog — Max Potion (app)

Format: [SemVer](https://semver.org/). The database has its own changelog in
[max-potion-database](https://github.com/junko012/max-potion-database).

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
