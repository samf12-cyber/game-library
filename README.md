# GameShelf

GameShelf is a modern desktop game library and launcher for Windows 10 and Windows 11.

> **Status:** foundation implemented. The application shell, dependency injection,
> logging, and error handling are in place. Game library features are not implemented yet.

## Technology stack

- C# and .NET 10
- WPF (MVVM architecture)
- Generic Host and Microsoft dependency injection
- Serilog for file logging

## Solution layout

| Project | Purpose |
| --- | --- |
| `src/GameShelf.App` | WPF executable and composition root; views, view models, resources, converters, controls, services and helpers. |
| `src/GameShelf.Core` | Platform-agnostic domain models, interfaces, enums and common types. No dependencies on other projects. |
| `src/GameShelf.Infrastructure` | Implementations for persistence, repositories, game detection, game launching and external services. Depends on Core. |
| `src/GameShelf.Tests` | xUnit test project for unit and integration tests. Depends on Core, Infrastructure, and App for ViewModel tests. |

Additional folders: `docs/` for documentation, `assets/` for shared assets, `scripts/` for
build and utility scripts, and `.github/workflows/` for CI definitions.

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
