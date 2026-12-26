# GameShelf v7 backend (Sam + Muse) — for frontend wiring (Asad + his Muse)

Base: v6 final canonical. Build 0/0, GameShelf.Tests 51/51 (47 + 4 new).

## Already existed, just wire UI
- Remove game: IGameLibraryService.RemoveGameAsync(id) (confirm dialog)
- Rename/edit: UpdateGameAsync(id,title,exe,installDir,cover)

## New backend
- Sort: GameSorting.Sort(games, GameSort) — Title/RecentlyPlayed/MostPlayed/RecentlyAdded/FavoritesFirst (client-side over loaded list, or dropdown)
- Settings persistence: ISettingsService Get/SetAsync(key,value) — use keys "theme.variant" (soft/liquid), "library.sort"
- Stats: ILibraryStatsService.GetStatsAsync() -> LibraryStats(TotalGames,Favorites,TotalPlayTime,MostPlayed,RecentlyPlayed,PlayedThisWeek)
- Auto-detect: IGameDiscoveryService.DiscoverAsync() scans Steam (libraryfolders+appmanifest) and Epic manifests, excludes already-added; ImportDiscoveredAsync(selected) adds with Source/ExternalId set. UI: "Detect games" button -> checklist dialog -> import -> toast.
- Real covers: ICoverArtService.TryFetchCoverAsync(gameId) downloads Steam CDN library_600x900 for Steam games, falls back header.jpg, null if unavailable. Call after import (best-effort) + context menu "Fetch cover art".
- Game.Source (Manual/Folder/Steam/Epic/Gog) + ExternalId columns, auto-migrated; Settings table auto-created.

## Frontend polish list (your design eye)
- Recently Played horizontal row (GlassGameCard Horizontal) above grid when any LastPlayedAt
- Stats strip/page from LibraryStats
- Tray minimize + startup toggle: frontend/App layer (NotifyIcon), setting key "app.minimizeToTray"
- Controller navigation: focus states already needed; D-pad via keyboard focus
- Installer: publish single-file + Inno Setup script (backend can add publish profile)

No Drive upload (Sam: only when he asks). Sequential: frontend wires v7 on this tree, backend final verification.

## Frontend wiring (Asad + Reza)

The frontend team wired v7 on the v6-final canonical tree plus this backend
layer, sequentially and with no parallel branch:

- Card context menu: Play, Toggle Favorite, Rename, Fetch Cover Art, Change
  Cover, Generate Placeholder Cover and Remove from Library. Remove asks for
  confirmation and is disabled while that game is running; Rename uses a
  glass dialog, trims/validates the title, updates the card in place and
  preserves `Source`/`ExternalId` (the backend `UpdateGameAsync` now copies
  both fields, with a regression assertion in the existing update test).
- Sort dropdown (`GameSort`: Title, RecentlyPlayed, MostPlayed,
  RecentlyAdded, FavoritesFirst) applied client-side through
  `GameSorting.Sort` over the loaded cards and composed with search and the
  Favorites filter. The choice persists as `library.sort`.
- Theme persistence: `theme.variant` (`soft`/`liquid`) is loaded at startup
  when no explicit `--variant` launch argument is present; Soft remains the
  default. The sidebar toggle saves the new choice.
- Recently Played horizontal row (newest `LastPlayedAt` first, up to eight
  games) above the grid, with an empty state and the same Play/context-menu
  actions as grid cards.
- Library statistics strip from `ILibraryStatsService`: total games,
  favorites, total play time, played this week, most played and recently
  played. Stats refresh after load and after favorite/rename/remove/import
  and play-session refresh.
- Detect Games button: `IGameDiscoveryService.DiscoverAsync`, a checklist
  dialog with source/store-id labels and select-all/none, then
  `ImportDiscoveredAsync` for the selected games, best-effort Steam cover
  fetching for imported Steam games, library reload and a summary toast with
  imported/skipped/error/fetched-cover counts.
- Fetch Cover Art context-menu item through `ICoverArtService`, with a clear
  message for non-Steam games or missing store ids, a no-cover/connection
  message when the service returns null, and cache-busting card reload when
  the stored cover path is unchanged.
- Source/store-id label on cards for detected games (for example
  `Steam • 1145360`); manual games stay uncluttered.
- Tray/startup: `app.minimizeToTray` hides the shell to a Windows
  notification-area icon on minimize (double-click/Open restores, Exit
  closes); `app.startWithWindows` registers/removes the current-user Run-key
  entry through a guarded startup service that fails safely off Windows.
- Keyboard/controller focus: cards are the single tab/directional focus stop
  (inner Play/Favorite buttons are mouse/touch only), focus rings use the
  Soft/Liquid `FocusRingBrush`, arrow-key directional navigation cycles
  through cards and main commands, Enter/Space plays the focused card, and
  shortcuts cover search (Ctrl+F), Add Game (Ctrl+N), Add Folder
  (Ctrl+Shift+N), Detect Games (Ctrl+D), Refresh (F5) and Library/Favorites
  (Alt+1/Alt+2).
- All v6 behaviour is preserved: search, Favorites, Play/running/refresh,
  Add Game/Add Folder, Change/Generate Cover, toasts and error mapping.
- `App.Tests` was expanded for sort/settings persistence, theme/tray/startup
  settings, Recently Played/stats, Remove/Rename, Fetch Cover Art and Detect
  Games, including cancellation and error paths.

## Verification boundary

Backend v7 layer verification reported by the backend team: full build
0 errors / 0 warnings and `GameShelf.Tests` 51/51. The frontend v7 tree in
this package was verified statically on Linux (file comparison, XAML,
resources/bindings, DI and API references); no frontend-v7 build/test pass is
claimed here. The backend team owns final build/test verification of this
frontend v7 package, and the Windows testhost/runtime run (including tray,
startup registration, dialogs, discovery against real Steam/Epic installs
and cover fetching) remains pending. The installer/publish-profile item from
the polish list is not part of this frontend wiring package.

