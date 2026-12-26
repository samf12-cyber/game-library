# Merge notes — Sam's two versions (2026-12-26)

Merged by Muse at Sam's request from:
- GameShelf (Sam's version, 25 source files)
- GameShelf-clean (version before last edit, 44 source files)

## Result
GameShelf-clean is a strict superset: every feature in Sam's version
exists in clean in a more developed form. The merged tree therefore
takes clean as the base, with nothing from Sam's version lost:

- App shell: clean has Startup/ (logging, paths, service registration),
  Views/MainWindow (139 lines vs Sam's 20-line placeholder), themes,
  styles, appsettings, global exception handling.
- Core: clean GameLibraryService adds absolute-path validation and
  immutable update pattern over Sam's version.
- Tests: clean has unit + integration + App.Tests; Sam's Tests project
  had no test files.
- Docs: clean has docs/architecture.md; central package management
  (Directory.Packages.props), global.json, CONTRIBUTORS.md.

## Differences in Sam's version not carried over (superseded)
- Simpler inline Serilog/DI setup in App.xaml.cs (clean: Startup folder)
- MainWindow at project root (clean: Views/)
- Inline package versions in csproj (clean: central Directory.Packages.props)

## Next
Asad's version (Game-Library zip, glass-variants UI prototype) to be
merged against this result as the third side.

## Three-way merge with Asad's version (2026-12-26)
Asad's Game-Library zip: app shell base + prototypes/glass-variants
(Soft Glass / Liquid Glass design system, 7 glass controls, tokens,
themes, COMPARISON.md, INTEGRATION.md, screenshots). His Core/
Infrastructure source was absent (project files only), so backend,
tests and MainViewModel (DI scope factory) come from the Sam/clean
merge. Asad's prototypes/ folder is brought in whole, unchanged.
Next phase: integrate glass design system into production app
following prototypes/glass-variants/INTEGRATION.md.

## Glass integration phase (2026-12-26)
Glass design system integrated into the production shell (scoped merge in
MainWindow.Resources; Soft/Liquid runtime toggle). See INTEGRATION_STATUS.md
for what was ported, the key-collision approach, and verification limits
(build/test still need a .NET 10 / Windows machine).
