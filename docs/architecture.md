# GameShelf Architecture

## Goals

GameShelf is a desktop game library and launcher for Windows 10 and 11. The architecture
keeps the domain and platform adapters independent from WPF so that future platform or UI
work does not require rewriting the core of the application.

## Layers

```text
GameShelf.App (WPF)
  Views -> ViewModels -> Core contracts
  Composition root: host, dependency injection, logging, lifecycle

GameShelf.Infrastructure
  Concrete adapters: persistence, repositories, launching, detection, external services

GameShelf.Core
  Models, enums, interfaces, and other platform-neutral contracts
```

### Dependency rules

- `GameShelf.Core` has no project references and no WPF or infrastructure dependencies.
- `GameShelf.Infrastructure` references `GameShelf.Core` and implements its contracts.
- `GameShelf.App` references both projects, but only its startup/composition code touches
  `GameShelf.Infrastructure`. Views and ViewModels depend on Core contracts, not concrete
  adapters.
- `GameShelf.Tests` references Core and Infrastructure. `GameShelf.App.Tests` references
  App and Core, enabling unit tests for ViewModels and other UI-independent app logic.

## Application lifecycle

`App.xaml` does not use `StartupUri`. `App.OnStartup` is the composition root:

1. Create a bootstrap Serilog logger so startup failures are recorded.
2. Build the Generic Host with `Host.CreateApplicationBuilder`.
3. Start the host, resolve `MainWindow`, and show it.
4. Stop the host and flush logs in `App.OnExit`.

The host uses `AppContext.BaseDirectory` as its content root so `appsettings.json` is loaded
from the application directory regardless of the current working directory.

## Dependency injection

The host owns the `IServiceProvider`. Services are registered with constructor injection;
there is no service locator. The initial shell registers `MainViewModel` and `MainWindow`
as singletons. Feature pages should be transient, while long-lived application services
can be singletons.

Infrastructure registrations are exposed through `AddInfrastructure` in
`GameShelf.Infrastructure.DependencyInjection`. `ServiceRegistration` calls it and also
registers `IGameLibraryService` (scoped). Infrastructure registers the EF Core
`GameShelfDbContext` and `IGameRepository` (scoped) so a repository and context share a
lifetime within a scope.

## MVVM

The application uses CommunityToolkit.Mvvm. ViewModels derive from `ObservableObject` and
will use source-generated observable properties and commands as features are added.
ViewModels do not reference WPF types. Code-behind is limited to view initialization and
wiring the injected DataContext.

## Logging and error handling

Serilog is configured in the App project and exposed to application code through
`Microsoft.Extensions.Logging.ILogger<T>`. Logs roll daily to:

```text
%LOCALAPPDATA%\GameShelf\Logs\gameshelf-YYYYMMDD.log
```

Files are limited to 10 MB, with up to 14 files retained. Log levels are configured in
`appsettings.json` (`Serilog:MinimumLevel`, read via `ReadFrom.Configuration`); the file
sink itself is configured in code (`LoggingSetup`).

Handled error paths:

- Startup failures are logged as fatal, reported to the user, and exit with code 1.
- Unhandled UI-thread exceptions are logged and reported.
- Unhandled AppDomain exceptions are logged as fatal.
- Unobserved task exceptions are logged and observed.

Logs are flushed during shutdown.

## Backend (Phase 2A)

- **Domain (Core):** `Game` model, `IGameRepository`, `IGameLibraryService`, and domain
  exceptions (`GameValidationException`, `GameNotFoundException`, `DuplicateGameException`,
  `GameStorageException`). `GameLibraryService` owns validation/normalization and duplicate
  checks; it does not depend on EF Core or WPF.
- **Persistence (Infrastructure):** EF Core SQLite (`Microsoft.EntityFrameworkCore.Sqlite`)
  with `GameShelfDbContext`, `GameConfiguration`, and `SqliteGameRepository`. The
  executable path has a unique, case-insensitive (`NOCASE`) index. The repository maps
  SQLite unique-constraint violations to `DuplicateGameException` and wraps other update
  failures as `GameStorageException` so database details do not leak into Core.
- **Database location:** `%LOCALAPPDATA%\GameShelf\gameshelf.db` (via
  `DatabaseOptions.GetDefaultDatabasePath()`; falls back to the user profile if
  LocalApplicationData is unavailable). The directory is created if missing.
- **Initialization:** `DatabaseInitializer.InitializeAsync` runs during `App.OnStartup`
  (after the host starts, before showing the main window) inside its own DI scope. It uses
  `EnsureCreatedAsync` and **does not delete or recreate existing data**. Limitation:
  `EnsureCreated` does not apply schema migrations; when the model evolves, migrate to EF
  Core migrations.
- **UI integration/lifetimes:** `MainViewModel` is singleton and receives
  `IServiceScopeFactory` (not a scoped service) so it can resolve scoped backend
  services (e.g. `IGameLibraryService`/DbContext) per operation and dispose the scope after
  use. `IGameLibraryService`, `IGameRepository`, and `GameShelfDbContext` are scoped.
  The library screen loads games, searches/filters the loaded list client-side,
  adds games through `IFilePickerService`, toggles favorites, launches games
  through scoped `IGameLaunchService`, and manages covers; see
  `BACKEND_CONTRACT.md` and `BACKEND_V6.md`.
- **Windows path semantics (testing limitation):** The backend enforces fully qualified,
  normalized executable paths and relies on a case-insensitive (`NOCASE`) SQLite unique index
  for duplicate prevention. Linux-hosted automated tests validate logic and SQLite behavior
  but do **not** fully prove Windows drive-letter/UNC/extended-path semantics or real
  Windows filesystem case behavior; Windows runtime/CI verification is still required.

## Extending the application

A typical feature follows this path:

1. Add a model or contract to `GameShelf.Core`.
2. Add an adapter to `GameShelf.Infrastructure` if the feature performs I/O or uses a
   platform API.
3. Add a ViewModel and View to `GameShelf.App`.
4. Register the services in the composition root.

Core and Infrastructure target `net10.0` and remain platform-neutral; Windows-specific
implementations belong in Infrastructure behind Core interfaces. The WPF host remains
Windows-only, but a future Linux or macOS front end could reuse the Core and Infrastructure
projects.

## Glass design integration

The Soft/Liquid glass design system from `prototypes/glass-variants` is integrated into
the production shell: controls under `src/GameShelf.App/Controls/Glass`, theme code under
`src/GameShelf.App/Theme`, and resource dictionaries under
`src/GameShelf.App/Resources/Glass`. The glass dictionaries are merged **scoped to
`MainWindow.Resources`** rather than globally in `App.xaml`, because several glass keys
collide with the legacy production tokens; scoping lets the glass values win inside the
shell without silently restyling the rest of the app. `ThemeManager` swaps the
Soft/Liquid theme dictionary in that scope at runtime (sidebar toggle; initial variant
from `--variant soft|liquid`, default Soft). The library screen uses
`GlassSearchBox` for client-side search and `GlassGameCard` for the backend-backed
game grid, with distinct loading/empty/error/no-search-results/no-favorites
states, favorite/Play controls and cover images. See
`INTEGRATION_STATUS.md` at the repository root for details and verification limits.

## Current status

Implemented: solution foundation, Generic Host, DI, Serilog, global error
handling, the glass application shell with runtime Soft/Liquid switching,
Core domain + library service, EF Core SQLite persistence with startup
initialization, the library grid/client-side search/Add Game wiring, the v6
favorite/launch/folder-add/cover wiring, the v7 frontend wiring on the
v6-final canonical tree plus the backend v7 layer (sorting, persisted
theme/sort/tray/startup settings, Recently Played, library statistics,
Steam/Epic detection with checklist import, Steam cover-art fetching,
rename/remove and keyboard/controller focus), and the v8 auto-update wiring
on the v7-final canonical tree plus the backend v8 update layer. Unit/
integration tests cover Core, Infrastructure and App view models.

Auto-update (v8): `IUpdateService` (Core) is implemented by
`GitHubUpdateService` (Infrastructure), which checks the latest GitHub
Release for the repo in the `update.repo` setting (default
`samf12-cyber/game-library`), compares versions, downloads the release zip/exe
asset with progress, and returns `null` instead of throwing on network
failure. `MainViewModel` checks on startup when `update.checkOnStartup`
(default true) allows it, shows an update banner with release notes,
download progress and restart-to-update, and exposes the current version
plus a Check now command in Settings. Restarting is delegated to the App
layer's `IUpdateRestartService`, which starts a small updater step (expand
the downloaded zip over the install directory after exit, or launch a
downloaded exe) and shuts the app down. `.github/workflows/release.yml`
publishes the Windows zip asset on `v*` tags.

Backend v8 layer verification reported build 0 errors / 0 warnings and
tests 56/56. Final build/test verification of the frontend v8 package is
owned by the backend team, and Windows testhost/runtime confirmation
remains pending. Categories and a signed installer are not implemented in
this package.
