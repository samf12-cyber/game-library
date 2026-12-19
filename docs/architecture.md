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
- `GameShelf.Tests` references Core, Infrastructure, and App. The App reference enables unit
  tests for ViewModels and other UI-independent application logic.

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

Files are limited to 10 MB, with up to 14 files retained. A Debug sink is also enabled for
development. Log levels are configured in `appsettings.json`.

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
  `IServiceScopeFactory` (not a scoped service) so future UI work can resolve scoped backend
  services (e.g. `IGameLibraryService`/DbContext) per operation and dispose the scope after
  use. `IGameLibraryService`, `IGameRepository`, and `GameShelfDbContext` are scoped. The
  current shell remains the Phase 1 empty-library view; no fake game management UI is exposed yet.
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

## Phase 1 scope

Implemented: solution foundation, Generic Host, DI, Serilog, global error handling, a
modern dark application shell, a view model wired through DI, and unit tests for the
initial view model.

Not implemented: game models, storage, add/list/launch flows, search, filters, categories,
playtime tracking, and game detection.
