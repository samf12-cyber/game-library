# Contributing to GameShelf

Thanks for your interest! GameShelf is in its earliest scaffolding phase.

## Getting started

1. Install the .NET 10 SDK.
2. Clone the repository and open `GameShelf.sln`.
3. Run `dotnet build GameShelf.sln` to verify your setup.

## Guidelines

- Keep `GameShelf.Core` free of WPF and infrastructure dependencies.
- Put framework-agnostic contracts and models in `GameShelf.Core`.
- Put concrete implementations (storage, detection, launching, external services) in `GameShelf.Infrastructure`.
- Keep views and view models in `GameShelf.App`, following MVVM.
- Add tests under `GameShelf.Tests/Unit` or `GameShelf.Tests/Integration` alongside new behaviour.
- Keep changes focused and include a clear description in your pull request.

No application features are implemented yet; please discuss larger changes before starting work.
