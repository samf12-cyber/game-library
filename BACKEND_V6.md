# Backend v6 — for the frontend team

Base: verified v5. Backend team (Sam + Muse) built this layer; frontend team
(Asad + Reza) applied it on top of verified v5 sequentially — no parallel
branches. The backend team re-verifies the final build and tests.

## New API surface (Core)
- `Game.IsFavorite` (bool, persisted, default false; existing DBs get the column via
  DatabaseInitializer ALTER TABLE guard)
- `IGameLibraryService.SetFavoriteAsync(id, isFavorite)` -> Game (throws GameNotFoundException)
- `IGameLibraryService.RecordPlaySessionAsync(id, duration, playedAtUtc?)` -> Game
  (adds to TotalPlayTime, stamps LastPlayedAt; negative duration -> GameValidationException)
- `IGameLaunchService.LaunchAsync(gameId)` -> ILaunchedGame { ProcessId, StartedAtUtc,
  WaitForExitAsync() -> duration }. Stamps LastPlayedAt at launch and records real
  duration on process exit automatically (best-effort, never crashes shell).
  Missing game -> GameNotFoundException; missing exe file -> GameValidationException
  (map both to ErrorMessage like other backend exceptions).
- DI already registered: IGameLauncher (ProcessGameLauncher, singleton, Infrastructure),
  IGameLaunchService (scoped, App ServiceRegistration). Frontend only injects
  IGameLaunchService via IServiceScopeFactory like IGameLibraryService.

## Frontend wiring (v6 UI, polished single v6)
- Favorite toggle on GlassGameCard / Favorites filter in sidebar (IsFavorite)
- Card click, Play button and context-menu Play -> IGameLaunchService.LaunchAsync;
  the running game's Play is disabled while ILaunchedGame.WaitForExitAsync is
  pending, the running card is accent-bordered, and card playtime/last-played
  refresh after exit
- GameCardViewModel carries IsFavorite, TotalPlayTime and LastPlayedAt without
  WPF types; covers load through CoverImageConverter with a cache-busting key
- Add folder button + summary toast, Change cover / Generate placeholder cover
  context-menu items, cover image display with initials overlay, and no-cache
  cover reload when the stored cover path does not change
- IFilePickerService members are explicit (PickExecutableFile, PickFolder,
  PickCoverImageFile); no default-interface-method no-op fallbacks

## Verification
- Backend layer before frontend application (backend team, Linux/.NET 10):
  full solution build 0 warnings/0 errors (EnableWindowsTargeting);
  GameShelf.Tests 47/47 after the adding/covers update below.
- Verified v5 base: full solution build 0 warnings/0 errors
  (EnableWindowsTargeting), GameShelf.Tests 37/37, App.Tests 10/10 through a
  Linux source harness. The Windows testhost run remains pending.
- Backend integrated v6-full (parallel tree, now reconciled away): full build
  0 errors / 0 warnings, GameShelf.Tests 47/47, App.Tests compile-verified
  only because the Linux harness cannot compile its WPF Brush view model.
- Final polished-v6 build/test verification is owned by the backend team; no
  polished-v6 pass is claimed in this document, and the Windows run remains.

## Adding system + covers (backend, added 2026-12-27 per Sam)
- `IGameLibraryService.AddGamesFromFolderAsync(folderPath, recursive=true)` -> AddGamesResult
  { Added, SkippedDuplicates, Errors }. Scans *.exe, title=file name, install dir=containing
  folder, placeholder cover auto-generated per game. Frontend wiring applied: "Add folder" button + result toast.
- `SetCoverAsync(id, sourceImagePath)`: copies PNG/JPG/WEBP/BMP into
  %LocalAppData%/GameShelf/Covers/{gameId}{ext}, deletes old cover. Frontend wiring applied: right-click
  card -> "Change cover" file picker, with no-cache reload if the path is unchanged.
- `GeneratePlaceholderCoverAsync(id)`: deterministic gradient PNG 600x900 from title hash
  (dependency-free PNG encoder). Frontend overlays initials on the card.
- ICoverStore registered singleton; GameLibraryService resolves it via DI automatically.
- Tests: 47/47 (4 new: folder add+dup skip+covers, set cover copy, invalid ext, valid PNG).

Backend verification of the canonical frontend v6 found MC3088 in `Cards.xaml`: the `CoverImageConverter` declaration had to move after `ResourceDictionary.MergedDictionaries`. After that single ordering fix, the full solution built with 0 warnings and 0 errors, `GameShelf.Tests` passed 47/47, and the 17 `MainViewModel` tests passed 17/17 through the Linux source harness. This ordering fix is included in the polished package; final verification of the polished package and Windows testhost/runtime remain pending.
