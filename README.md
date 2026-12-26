# GameShelf

GameShelf is a modern desktop game library and launcher for Windows 10 and Windows 11.

> **Status:** v8 auto-update frontend wiring on the v7-final canonical tree
> plus the backend team's v8 update layer (GitHub Releases check/download,
> update banner with release notes and progress, restart-to-update, version
> label and Check now in Settings; see
> [BACKEND_V8_UPDATE.md](BACKEND_V8_UPDATE.md)). The v7 wiring below is
> preserved. The library loads games into a `GlassGameCard`
> grid with client-side search, Favorites filtering, sorting
> (title/recently played/most played/recently added/favorites first),
> a Recently Played row, library statistics, Add Game/Add Folder, Steam/Epic
> game detection with a checklist import, favorite toggles, Play with
> running-state tracking and play-time refresh, rename/remove, cover
> display/change/placeholder generation and Steam cover-art fetching.
> Theme, sort, minimize-to-tray and start-with-Windows choices persist
> through `ISettingsService` (see [BACKEND_V7.md](BACKEND_V7.md)).
> Backend v8 layer verification reported build 0 errors / 0 warnings and
> tests 56/56; final build/test verification of this frontend v8 package is
> owned by the backend team, and the Windows testhost/runtime run remains
> pending (see [INTEGRATION_STATUS.md](INTEGRATION_STATUS.md) for the exact
> scope).

## Technology stack

- C# and .NET 10
- WPF (MVVM architecture)
- Generic Host and Microsoft dependency injection
- Serilog for file logging
- EF Core with SQLite for persistence

## Solution layout

| Project | Purpose |
| --- | --- |
| `src/GameShelf.App` | WPF executable and composition root; views, view models, resources, converters, controls, services and helpers. |
| `src/GameShelf.Core` | Platform-agnostic domain models, interfaces, enums and common types. No dependencies on other projects. |
| `src/GameShelf.Infrastructure` | Implementations for persistence, repositories, game detection, game launching and external services. Depends on Core. |
| `src/GameShelf.Tests` | xUnit unit and integration tests for Core and Infrastructure (incl. SQLite). |
| `src/GameShelf.App.Tests` | xUnit tests for App view models. Depends on App and Core. |
| `prototypes/glass-variants` | Original Soft/Liquid glass design-system prototype, kept for review; the system is integrated into `src/GameShelf.App` (see `INTEGRATION_STATUS.md`). |

Additional folders: `docs/` for documentation and `prototypes/` for design prototypes.

## Building and running

Requires the .NET 10 SDK:

```sh
dotnet build GameShelf.sln
dotnet run --project src/GameShelf.App
```

The WPF project targets `net10.0-windows` and enables Windows targeting, so the solution can
also be compiled from non-Windows hosts; running the app requires Windows 10 or 11.

## Logs

Application logs are written to:

```text
%LOCALAPPDATA%\GameShelf\Logs\gameshelf-YYYYMMDD.log
```

See [docs/architecture.md](docs/architecture.md) for the architecture and extension points.

## License

MIT — see [LICENSE](LICENSE).
