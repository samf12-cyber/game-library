# Glass integration status (2026-12-27)

The Soft/Liquid glass design system from `prototypes/glass-variants` is now
integrated into the production app, following
`prototypes/glass-variants/INTEGRATION.md`. The prototype folder is kept
unchanged for review.

## v5 library wiring

On top of the v4 base, the frontend team (Asad and Reza) wired the library
screen to the existing backend according to `BACKEND_CONTRACT.md`:

- `MainViewModel` loads games through a scoped `IGameLibraryService`
  resolved via `IServiceScopeFactory`, preserving the backend order
  (`Title` ascending, then `AddedAt`) without re-sorting in the UI.
- The grid uses `GlassGameCard`; search uses `GlassSearchBox` and filters
  the already loaded list client-side by title. No backend search method
  was added.
- Loading, empty-library, no-search-results and error states are separate
  view-model states. In particular, an empty library is not conflated with
  a search that matches nothing.
- Add Game uses the `IFilePickerService` abstraction (WPF
  `FilePickerService` implementation, registered in DI). The default title
  is the executable file name without extension, `InstallDirectory` is the
  executable's folder, and `CoverImagePath` remains empty in v5. Cancelling
  the picker changes no state and shows no error. Because the backend
  validates only the path shape (absolute file path, title ≤ 200 chars,
  paths ≤ 1024 chars) and does not check file existence, the UI checks the
  selected file still exists before calling `AddGameAsync` and shows a
  clear moved/deleted message otherwise. Duplicate detection is by full
  normalized executable path, case-insensitive. After a successful add the
  library is reloaded via `GetAllGamesAsync` to preserve backend order.
- Expected backend failures are caught via their `GameShelfException` base
  class (`DuplicateGameException`, `GameValidationException`,
  `GameStorageException`) and mapped to a displayable `ErrorMessage`;
  unexpected failures are logged and shown as a generic retryable error.
- Backend timestamps are UTC; card display converts `AddedAt`/`LastPlayedAt`
  to local time and `TotalPlayTime` remains a `TimeSpan`. Load, Refresh and
  Add Game commands are disabled while loading, and each backend operation
  uses its own disposed DI scope.
- `GameCardViewModel` carries `TotalPlayTime` and `LastPlayedAt`. Favorite,
  launch and play-session interactions remain v6 work and are not wired in
  v5; the separate v6 backend layer has not been applied here.
- Soft Glass remains the default, Liquid Glass remains available, and the
  runtime theme toggle is unchanged.
- Next stage only (not in v5): the refreshed v6 backend layer
  (`GameShelf-v6-backend-8a6699a6.zip`, 108 files; 2 added / 5 changed vs
  the previous backend layer, and vs v4 the only App touch remains
  `ServiceRegistration.cs` DI) adds folder adding
  (`AddGamesFromFolderAsync` + `AddGamesResult`, needing an "Add folder"
  button and summary toast), `SetCoverAsync` (needing "Change cover" in the
  card context menu, with a no-cache image reload when the cover path is
  unchanged), `GeneratePlaceholderCoverAsync` (600x900 deterministic
  gradient PNG, title/initials overlaid by the frontend) and singleton
  `ICoverStore`. Reported backend verification: build 0 errors / 0
  warnings, tests 47/47 including 4 new cover/add tests. After v5, the
  frontend team applies that layer and reconciles
  `ServiceRegistration.cs`; the backend team re-verifies final build/tests.
  The stale line in its `BACKEND_V6.md` about the backend applying the
  layer is to be corrected at apply time to that decision.

## v6 backend layer and frontend wiring

The frontend team (Asad and Reza) applied the refreshed v6 backend layer on
top of the **verified v5** tree, not on v4 or the initial v5 package. The
verified v5 base included two backend-team fixes: `using System.IO;` in
`MainViewModel.cs` and the corrected `AddGameCommand_CancelledPicker`
expectation (`IsLibraryEmpty=false`, with an explanatory comment and no
implementation change). Its reported verification was: full solution build
with `EnableWindowsTargeting` at 0 warnings / 0 errors, `GameShelf.Tests`
37/37, and `App.Tests` 10/10 through a Linux source harness. Running the
actual testhost on Windows remains pending.

Applied/wired in v6:

- Core/Infrastructure/tests from the refreshed backend layer, including
  `Game.IsFavorite`, favorite/play-session APIs, `IGameLaunchService`,
  `IGameLauncher`/`ProcessGameLauncher`, folder adding, cover storage and
  `BACKEND_V6.md`. The stale `BACKEND_V6.md` line was corrected: the frontend
  team applies the layer and the backend team re-verifies final build/tests.
- `Startup/ServiceRegistration.cs` was reconciled so the v5
  `IFilePickerService` registration and the v6 registrations all remain:
  `IGameLauncher` and `ICoverStore` are singletons from Infrastructure, and
  `IGameLaunchService` is scoped in App service registration.
- `GameCardViewModel` now carries `IsFavorite`, running state, cover path and
  a cover cache-busting key alongside `TotalPlayTime` and UTC
  `LastPlayedAt` (displayed in local time). Cards show play time/last played,
  cover images with initials overlay, a favorite toggle and a Play button.
- Favorites filtering is available from the sidebar and composes with
  client-side search. Empty-library, no-search-results and no-favorites are
  separate states.
- Play resolves `IGameLaunchService` through `IServiceScopeFactory`, tracks
  the running game, disables that game's Play button while it runs, keeps the
  launch scope alive until exit so session recording can complete, and then
  refreshes play time/last played.
- Add Folder picks a folder, calls
  `AddGamesFromFolderAsync(folderPath, recursive: true)`, reloads the library
  and shows a summary toast with Added / SkippedDuplicates / Errors.
- Change Cover is in the card context menu, accepts PNG/JPG/WEBP/BMP, calls
  `SetCoverAsync`, and forces a no-cache image reload when the stored path is
  unchanged. Generate Placeholder Cover is also in the context menu; single
  Add Game generates a placeholder best-effort after adding, while folder add
  keeps the backend's automatic placeholder behaviour.
- Expected `GameShelfException`s map to `ErrorMessage`; unexpected failures
  are logged and shown as generic retryable errors. Conflicting commands are
  disabled during loading/adding/busy operations, and each backend operation
  uses its own disposed DI scope (the launch scope is disposed after exit).
- `App.Tests` was expanded for favorite/filter, Play running/refresh and
  launch errors, Add Folder summary, Change Cover cache-busting/invalid
  extension, and placeholder generation.

At that stage no final v6 build/test pass was claimed here: this Linux
environment has no `dotnet`, so v6 verification here was static only and the
backend team owned final build/test re-verification (later passed for
v6-final, as recorded below). Windows testhost/runtime confirmation remains
pending.

## v6 reconciliation (polished, single sequential v6)

Two parallel v6 integrations were reconciled into one polished tree. The
frontend `GameShelf-v6.zip` (113 files) is the canonical candidate; the
backend team's integrated `GameShelf-v6-full.zip` (112 files) was compared
file-by-file and behaviourally. Core/Infrastructure files are identical in
both; the only frontend-only file is `Converters/CoverImageConverter.cs`, and
13 files differed (docs, `MainViewModel`, `GameCardViewModel`,
`GlassGameCard`, `Cards.xaml`, `MainWindow.xaml`, the file-picker service and
`MainViewModelTests`).

Accepted from `v6-full`: clicking a card plays the game (in addition to the
explicit Play button and context-menu Play), and its context-menu label
style. The backend team's reported verification for `v6-full` was a full
build at 0 errors / 0 warnings, `GameShelf.Tests` 47/47, and `App.Tests`
compile-verified only (the Linux harness cannot compile the WPF `Brush` in
its `GameCardViewModel`); that verification belongs to `v6-full`, not to this
polished tree.

Not taken from `v6-full`, because the canonical frontend wiring is more
complete and keeps the view models WPF-free: `CoverBrush` on
`GameCardViewModel` (replaced by `CoverImageConverter` + `CoverCacheKey`
no-cache reload with initials overlay), default-interface-method picker
members returning `null` (explicit `PickFolder` / `PickCoverImageFile`
members are kept so fakes and implementations cannot silently no-op), and
reload-the-whole-library updates for favorite/cover/launch (in-place card
updates preserve running/favorite/cover state across filtering). The
polished tree keeps Favorites filtering, the Add Folder summary toast,
running-state tracking with Play disabled while running, refresh after exit,
Generate Placeholder Cover, initials overlay, cache-busting at an unchanged
cover path, play-time/last-played display, and the expanded
`MainViewModel` tests. Frontend polish in this reconciliation also uses
glass buttons inside the card template, a clear running-card accent border,
an accent favorite star, a dismissible error banner, and clear-filters
empty-state recovery in both Soft and Liquid themes.

The polished tree became the single sequential v6 candidate and then the
v6-final canonical tree: backend final verification passed with a clean
build, `GameShelf.Tests` 47/47 and `MainViewModel` tests 18/18 through the
Linux harness. The Windows testhost/runtime run remained pending and is
still pending for v7 below.

## v7 backend layer and frontend wiring

The frontend team (Asad and Reza) wired v7 sequentially on the v6-final
canonical tree plus the backend team's v7 layer
(`GameShelf-v7-backend.zip`, 121 files: 8 added / 4 changed vs v6-final, all
backend/docs). Reported backend-layer verification: full build 0 errors /
0 warnings and `GameShelf.Tests` 51/51. Sam approved all v7 ideas; the
backend team owns final build/test verification of the frontend v7 package.

Wired in v7 (see `BACKEND_V7.md` for the contract):

- Remove/Rename in the card context menu with confirmation/input dialogs,
  displayable errors and in-place card updates that preserve
  running/favorite/cover/source state. `UpdateGameAsync` now preserves
  `Source`/`ExternalId` across rename.
- Sort dropdown through `GameSorting.Sort`/`GameSort`, composed with search
  and Favorites and persisted as `library.sort`.
- Persisted Soft/Liquid theme (`theme.variant`, Soft default, explicit
  `--variant` still wins), minimize-to-tray (`app.minimizeToTray`, Windows
  notification-area icon with Open/Exit) and start-with-Windows
  (`app.startWithWindows`, guarded current-user Run-key registration).
- Recently Played horizontal row from `LastPlayedAt` with empty state and
  Play/context-menu actions; library statistics strip from
  `ILibraryStatsService`.
- Detect Games: Steam/Epic discovery, checklist dialog, selected import,
  best-effort Steam cover fetching after import and a summary toast.
- Fetch Cover Art through `ICoverArtService` with clear non-Steam/no-cover
  messages and cache-busting reload; compact Source/store-id card labels.
- Keyboard/controller focus: one focus stop per card, Soft/Liquid focus
  rings, directional arrow navigation and main-command shortcuts, without
  conflicting with card click-to-play or the inner card buttons.
- All v6 behaviour preserved. `App.Tests` expanded for
  sort/settings/theme/tray/startup, Recently Played/stats, Remove/Rename,
  Fetch Cover Art and Detect Games.

At packaging time no frontend-v7 build/test pass was claimed here (static
verification only on Linux, no `dotnet`). Backend final verification then
passed for the v7-final canonical tree: full build 0 warnings / 0 errors,
`GameShelf.Tests` 51/51 and `MainViewModel` tests 29/29 through the Linux
harness, with no fixes needed. The Windows testhost/runtime run (tray,
startup, dialogs, real Steam/Epic discovery and cover fetching) remains
pending, and the installer/publish-profile polish item was not in v7.

## v8 auto-update backend layer and frontend wiring

Sam chose auto-update. The frontend team (Asad and Reza) wired v8
sequentially on the v7-final canonical tree (131 files) plus the backend
team's v8 update layer (`GameShelf-v8-update-backend.zip`, 136 files:
exactly 5 added / 2 changed / 0 deleted vs v7-final, no UI files touched).
The layer adds `IUpdateService`/`GitHubUpdateService` (latest GitHub
Release, repo setting `update.repo` defaulting to `samf12-cyber/game-library`,
version comparison, download with progress, network failures return `null`
instead of throwing), `UpdateServiceTests`, app version 0.7.0 in
`Directory.Build.props`, and `.github/workflows/release.yml` (a `v*` tag
publishes on Windows and attaches the zip as the Release asset the updater
downloads). Reported backend-layer verification: build 0 errors / 0 warnings
and tests 56/56.

Wired in v8 (see `BACKEND_V8_UPDATE.md` for the contract):

- Startup update check after the library loads, gated by the persisted
  `update.checkOnStartup` setting (default true). A failed or offline check
  (backend `null`) shows no banner and no error and never blocks the shell.
- Update banner: "Update available: X" with the release notes, a Download
  button, download progress bar + percentage, then "Restart to update", and
  a Dismiss action that hides the banner without discarding the update.
- Restart-to-update through `IUpdateRestartService`/`UpdateRestartService`:
  for a downloaded .zip a small PowerShell updater waits for GameShelf to
  exit, expands the zip over the install directory and relaunches the app;
  a downloaded .exe is launched directly. It fails safely (app keeps
  running, displayable error) off Windows or when the package is missing.
- Settings (sidebar): current version label from
  `IUpdateService.CurrentVersion`, a "Check now" button (manual checks
  report up-to-date / check-failed status), and the
  check-for-updates-on-startup toggle persisted as `update.checkOnStartup`.
- All v7 behaviour preserved: search, Favorites, Play/running/refresh,
  Add Game/Add Folder, covers, remove/rename, sorting, theme persistence,
  stats, Recently Played, Detect Games, Fetch Cover Art, tray/startup and
  keyboard/controller focus. `App.Tests` expanded from 29 to 36
  `MainViewModel` tests for the update wiring (startup check on/off,
  banner/notes/dismiss, no-update/network-null, manual check errors,
  download progress, restart success/failure).

No frontend-v8 build/test pass is claimed here: this Linux environment has
no `dotnet`, so verification here is static only (file comparison against
the backend v8 layer and v7-final, XAML well-formedness including
`ResourceDictionary.MergedDictionaries` ordering, resources/bindings,
DI/API references, test inventory and zip integrity). The backend team owns
final build/test verification of this frontend v8 package. The Windows
testhost/runtime run remains pending, now also covering the real update
check/download/restart flow against a published GitHub Release; a signed
installer remains out of scope (the release workflow publishes a zip asset,
not an installer).

## What was ported

- `src/GameShelf.App/Resources/Glass/**` — Shared.xaml aggregator, Tokens,
  Components and Themes (SoftGlass/LiquidGlass), unchanged except
  `clr-namespace` updates.
- `src/GameShelf.App/Controls/Glass/**` — all seven controls
  (GlassPanel, GlassCard, GlassFloatingPanel, GlassButton,
  GlassNavigationItem, GlassSearchBox, GlassGameCard), namespace
  `GameShelf.App.Controls.Glass`.
- `src/GameShelf.App/Theme/GlassVariant.cs` + `ThemeManager.cs` — namespace
  `GameShelf.App.Theme`. The `--variant` parser is kept and wired to startup.
- `Helpers/WindowTheme.cs` was **not** duplicated: production already had the
  same helper. Its graceful-fallback try/catch (from the prototype version)
  was merged into the production helper.

## Key-collision approach: scoped merge

Eleven glass keys collide with legacy production tokens (`AppFontFamily`,
`SurfaceBrush`, `TextPrimaryBrush`, `TextSecondaryBrush`, `TextMutedBrush`,
`AccentBrush`, `NavSelectedBrush`, `PageTitleTextStyle`, `BodyTextStyle`,
`PageSubtitleTextStyle`, `SectionLabelTextStyle`).

Instead of prefixing keys or replacing the global tokens, the glass
dictionaries are merged **scoped to `MainWindow.Resources`**:

- `MainWindow.xaml` merges `Resources/Glass/Shared.xaml` in
  `Window.Resources`.
- `ThemeManager.Apply(variant, Resources)` adds/swaps the Soft/Liquid theme
  dictionary in that same window scope (absolute pack URI, so resolution does
  not depend on the merging file's folder).
- `App.xaml` still merges the legacy production dictionaries globally, so
  anything outside the shell keeps the old tokens. Inside the shell, glass
  values win by normal resource-lookup order.

This deliberately deviates from INTEGRATION.md §8 (merge Shared.xaml in
App.xaml) in favour of its §3.3 option 2 (merge only inside glass-themed
views), which is the safer resolution while legacy styles still exist.

## Shell changes

- Aurora backdrop + overlay, glass sidebar (`GlassNavigationItem` for the
  single real destination, Library, marked selected), and the v5 library
  screen described above.
- Runtime Soft/Liquid toggle in the sidebar (`GlassButton`, code-behind —
  theme is a view concern, MVVM untouched). Initial variant is injected via
  DI from `--variant soft|liquid` (default Soft). Persisting the choice is
  future work.
- `GlassSearchBox` and `GlassGameCard` are now used by the production
  library screen for client-side search and the game grid.

## Also fixed (pre-existing merge defects)

- `global.json` was empty (0 bytes), which breaks SDK resolution. Removed;
  no exact SDK is pinned. Projects target `net10.0` / `net10.0-windows`, so
  the .NET 10 SDK is required (see README).
- `src/GameShelf.App/appsettings.json` was empty (0 bytes), which breaks
  host configuration loading. It now contains valid minimal `Logging` and
  `Serilog:MinimumLevel` configuration consistent with
  `Startup/LoggingSetup.cs` (`ReadFrom.Configuration`; the file sink remains
  configured in code).
- README/architecture status updated for the v5 library wiring described
  above.

## Build fix after first verification (CS0452)

The first build of the integrated tree found one compile error:
`CS0452` in `Startup/ServiceRegistration.cs` (line 37 at the time) —
`AddSingleton(GlassVariant)` is not allowed because an enum cannot be
registered directly as a singleton service. Fixed by wrapping the initial
variant in a DI-friendly record, `Theme/GlassVariantOptions.cs`
(`public sealed record GlassVariantOptions(GlassVariant InitialVariant)`):
`ServiceRegistration` registers `new GlassVariantOptions(GlassVariantParser.Parse(args))`
and `MainWindow` now takes `GlassVariantOptions` and reads
`InitialVariant` from it. The tree with this fix
(`GameShelf-glass-integrated-fixed.zip`) is the current base; the v2 and
v3 iterations build on it without changing that wiring.

## Verification

Exact scope, as of 2026-12-27. The older build/test results immediately
below were obtained on the pre-v5 (v4) tree on Sam's side. The verified v5
results and the v6 static-only boundary are recorded in "v6 backend layer and
frontend wiring" above. Do not read any Linux harness result as a Windows run
of `GameShelf.App.Tests`.

### Verified by building/running on the pre-v5 tree (Linux, .NET 10 SDK, `EnableWindowsTargeting`)

- `GameShelf.App` builds with **0 warnings / 0 errors** (after the CS0452
  fix above).
- The glass prototype (`prototypes/glass-variants`) builds.
- **All of `GameShelf.Tests` passes: 37/37, 0 failed, 0 skipped**
  (`dotnet test` on Linux with .NET 10). That is the 30 parameterless
  `[Fact]` tests (15 unit + 13 SQLite repository integration + 2
  database-initializer integration) **plus all 7 `InlineData` cases** of
  the 2 `[Theory]` methods in `Unit/GameLibraryServiceTests.cs`
  (`AddGameAsync_EmptyTitle_ThrowsValidation`: null / "" / whitespace;
  `AddGameAsync_InvalidExecutablePath_ThrowsValidation`: null / "" /
  whitespace / `"not-a-rooted-path.exe"`). The earlier "30/30" figure
  covered only the `[Fact]` tests and is superseded by this 37/37 run.
- **`GameShelf.App.Tests` logic passes 2/2 in a `net10.0` harness** on
  Sam's side: the exact pre-v5 `MainViewModel.cs` and
  `MainViewModelTests.cs` files were compiled and run in that harness.
  Caveats: this is **not** a
  run of the `GameShelf.App.Tests` project itself, it is **not** on
  Windows, and the v2 namespace correction
  (`GameShelf.Tests.Unit` → `GameShelf.App.Tests.Unit`) was not part of
  the harness. The project itself compiles, but its testhost cannot run
  on Linux because `Microsoft.WindowsDesktop.App` 10.0.0 is not available
  there.

### Not yet executed

- **Final confirmation of `GameShelf.App.Tests` on Windows:** running the
  actual project (which targets `net10.0-windows`, including the v2
  namespace correction) on a Windows host. Compiling with
  `EnableWindowsTargeting` and the `net10.0` harness run above are not a
  substitute for that.
- **Real Windows run:** the Muse environment on Sam's side is Linux
  (no Windows for WPF there), so this cannot be done in that
  environment; it must be done on a Windows machine — Sam's personal
  Windows machine or Asad's. It covers the v5 library flows (load, grid,
  search, Add Game picker, loading/empty/error/no-results states), the
  visual Soft/Liquid check and sidebar toggle, contrast, keyboard focus
  and Tab order, and the two runtime risks of the scoped merge —
  (a) the implicit (keyless) styles for the seven glass control types live
  in the window-scoped dictionaries, so they apply inside `MainWindow`
  only; glass controls hosted in any future window/dialog would not get
  their templates from this scope; (b) resource loading via pack URI
  (`pack://application:,,,/Resources/Glass/Shared.xaml` in
  `MainWindow.xaml` and the theme dictionary URI built in
  `ThemeManager.Apply`).

### Static review in the v2 iteration (no .NET SDK on this machine)

`dotnet` is not installed in this environment, so **no build or test was
executed here**; the following are static checks only. (The Theory cases
have since been executed in the 37/37 run above, and the App.Tests logic
in the `net10.0` harness; the Windows confirmation of App.Tests and the
app itself is still pending.)

- Theory logic traced against `GameLibraryService`: empty/whitespace/null
  titles hit `ValidateTitle` (`IsNullOrWhiteSpace` →
  `GameValidationException("Game title is required.")`, which contains
  "title"); null/empty/whitespace paths and the non-rooted
  `"not-a-rooted-path.exe"` hit `ValidateExecutablePath`
  (`IsNullOrWhiteSpace` / `!Path.IsPathFullyQualified` →
  `GameValidationException`). No defect found; since proven by the 37/37
  execution above.
- App.Tests logic traced against `MainViewModel`: the constructor logs
  exactly one Information entry, `"Main view model created."`, and
  `LibraryTitle` / `EmptyStateTitle` / `EmptyStateMessage` match the
  asserted strings exactly. No defect found; since proven in the `net10.0`
  harness above, with the Windows project run still pending. (The test
  file's namespace was corrected from the copy-pasted `GameShelf.Tests.Unit`
  to `GameShelf.App.Tests.Unit` in the v2 iteration; nothing referenced the
  old namespace, and that correction was not part of the harness run.)
- All 35 XAML files parse as well-formed XML; Soft/Liquid theme
  dictionaries define identical key sets (42 keys each); every
  `StaticResource`/`DynamicResource` reference in `MainWindow.xaml` and
  inside the glass dictionaries resolves to a defined key; the only
  implicit styles in the glass dictionaries target the seven glass
  control types (no generic-control restyling).
- No `GlassVariants` namespace/URI references remain under `src/`
  (prototype folder untouched and identical to the previous copy).
- `global.json` is absent (the former empty file was removed, not left
  empty/broken; no SDK version is pinned) and
  `src/GameShelf.App/appsettings.json` is valid, non-empty JSON. No empty
  files and no `bin/`/`obj/` in the tree.

### Static review in the v5 iteration (no .NET SDK on this machine)

`dotnet` is not installed in this Linux environment, so **no v5 build or
test was executed here** and no pass is claimed for the new code. Static
checks performed instead:

- File comparison against v4: 105 files vs 101; exactly 4 added
  (`BACKEND_CONTRACT.md`, `GameCardViewModel.cs`, `IFilePickerService.cs`,
  `FilePickerService.cs`), 8 changed, none removed. No Core/Infrastructure
  files changed and no v6 layer files were applied.
- All 35 XAML files parse as well-formed XML; every
  `StaticResource`/`DynamicResource` reference in the new `MainWindow.xaml`
  resolves to a defined key, and its bindings match `MainViewModel` /
  `GameCardViewModel` members (including the source-generated
  Load/Refresh/AddGame/ClearSearch commands).
- Reference search confirms `IFilePickerService` is registered in
  `ServiceRegistration.cs`, injected into `MainViewModel`, and faked in
  tests; no favorite/launch/play-session/folder-add/cover APIs from v6 are
  referenced under `src/GameShelf.App` or `src/GameShelf.App.Tests`.
- `GameShelf.App.Tests` now contains 10 `[Fact]` tests covering shell
  content, empty vs no-search-results states, backend-order preservation,
  client-side search, Add Game defaults/reload, duplicate and storage
  errors, picker cancellation, missing selected file, and commands being
  disabled while loading. These tests have not been executed here.
- No empty files and no `bin/`/`obj/` in the tree.

### Static review in the v6 iteration (no .NET SDK on this machine)

`dotnet` is not installed in this Linux environment, so **no v6 build or test
was executed here** and no pass is claimed for the applied/wired v6 tree.
Static checks performed instead are recorded in the v6 handoff: file
comparison against verified v5 and the backend layer, XAML well-formedness,
resource/binding reference checks, DI registration checks, API reference
checks, absence of `bin/`/`obj/`, and zip integrity. The backend team owns
final v6 build/test re-verification.

### Next verification step (Windows / .NET 10)

```sh
dotnet build GameShelf.sln
dotnet test GameShelf.sln   # final Windows confirmation, incl. App.Tests project
dotnet run --project src/GameShelf.App
dotnet run --project src/GameShelf.App -- --variant liquid
```

Then toggle Soft/Liquid in the sidebar and check contrast, focus/Tab
order, and that the window-scoped implicit styles and pack-URI resource
loading behave as described above.
