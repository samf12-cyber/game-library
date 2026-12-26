# Auto-update (backend, Sam approved)
- IUpdateService: CurrentVersion (assembly, Directory.Build.props Version=0.7.0),
  CheckForUpdateAsync() -> UpdateInfo? (GitHub Releases latest, repo setting
  "update.repo" default samf12-cyber/game-library, never throws on network),
  DownloadUpdateAsync(update, progress) -> temp file path.
- .github/workflows/release.yml: push tag v0.8.0 -> Windows publish -> zip asset
  attached to GitHub Release. That asset is what the updater downloads.
Frontend wiring: check on startup (setting "update.checkOnStartup", default true),
toast/banner "Update available: X" with notes, Download button with progress,
then "Restart to update" (extract zip over install dir via small updater step or
open downloaded zip). Also Settings: current version label + Check now button.

## Frontend wiring (Asad + Reza)

The frontend team wired v8 sequentially on the v7-final canonical tree plus
this backend layer, with no parallel branch:

- Startup check: after settings and the library load, `MainViewModel` calls
  `IUpdateService.CheckForUpdateAsync()` when the persisted
  `update.checkOnStartup` setting allows it (default true when never saved).
  The backend's `null` (up to date or network failure) shows no banner and
  no error; a throwing check is logged and stays silent on startup.
- Update banner in `MainWindow`: "Update available: X" with scrollable
  release notes, a Download button, a progress bar with percentage while
  `DownloadUpdateAsync` reports progress, a "Restart to update" button once
  the package is downloaded, and Dismiss (hides the banner, keeps the
  update available for a later manual check).
- Restart-to-update: `IUpdateRestartService`/`UpdateRestartService` in the
  App layer. A downloaded .zip is applied by a small PowerShell updater that
  waits for GameShelf to exit, expands the zip over the install directory
  and relaunches the executable; a downloaded .exe is launched directly.
  The app then shuts down. Off Windows, or when the package is missing, it
  fails safely with a displayable error and the app keeps running.
- Settings (sidebar): current version label from
  `IUpdateService.CurrentVersion`, "Check now" button (manual checks show an
  up-to-date status or a check-failed error), and the
  check-for-updates-on-startup toggle persisted as `update.checkOnStartup`.
- All v7 behaviour is preserved. `App.Tests` was expanded from 29 to 36
  `MainViewModel` tests covering startup check on/off and persistence,
  banner/notes/dismiss, no-update/network-null handling, manual check
  success/failure, download progress/completion/failure and restart
  success/failure, using fakes for `IUpdateService` and
  `IUpdateRestartService`.

## Verification boundary

Backend v8 layer verification reported by the backend team: build 0 errors /
0 warnings and tests 56/56. The frontend v8 tree in this package was
verified statically on Linux (file comparison against this layer and
v7-final, XAML well-formedness and `MergedDictionaries` ordering,
resources/bindings, DI/API references, test inventory, zip integrity); no
frontend-v8 build/test pass is claimed here because this environment has no
`dotnet`. The backend team owns final build/test verification of this
frontend v8 package. The Windows testhost/runtime run remains pending,
including the real update check/download/restart flow against a published
GitHub Release; the release workflow publishes a zip asset, and a signed
installer remains out of scope.
