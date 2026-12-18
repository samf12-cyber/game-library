# GameShelf

GameShelf is a modern desktop game library and launcher for Windows 10 and Windows 11.

> **Status:** initial solution scaffolding only. There is no application functionality, UI, or business logic yet.

## Technology stack

- C# and .NET 10
- WPF (MVVM architecture)

## Solution layout

| Project | Purpose |
| --- | --- |
| `src/GameShelf.App` | WPF executable and composition root; views, view models, resources, converters, controls, services and helpers. |
| `src/GameShelf.Core` | Platform-agnostic domain models, interfaces, enums and common types. No dependencies on other projects. |
| `src/GameShelf.Infrastructure` | Implementations for persistence, repositories, game detection, game launching and external services. Depends on Core. |
| `src/GameShelf.Tests` | xUnit test project for unit and integration tests (no tests yet). Depends on Core and Infrastructure. |

Additional folders: `docs/` for documentation, `assets/` for shared assets, `scripts/` for build and utility scripts, `.github/workflows/` for CI definitions.

## Building

Requires the .NET 10 SDK:

```sh
dotnet build GameShelf.sln
```

The WPF project targets `net10.0-windows` and enables Windows targeting, so the solution can also be compiled from non-Windows hosts; running the app requires Windows 10 or 11.

## License

MIT — see [LICENSE](LICENSE).
