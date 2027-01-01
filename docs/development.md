# Building Themia from source

What Themia is: the [README](../README.md). How a change gets in: [CONTRIBUTING.md](../CONTRIBUTING.md).

## Build and test

Needs the .NET 10 SDK, Windows 10 1809 or later (Windows 11 recommended), Python 3 for the scripts, and for
the AOT build the Visual Studio Build Tools with the C++ workload.

```powershell
dotnet build src/Themia.App/Themia.App.csproj -c Release
python scripts/test.py --all                                   # both test suites, in the repo's own runner
powershell -ExecutionPolicy Bypass -File scripts/publish.ps1   # single native binary, unpackaged
powershell -ExecutionPolicy Bypass -File scripts/package.ps1   # unsigned Store package
```

Debug builds also carry render commands (`--render list`) that write PNGs of the widgets and the pages without touching the
desktop. They are how UI changes are checked ([RENDERS.md](RENDERS.md)): attach the picture to the pull request. Google sign-in needs a client secret at
build time (`THEMIA_CLIENT_SECRETS`, `google=<secret>`); a build without it refuses Google sign-in up front.

Where things are: [CONVENTIONS.md](CONVENTIONS.md). The engineering principles every change follows: [PRINCIPLES.md](PRINCIPLES.md).

The behaviour is pinned in [SPEC.md](../SPEC.md), one tagged `[S-NN]` rule at a time; tests carry the same tags.

## Three ideas worth knowing

**Geometry is fractional.** A widget stores `x, y, w, h` as fractions of its monitor, never pixels, so a
layout opens proportionally on any screen. The snap grid is an aid during a drag, never storage.

**One window per display, not per widget.** Every widget on a screen shares one transparent surface,
clipped with `SetWindowRgn` to the display's work area: Themia draws the whole desktop, its icons included.
Cost stays flat as you add widgets: one window, one composition target and one render thread per display.

**It is a desktop layer, always.** The surface is never above another application, not even in edit
mode. The window procedure is subclassed and every z-order change is rewritten back to the desktop
anchor. The consequence is deliberate: **you can only edit a widget where the desktop is visible.**
Show Desktop is the one moment the surface is lifted, so the widgets do not vanish when you ask to see them.

## Deliberate limitations

- **Mixed-DPI multi-monitor is untested.** Placement uses each monitor's physical bounds and layout the
  window's own scale, so it should hold, but every test machine so far ran its displays at one scale.
- **Time zones use a mapping table.** The app runs without ICU (`InvariantGlobalization`), so IANA city
  names are mapped to Windows zones from a frozen table; a zone Windows lacks falls back to local time.
- **Google accounts are not offered** for now: Google has not verified the OAuth app yet, so Add
  account leaves Google out (SPEC [S-3562]; an account already signed in keeps working). Its
  sign-in works only in builds made with Google's client secret (Microsoft needs none).
- **No browser engine.** The Video stream widget plays MJPEG, snapshots, MP4 and HLS through Windows'
  own media stack.
- **Out of scope on purpose:** a tray icon, an always-on-top pin, pop-out widget windows, an
  updater of its own (the Store updates it) and telemetry.
- **Desktop only.** Widgets exist on the desktop layer; there is no taskbar flyout or lock-screen widget.

## Settings, data and logs

State lives in `%APPDATA%\Themia 2\` (`state.json`, `accounts.json` with every secret sealed by DPAPI for
your user, notes, local task lists, habits, screen-time history, weather and network caches). Machine-local data lives in `%LOCALAPPDATA%\Themia 2\` (logs,
saved copies of fetched data, the licence record). **Settings > About** exports and imports the state
document and can uninstall Themia, optionally deleting both folders. Packaged installs keep these under
the package's redirected AppData and remove them with the package.

Warnings and errors are logged to `%LOCALAPPDATA%\Themia 2\logs\themia.log` (rotated, 14 days) and to the
Windows Application event log; secrets are redacted before anything is written.

Builds you make yourself (F5, `dotnet build`, `scripts/publish.ps1`) are unpackaged developer builds
and unrestricted. The Store build is free for up to 20 widgets and 3 views; the one-time Pro add-on
lifts both limits. Packaging and the manual test plan are in [docs/STORE.md](STORE.md).
