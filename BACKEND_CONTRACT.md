# Backend contract — v5 library wiring

This document records the finalized v5 contract between the frontend team
(Asad and Reza) and the backend team (Sam and Sam's Muse). It is based on the
v4 tree. Versions move sequentially: v5 wires the library UI to the existing
backend, and the separate v6 backend layer is not applied in this version.

## Ownership

- Frontend team (Asad and Reza): `MainWindow`, `MainViewModel`,
  `GameCardViewModel`, glass controls/tokens, client-side search, Add Game
  file picking, and the loading/empty/error/no-results presentation states.
- Backend team (Sam and Sam's Muse): Core/Infrastructure behaviour, backend
  gaps, tests, and build/test verification where the .NET SDK is available.
- The frontend resolves scoped backend services through the existing
  `IServiceScopeFactory` pattern and disposes each scope after the operation.

## Backend API used by v5

The frontend uses the existing `IGameLibraryService` surface:

```csharp
Task<IReadOnlyList<Game>> GetAllGamesAsync(
    CancellationToken cancellationToken = default);

Task<Game> AddGameAsync(
    string title,
    string executablePath,
    string? installDirectory = null,
    string? coverImagePath = null,
    CancellationToken cancellationToken = default);
```

No backend search method is added for v5.

## Ordering and search

- `GetAllGamesAsync` returns games ordered by `Title` ascending, then by
  `AddedAt`.
- The UI displays that order as returned and does not re-sort it.
- Search is client-side over the already loaded list. The search text is
  trimmed, matching is against `Title` with a case-insensitive comparison,
  and empty search text means all loaded games.
- Clearing the search restores the full loaded list in backend order.

## View-model surface

`GameCardViewModel` carries at least:

- `Id`
- `Title`
- `ExecutablePath`
- `InstallDirectory`
- `CoverImagePath`
- `AddedAt`
- `LastPlayedAt`
- `TotalPlayTime`

`MainViewModel` exposes the visible `Games` collection, `SearchText`,
loading/add-in-progress flags, `ErrorMessage`, and separate state flags for:

- the library itself being empty (`IsLibraryEmpty`); and
- a non-empty library whose current search has no matches
  (`HasNoSearchResults`).

Those two states must not be conflated.

Backend timestamps (`AddedAt`, `LastPlayedAt`) are UTC. The card view model
keeps those UTC values and exposes local-time values for display;
`TotalPlayTime` remains a `TimeSpan`.

While `IsLoading` is true, the Load, Refresh and Add Game commands are
disabled so operations do not run concurrently. Each backend operation uses
its own DI scope, disposed when the operation finishes.

## Add Game defaults

When the user picks an executable file in v5:

- `title` defaults to the file name without its extension;
- `executablePath` is the selected file path;
- `installDirectory` is the executable file's folder;
- `coverImagePath` is empty (`null`) in v5.

File picking is behind the frontend `IFilePickerService` abstraction so the
view model can be tested without a native dialog. Cancelling the picker
changes no state and shows no error.

The backend does **not** check that the executable file exists.
`AddGameAsync` validates only the path shape: an absolute path pointing to a
file, a title of at most 200 characters, and paths of at most 1024
characters. The UI therefore checks that the selected file still exists
before calling the backend, so a file moved or deleted between picking and
saving produces a clear error message instead of a stale library entry.

Duplicate detection is based on the full normalized executable path,
compared case-insensitively.

After a successful add, the frontend reloads the library through
`GetAllGamesAsync` so the displayed order remains exactly `Title`, then
`AddedAt`.

## Errors

The expected backend exceptions — `DuplicateGameException`,
`GameValidationException` and `GameStorageException` — all derive from
`GameShelfException`. The frontend catches that base class and displays its
`Message` as `ErrorMessage` instead of crashing.

Unexpected failures are logged and shown as a generic retryable error.

## Presentation

- Soft Glass remains the default theme; Liquid Glass and the runtime toggle
  remain available.
- The library grid uses the existing `GlassGameCard` control.
- Search uses the existing `GlassSearchBox` control.
- Loading, empty-library, no-search-results and error states are distinct.

## Out of scope for v5

The following are v6 work and are not implemented in the v5 UI wiring:

- favorite toggle/filter;
- launching a game;
- recording play sessions.

`TotalPlayTime` and `LastPlayedAt` are carried on `GameCardViewModel` in v5,
but v5 does not add the interactions that change them.

### Next stage: refreshed v6 backend layer

The refreshed backend layer (`GameShelf-v6-backend-8a6699a6.zip`, replacing
the earlier v6 backend zip) has now been applied by the frontend team on top
of verified v5, with `ServiceRegistration.cs` reconciled; the backend team
re-verifies final build and tests. Its reported verification is build with
0 errors / 0 warnings and tests 47/47, including 4 new cover/add tests.
No UI files were touched by that layer. The refreshed layer has 108 files:
exactly 2 added and 5 changed files relative to the previous backend layer,
and relative to v4 the only App-project touch remains the DI registration
in `ServiceRegistration.cs`.

The stale line in that layer's `BACKEND_V6.md` was corrected to Asad's
decision: the frontend team applies the layer on top of v5 and the backend
team re-verifies the final build and tests. The v5 contract itself does not
change; folder adding and covers are v6 frontend wiring on top of v5.

Frontend wiring applied in v6:

- `AddGamesFromFolderAsync(folderPath, recursive = true)` returning
  `AddGamesResult` (`Added`, `SkippedDuplicates`, `Errors`): scans `*.exe`,
  derives the title from the file name and the install folder from the
  containing folder, and creates an automatic placeholder cover. The UI
  needs an "Add folder" button and a summary toast for the result.
- `SetCoverAsync(id, sourceImagePath)`: copies a PNG/JPG/WEBP/BMP image to
  `%LocalAppData%/GameShelf/Covers/{gameId}{ext}` and deletes the previous
  cover. The UI has "Change cover" in the card context menu. If the cover
  extension does not change, the cover path stays the same, so after
  `SetCoverAsync` the card image must be reloaded without cache for the new
  cover to appear.
- `GeneratePlaceholderCoverAsync(id)`: deterministic 600x900 gradient PNG
  derived from the title hash; the frontend overlays the title or initials
  on the card.
- `ICoverStore` is registered as a singleton in DI and picked up
  automatically by `GameLibraryService`.

## Verification boundary

The polished v6 tree is the single sequential v6 candidate, reconciled from
the canonical frontend v6 and the backend team's integrated v6-full (whose
reported verification was build 0 errors / 0 warnings, `GameShelf.Tests`
47/47, `App.Tests` compile-verified only). That verification does not
transfer to the polished tree: backend-team final build/test
re-verification is still required.

The final confirmation of `GameShelf.App.Tests` on Windows is still pending.
Static review, compilation with Windows targeting, or a non-Windows harness
must not be reported as that Windows run.

## Later stages

v6 wiring is recorded in `BACKEND_V6.md`, v7 wiring (sorting, settings,
statistics, Steam/Epic detection, cover-art fetching, rename/remove,
tray/startup and keyboard/controller focus) in `BACKEND_V7.md`, and v8
auto-update wiring (startup check gated by `update.checkOnStartup`, update
banner with release notes, download progress, restart-to-update, version
label and Check now in Settings) in `BACKEND_V8_UPDATE.md`. The v5
contract above remains the historical base contract; where v7 sorting
supersedes the v5 "UI never re-sorts" rule, `BACKEND_V7.md` governs.

