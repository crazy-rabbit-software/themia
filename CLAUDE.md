# Themia (WinUI)

A Windows desktop-widget app by Lometics GmbH: transparent widgets that live on the desktop layer,
with no main window and no tray icon. This branch (`winui`) is the rebuild on **WinUI 3 / .NET 10,
Native AOT** (Windows App SDK 1.8, self-contained). The original Tauri/SolidJS/Rust app is on
`main`; read it with `git show main:<path>` and never switch branches. Source-available under the
Elastic License 2.0 (`LICENSE`). Unreleased: nothing here has users yet.

## Build, test, publish

```powershell
dotnet build src/Themia.App/Themia.App.csproj -c Debug            # Debug builds include the render commands below
python scripts/test.py                 # the test classes a change touches (--changed [range], the default), each with why
python scripts/test.py --all           # Core.Tests (Core, the SDK's rules) and Modules.Tests (every module's Tests/, conformance) whole
python scripts/test.py --spec 1480     # or --filter Clock: tests named after a SPEC tag, or holding a name (both suites)
powershell -ExecutionPolicy Bypass -File scripts/new-module.ps1 -Kind widget -Name <Name> -Label "<English name>"   # or -Kind provider
powershell -ExecutionPolicy Bypass -File scripts/publish.ps1      # Native AOT, unpackaged (-Run to start it; -GalleryEditor: the owner's copy, [S-24000])
powershell -ExecutionPolicy Bypass -File scripts/package.ps1      # unsigned Store .msixupload, see docs/STORE.md
```

- Several builds at once (agents, parallel work): pass `--artifacts-path <own folder>` so they do not
  fight over locks (`scripts/test.py --artifacts <own folder>`). `artifacts/` is git-ignored.
- The tests run in the repo's runner (`tools/TestRunner`, built by `scripts/test.py`: xUnit's engine in-process, the
  test collections in parallel, both suites in about 12 s), not `dotnet test`, whose test host talks over a loopback
  socket and hangs where loopback is blocked (this PC). Visual Studio's Test Explorer still works through the adapter.
- AOT publish needs the MSVC linker; `publish.ps1` puts `vswhere` on PATH for the ILCompiler. A build
  that passes in Debug can still fail or misbehave only when published (compiled XAML is not a
  publish item by default; the `PublishCompiledXaml` target in the csproj fixes that). Run
  `publish.ps1` after touching the csproj, XAML, interop or anything reflection-adjacent.
- Official builds read `THEMIA_CLIENT_SECRETS` at build time (`google=...;todoist=...`, one entry per
  provider whose sign-in needs a client secret, keyed by its `BuildSecret`); it is never in source.

### Looking at the UI without the desktop (Debug builds only)

The renders and checks are one command surface ([S-69]): `Themia.exe --render <name> …` draws off-screen to PNGs (and
JSON) and exits; `Themia.exe --check <name> …` runs a check, prints and writes its `ok`/`FAIL` lines and its verdict
(`<name>: PASS`, `FAIL (n)`, `CRASHED`). Exit codes: 0 drawn or passed, 1 a failure, 2 it threw, 64 a wrong command line
(an unknown name, a missing argument: nothing ran). `Themia.exe --render list` prints every command of the build with its
usage, generated from the registry (`Shell/RenderCommands.cs`, the Debug ones in `Shell/Gallery/RenderCommands.Gallery.cs`:
a new render adds its line there); `--render states <Kind>` prints one kind's catalog entry. Look at the PNGs; they are how
UI work is verified. A Release build knows `--render list` alone ([S-11854] retired with the add page, [S-16728]).

```
Themia.exe --render widget <Kind> <out.png> [w h] [--theme light|dark] [--state name] [--style name] [--sizes WxH,..|range] [--keys k1,k2|text:abc]
           [--place-cleared]   # a widget about a place with its place cleared [S-2848]
           [--transparent]     # no page behind the cards: the PNG keeps their alpha, for compositing
           [--background-image <full path>]   # the cards' own background image [S-6590]
           [--machine sample]  # the system widgets read the sample laptop, not this PC [S-1931]; any render: SampleMachine.Install(ticker, dispatcher)
           [--config <json>]   # a config fragment merged over the kind's default ({"adapter":"{GUID}"}: a network card on one adapter, [S-14962])
           [--wallpaper <image path>]   # the page is a screen with that wallpaper; the cards frost over it [S-2119]
           # a kind at its range (min, natural, max), side by side (or w×h);
           # a wrong --state prints the kind's states (Stocks: sample|falling)
           [--design border=dashed,borderWidth=4,borderOpacity=0.5,borderColor=#FF0000,radius=4,preset=Midnight,...]
           # and every look token by its key: vibrancy=1,frostSaturation=1.6,innerSurface=vibrant,rowDividers=inset,... [S-2142]
           # --style: any styled kind in one of its styles [S-6006] (Clock: digital|analog|stacked|flip|word|minimal; --state sample fixes 10:42)
           [--chart area|line|bars|candles] [--detail simple|detailed]   # a graph kind in a chart look [S-6752]
           [--span n]   # a single metric's graph over that many hours; --style gauge on driveFree, driveUsed, batteryHealth [S-21970]
           [--layout-json <out.json>]   # every card's item boxes, grid pitch and the ink outside its items [S-12831]
           [--hover fx,fy] [--pressed fx,fy]   # the item or control at that point of every card (fractions) as under the pointer [S-12831]
           # scripts/item-check.py (repeated items, WR-1..WR-6) and scripts/gap-check.py (the bands to the card's edges) judge the kinds
           # against docs/WIDGET-RULES.md, scripts/size-check.py every size for blank, cut, tiny and lost content (exit 1 on a finding)
Themia.exe --render widget-batch <jobs.json> [--theme dark] [--timeout s]   # many --render widget renders in one process [S-14340]:
           # {"jobs": [{"id", "args": [<what follows --render widget>]}]}; the checks' renders go through it (scripts/renders.py)
Themia.exe --render catalog <out.json>   # every kind of the build: id, project, traits, styles, whether it resizes, naturals (each style's natural size), states [S-14342] [S-19322]
Themia.exe --render iconpicker <out.png> [--search t] [--initials]
Themia.exe --render viewbar|notices|menu|motion|grid <outDir>   # notices takes --theme: every notice shape [S-881a]
Themia.exe --render desktop <outDir> [--icon-size small|medium|large] [--icon-layout below|beside|icononly]   # a stand-in desktop
           # of icons of both sources, their states, the band and the tips [S-5605]; the desktop's icon size [S-5593] and layout [S-13970]
Themia.exe --render tiles <outDir> [--wallpaper <picture>] [--raster 100]   # every picture a live icon's tile can be, three sizes, beside Windows' icons [S-24020]
Themia.exe --render drag <outDir>   # the locked desktop: an icon's move with its local grid, icons on the widget grid at each icon
           # size, a lasso selection of icons, several icons moved (drag-groupmove-*), both themes [S-11874]..[S-11879]; --icon-layout below|beside|icononly
           # instead: that layout's icons and fences at medium and large [S-13970]..[S-13976]
Themia.exe --check desk-select <out.txt> [--live] [--twice] [--glass] [--icon-layout below|beside|icononly] [--fence grid|list|horizontal]   # the locked
           # desktop's one selection through a real host and surface: --live drives it with real input (SendInput, over every
           # window), PASS or FAIL [S-12954]; host-level it also moves an icon into the fence and one on the free desktop, drawn
           # mid-move to <out>.move-fence.png / .move-free.png [S-13046], and two icons on the free desktop and into the fence,
           # nothing under the pointer (<out>.move-several-free.png / .move-several-fence.png, [S-13048], [S-16460]), two into
           # the fence with one icon's box entering first (.move-several-first*.png, [S-16461], [S-16463])
python scripts/own-desktop.py <log> <timeout s> Themia.exe --check desk-files <out.txt> [--part rename|files|parity|drags] [--displays 1|2]   # the desktop's
           # file work through a real host and the shell, on a folder and a clipboard of its own: every way into a rename and out
           # of it, select, new, delete, copy, cut, paste, undo, menus, views; PASS or FAIL [S-23200]. own-desktop.py runs any
           # check on a Windows desktop nobody sees, so nothing takes the user's screen or focus
Themia.exe --check first-drag <out.txt> [--kinds a,b]   # a desktop icon moves, every other kind stays [S-12950]: a first press on a row, a button, a track,
           # a thumb, a text box, a chart, an empty spot, dragged through the card's own steps off-screen, PASS or FAIL [S-13060]
Themia.exe --check drag-bench <out.txt> [--frames n] [--events n]   # what each stage of a move's pointer step costs on a real
           # surface of 21 widgets, an icon on the locked desktop and widgets in edit mode, solid and Liquid glass [S-11890]
Themia.exe --render editbar <outDir> [--theme light|dark] [--only bar|pages|general|appearance|display|views|select|marks|follow|indents]   # the edit bar (editbar-*: nothing,
           # one, several selected, problems, an entry open, Add widget lit (-gallery), narrow), placing; every page's flyout with
           # its pickers open (page-*-general*, -accounts*, -display*, -views*, -appearance*); the selection's page
           # beside real cards (select-*) [S-2328]; the edit marks (marks-*) and a block resized by the selection's frame
           # (marks-*-block*, [S-2460]); a flyout following its page as a card opens and closes (-follow-*, PASS or
           # FAIL, [S-2350]). There is no settings window [S-3585]
Themia.exe --check typing <out.txt>   # every kind of text input of a settings page (and a widget's own boxes) typed into while the
           # state changes and a search's answers come late and out of order: no letter lost, no box replaced, PASS or FAIL [S-23820]
Themia.exe --check refresh <out.txt>   # weather on the device's location over a stand-in network: no warning before a lasting failure;
           # Refresh in one widget's menu asks every source of two displays once [S-23824]
Themia.exe --check editmode <outDir> [--theme light|dark]   # edit mode through a real host: coming and going step by step, what
           # a move, a resize and a placement leave on the screen, the clicks that open and close a widget's settings, PASS or FAIL [S-23580]
Themia.exe --check displays <outDir>   # one view on two stand-in displays, the taskbar left on one and right on the other,
           # through a real host and surfaces: the layout begun at each display's visible corner, every card clear of both
           # taskbars, placement at the far edges, a widget dragged over each taskbar staying there (the visible minimum kept),
           # a view shown on the other display with nothing stored moved; then a view on a coarser and a finer display: scaled with
           # nothing stored, a widget dropped there where it was let go and no other stored box changed, one undo; a taskbar that comes on a display of the view's own grid; PASS or FAIL [S-855] [S-19100] [S-19104] [S-20898]
Themia.exe --render scaled <outDir> [--displays WxH[+bar],..] [--raster 100] [--machine sample]   # Home, Work and a sample desktop as displays of other
           # sizes show them (default 2560x1440 down to 640x480, in DIPs; +bar: its taskbar's height, 48): <view>-<w>x<h>.png the real cards with the grid over them,
           # <view>-sheet.png every display beside the design, each box with its cells, a kept seam green, a lost one or a box off its
           # cells, outside or over another red; FAIL where showing stored anything [S-20891] [S-20898]
Themia.exe --render layout-editor <out.png> [waitMs] [--empty] [--choose]   # --choose: the last pane chosen, its Opens open
Themia.exe --render showcase-views [<statePath>]   # one view per widget kind at its min, natural and max; quit Themia first
Themia.exe --render scene <scenes.json> <scene> <out.png> [--scale <n>]   # a store scene: a whole desktop of widgets
           # to one PNG of exactly screen × scale px (default 2) [S-1074]; store/capture.ps1 draws every scene of store/scenes.json
           # a scene widget may carry "selected": true; a "readyMade" entry too (all its widgets) [S-11860]
Themia.exe --render view <id> <out.png> [--screen WxH] [--theme light|dark] [--scale <n>]   # a prefilled view, on a whole desktop [S-22971]
Themia.exe --render recipe <id> <out.png> [--states kind=state,..] [--scale <n>] [--theme light|dark] [--edit]   # a ready-made
           # group placed, as a scene; --edit: edit mode, the placed widgets selected; no state: its "sample" preview [S-2475]
Themia.exe --check menus <out.json> [--kinds a,b] [--png <dir>]   # every kind's right-click menus (card in use and in edit mode, one and
           # several selected, its items'), read as data and held to the one structure, PASS or FAIL; --png draws each [S-23697]
Themia.exe --check inline <out.txt> [--kinds a,b]   # every widget's inline box (add row, rename, title, search) open over its rest
           # state at min, natural and max: a finding per part that moved, grew or went; FAIL on any [S-13950]
Themia.exe --check full-view <outDir> --wallpaper <picture>   # a note and a scratchpad full screen: the ground against the card's, PNGs, the text there and back; PASS or FAIL [S-23717]
Themia.exe --check still-text <out.txt>   # a note's text at rest, with the keys in it, typed in and at rest again: no character moves; PASS or FAIL [S-23547]
Themia.exe --check family <out.json> [--theme light|dark] [--kinds a,b]   # the family's render walk [S-6731]; run by
           # scripts/family-check.ps1 over both themes against its baseline
Themia.exe --check switch <rounds> <out.txt> --times   # how long a view switch takes, press to first frame to rest, and what each stage costs [S-23500]
python scripts/own-desktop.py <log> <timeout s> Themia.exe --check full-screen <out.txt>   # the pause during full-screen apps: a real host, two
           # stand-in displays, another process's windows going full screen over them, PASS or FAIL [S-23644]
Themia.exe --check layout-cycle <out.txt> [--part known|kinds|mixed|gallery|switch|rescue] [--scale 1.5] [--seconds n] [--seed n] [--kinds a,b] [--shard i/n]
           # no layout goes round without end: cards at every size, state and scale, and the gallery in use; a finding names its seed [S-23861];
           # switch: from Add widget to Add icon and back, on a real surface too [S-23950]; rescue: one put
           # there on purpose stops its widget alone [S-23862], and one in the frame itself is noticed [S-23863]
Themia.exe --check resources <out.txt> [--part rest|edit|switch|gallery|cpu] [--covered|--away]   # memory by owner, processor time and
           # wake-ups of two full 4K desktops, against budgets on the published build (publish.ps1 first), about a minute a part [S-23900]
Themia.exe --check switch|startup|drop|ui-bench|clock-style|desktop-items|desktop-menu …   # the rest: --render list says each
Themia.exe --render gallery <outDir> [--theme light|dark] [--category Id] [--edit] [--width w --height h] [--displays WxH,..] [--wallpaper <picture>] [--raster 100]
           # the widget gallery: every tab, searches, a widget clicked, several picked, a drag; the icon gallery (-icons*)
           # under way; --displays small monitors after it (three tabs, a search, a focus) [S-14917] [S-16410] [S-16564]
Themia.exe --check gallery <out.txt> [--width w --height h] [--displays WxH,..] [--wallpaper <picture>] [--raster 100] [--times]   # under the bar (its beak), the head,
           # column bentos (no hole, feet, titles), search (first 8, keystroke ms), a click (picks only), the icon gallery's two tabs, keys, quick
           # settings' two sizes, drag and drop (no jump, whole cells, settings open), each display of --displays; PASS or FAIL
           # --times instead: how long both galleries and every tab take to open, first and again, and what stays once closed [S-23864] [S-23865]
Any render: [--lang <code>]   # any of the forty (en, de, … zh-Hant, … my)
           [--icon-census]   # beside each PNG <png>.icons.json: every icon drawn and its box; then
           # python scripts/icon-clip-check.py <dir> names each icon cut by its box, measured on the PNG [S-2377]
--render editbar, --render iconpicker: [--raster 100]   # drawn at 100 % whatever the display's scale [S-2377]
```

Build output (`artifacts/`, `bin/`, `obj/`) cannot be read by agents; write render PNGs outside it.

Compare render sets with `python scripts/pngdiff.py <before> <after> [--noise <dir>]` (colour and
alpha; never diff with `getbbox()` on an RGBA difference, which sees alpha only and calls every opaque
render equal). Render the "before" set twice with the same build and pass the second run as
`--noise`: changes inside what moved between those runs (live readings, the clock, async loads,
animation frames) are reported as noise, anything else as `pixels`.

**Never start `Themia.exe` without `--render` or `--check` as the first argument.** A bare start hands off to
the copy that is already running and toggles its edit mode. Do not drive the user's running
windows, and do not touch `%APPDATA%\Themia` or `%LOCALAPPDATA%\Themia`: the renders use a detached
state store.

## Layout

```
src/Themia.Sdk/    the widget SDK, pure (docs/WIDGET-KIT.md 4.2): no assembly of ours; Core builds on it.
  Localization/ (+ Locales/*.json: the host's Str; StringTable, LocalText) Diagnostics/ (Log) Links/ Time/ (CalendarDays) Shell/ (Glyphs)
  Kit/ (the widget kit's pure parts: KitItem, KitAction/KitMenu, KitKeys, KitSpec/KitPlanner (rich, lined, table, schedule, check looks), KitPages/KitDays, KitChecks, KitScreens, KitFreshness, IKitConfig, IKitSource)
  Services/ (the service layer: ServiceDescriptor and its strategy sets, sign-in members, RateLimitRules, ServiceFailures, paging, GraphQL/form envelopes)
  Model/ (WidgetConfig, FillChoice, RefreshPreferences, ContentAlign; Configs/: the shared config bases QuickToggle-,
  PowerButton-, Weather-, SkyPlace-, GaugeConfig and the config contracts ISetupRule, IPlaced, IContentAligned)
  SystemData/ (the hub's data: FeedKey, SourceId, Sources and their snapshots, MeterReading, series, SystemInterests
  with IReadsSystem, ISystemFeeds, WatchSlot) and the system rules in Widgets/ (meters, details, drives, audio, music)
  and the local stores' shared data and rules (clipboard history, alarms, focus, notifications, Notes/NoteMeta,
  Habits/HabitLists with the periods and streaks, screen time, the gallery's sources, scans and Bing photo)
  and the file widgets' shared data (FolderBadges, RecentFileRules, DesktopCell (the cell at each icon size), DesktopTip, the app layouts: AppLayoutModel, LayoutTree,
  LayoutPlan, IHoldsAppLayouts; VideoStreamRules, HlsVariants, the stream's facts; Files/: FileNames, FileDrops,
  SurfaceDrops, DesktopItem with DesktopItemKeys, DesktopCommands (what a command does to a selection of
  desktop icons), DragGhost (Explorer's drag picture; a desktop icons' move shows the held icon alone, `OfMove`), TypeIconName, FenceRules (a fence's rules), DesktopSortBy and the
  records the file contracts carry; Widgets/FenceGrid, a fence's cells (the one layout of its body); Model/Configs/IHoldsDesktopItems, a fence's config contract)
  Widgets/ (WidgetArea, LayoutMath, keys, fits, styles, IShownSettings, Formatting, RingArc, item roles,
  HexColor, PlaceLookup, WebInput) Settings/ (ColorPresets, ColourPicker, ScreenPick, ReorderKeys; SettingsLines: the one
  settings-row model, `SettingsLine` and its kinds, and SettingsRows: the row vocabulary) Shell/ (Glyphs, KeyChord, MenuArt,
  the item menu's line layout, Notice) Sync/ (UpdateCadence, HostCadences) Files/ (DropEffect) Modules/ (the ids,
  WidgetDescriptor, ModuleCatalog, IProviderModule, ProviderCatalog, FeatureSet, CadenceRow, WidgetTraits, AddPlacement)
src/Themia.Core/   pure logic, no UI types, no Windows dependency. The host's rules, and the widgets not yet moved.
  Geometry/ Model/ (state, Configs/* with each in-Core widget's descriptor) Storage/ (atomic store, load validation, StateJson)
  Widgets/ (per-widget rules) Accounts/ Mail/ Office/ Tasks/ Notes/ (NoteStore) Habits/ (HabitListStore)
  Settings/ (the settings as lines: SettingsMenu*.cs, one builder per section, ViewsMenu, DisplayMenu, AccountsMenu,
  AccountForm, UninstallPlan; SettingsPages: the edit bar's five pages over them)
  Shell/ (EditBarLayout, SelectionPage, PageNavigation: where a settings page stands, its view only drawing it) Motion/ Licensing/ Net/ Sync/   Accounts/HostProviders.cs (the five account providers as modules)
  Desktop/ (the desktop layer's rules: DesktopReconcile, DesktopViews (which items each view shows, and what becomes of new ones there), DesktopGrid (icons on the widget grid: their box, arrivals,
  auto arrange, a drop back), DesktopSelection with DesktopPicks (the locked desktop's one selection,
  of icons), DesktopDragOut, DesktopSort, DesktopBackground, DesktopFences (which items stand in a fence: membership,
  routing by rules, making and removing one, laying its icons on the icon grid, the one drop cell; FenceCells, its rect on the grid), DesktopDeleteUndo and DesktopFileUndo (Explorer's undo of the desktop's file steps))
  Services/ (the service sync's engine: ServiceClient, ServiceMemory, ServiceEntries, FixtureReplay; Sync/ServiceShelf)
  Model/FirstRunDesktop.cs (the first-run seed as data: ids and config fragments)
  Model/ReadyMadeGroups.cs (the ready-made groups as data: kinds, boxes in DIPs, config fragments, starters; the gallery hides them, [S-16723])
  Model/WidgetSelection.cs (the edit-mode selection of widgets; SelectionRules: lasso, Tab, PressTarget)
src/Themia.Sdk.WinUI/  the widget SDK, WinUI: IWidgetModule, IWidgetHost (+ IShellLauncher), WidgetMenuLines, view
                   Kit/ (KitList, the look-agnostic list shell, over an IKitLook: KitRichLook, KitTableLook, KitScheduleLook, KitCheckLook or
                   a widget's own; KitStatus, KitStatePanel, KitBinding, KitMenuLines: the kit's UI parts),
                   contracts (IWidgetView, IWidgetSurface, IWidgetKeys, IWidgetDropTarget, ...), Ticker, Fluent,
                   ThemeBrush, ItemFill, ItemMenu, RowFocus, WidgetItems, ConfirmDialog, RingPart,
                   UiLanguage, ScrollFade, Notices, the bases (Bases/: Items' tile, Gauge's GaugeView; Items/: the
                   item base's ItemView, ItemFace, ItemGraphFace, ItemList), the meters' non-visual plumbing
                   (Widgets/Meters: MeterSource, MeterFeed), the details' shared views (SparkBand,
                   CoreGraphGrid), AudioFeed, the screen-time widgets' shared parts, AddFooterRow,
                   RotatedBox; Modules/: the host's contracts (IWidgetHost's members, among them the file shell's:
                   FileIcons, FileClipboard, Folders, FileOps, ExplorerMenus, RecentFiles, AppLayouts, Streams; DesktopItems with its
                   Fences, IDesktopFences;
                   SettingsHost for a module's menu lines); Shell/: ColorChoice, PlaceSearch,
                   MenuArtIcons, FolderBrowse, ScreenTimeMenuLines, SkyPlaceRows. References Themia.Sdk only, never Core. What
                   needs Win32 (eyedropper, file icons, geocoder, the OLE drop target, the shell's file operations and menus)
                   is the host's, behind those contracts or installed at start (App()).
                   Files moved into the SDKs keep their Themia.Core.* / Themia.App.* namespaces.
src/Themia.App/    WinUI 3 shell, native code, widget views
  Interop/         Win32 ([LibraryImport]), desktop layering, hotkey window
  Services/        AppHost*.cs (state, displays, placement, clipboard, keyboard lease, suspend, license),
                   shared samplers and sync services (accounts, mail, tasks, files, web; every sync an adapter over
                   Core's Sync/SyncEngine and WriteDrain, every request through Net/HttpCore);
                   Kit/ServiceSync.cs (the one service sync, IWidgetHost.Services)
  Shell/           DesktopWindow*.cs (one surface per display; .BarMenus: the edit bar's flyouts, .Properties: the
                   selection's entry and page, .SettingsMenu: the settings pages' hosts and deep links), EditBar,
                   WidgetCard, picker, view bar, CardWidgetHost (a card's IWidgetHost), Gallery/ (renders and checks),
                   Pages/ (PageFlyout, PageView: every page drawn as Windows' settings cards; PageRows, SelectionRows)
  Widgets/         WidgetCatalog (views from the registry), SetupPrompt, WidgetDrag, ItemPalette: no widget
                   of its own, the app hosts modules only (THEMIAMOD005 if it declares one)
src/Widgets/Themia.Widget.<Name>/     a widget module project (every widget, 109): module, config, view, Samples/
                   (its sample, ships), Preview/ (render-only states, Debug), Localization/Locales/ (its own
                   <Name>Str), SPEC.md (its section), Tests/
src/Providers/Themia.Provider.<Name>/ a provider module project (none yet; plain net10.0 over Themia.Sdk)
src/Themia.Localization.Generator/   build-time generator: Locales/*.json -> the `Str` enum
src/Themia.Modules.Generator/        build-time generator: [assembly: ThemiaWidget] -> the static ModuleRegistry
tests/Themia.Core.Tests/             xUnit over Core and the SDK, named after SPEC tags
tests/Themia.Modules.Tests/          one host for every module (globs them, compiles their Tests/), conformance
docs/STORE.md      Microsoft Store release       scripts/   publish.ps1, package.ps1, package-logos.py
SPEC.md            the behaviour spec (tags [S-NN])
```

One window per display, not per widget: every widget on a screen shares one transparent
surface that is the desktop itself ([S-5501]), clipped with `SetWindowRgn` to the work area. Geometry is stored as whole 10-DIP cells of its view's one grid
([S-19620], [S-20890]) and held in memory as fractions of that grid's screen (the whole monitor in whole cells), counted from
the corner of the display's visible desktop (`ScreenMetrics.Origin`, [S-19100]): a point of a surface becomes a place in the arrangement only through
`GridGeometry.FractionAt`/`FractionOf`/`PointAt`, a card's box only through `PaintedCell`. A view owns its widgets and
holds one arrangement, made on one grid ([S-19600], [S-20890]): a display of that grid with as much of it visible shows it as it is, any other (its taskbar larger, too) shows it
scaled line by line onto its own (`AppHost.ShownArrangement`, `ArrangementScale`, `ScaledArrangements`; at zoom 1, held and never
stored, [S-20891]..[S-20896], [S-20901]..[S-20909]); every geometry write takes its boxes inside its `Mutate` from `AppHost.EditArrangement`, and what
it leaves on a scaled one goes into the view's arrangement in the same undo step ([S-20895]).

Adding a widget or a provider is creating its folder: run `scripts/new-module.ps1` (it writes the
project, the module class with its descriptor, the config, a view stub, the 40 locale files, the
`SPEC.md` with the next free tag block, a first test, and one line in `Themia.slnx`). The glob
references, the registry generator (THEMIAMOD001..005: the id is the folder's name in camelCase)
and the module test host pick it up; nothing in the app, Core or the SDK is edited. A **family** of small
widgets that share their code (a widget a reading, split from one that showed many: the weather facts, [S-13900])
is one project marked `[assembly: ThemiaWidgetFamily]` that declares each kind with its own id, module and
config ([S-6901]); the file lists (`folder`, `recentFiles`, `fileQuery`) are one family with one view over a source each
(`FolderView` over `FileListSource`, what a kind may do in `FileListConfig.Use`, [S-20250]); a kind being tried out has the trait
`Experimental`, which the gallery and its page say ([S-20280]); a family's kinds share one add-page family (`AddFolderId`, `AddTree`). Every one-reading widget is a
**single metric**, one record on the meters' card (SPEC METRICS, [S-21960]..[S-21979]; docs/WIDGET-KIT.md 20.11): its kinds
as data (`MetricKind`), a `MetricModule` each, the read given as a `FactCard` record, `FactMeter` putting it on the meters' card
and the one view `MetricView` drawing it; no style but Card, and Gauge on a drive's used and free and a battery's health alone
(`IMetricStyle`); every judging word and its colour from the one table `FactLevels`; one item that lights and opens its
kind's source (`MetricKind.Opens`, [S-14706]); a system family's facts
through `SystemMetricPart` on `SystemMetricView`; never a widget of picked facts again, and no readout scaled to its card. Every widget whose face is a line of text (the user's own
words, the Text widget, `text`) is a **text kind** on one base the same way (SPEC TEXTS, [S-14930]..[S-14936]): `TextKind` data,
a `TextModule` each, the one face `TextView` (one block scaled as one at the content alignment, its line cut at the card's
edge, `TextRules`; the item that lights and opens its source, `TextKind.Opens`, `ItemLight`). Every widget whose face is one
icon (the Icon widget) is an **icon kind** on one base too (SPEC ICONS, [S-15000]..[S-15006]):
`IconKind` data, an `IconModule` each, the one face `IconView` (the Tile block's face without words, its glyph filling the inset,
`IconRules`; it opens its kind's source, `IconKind.Opens`, or presses as a button). A module builds
on `Themia.Sdk`, `Themia.Sdk.WinUI` and provider projects only: something it needs from the host is
an SDK change first, in its own commit (docs/WIDGET-KIT.md 4.1). A view asks the host through the
`IWidgetHost` its module's `CreateView(host)` is handed ([S-6913]) for the ticker, the launcher,
the Accounts page, the Recycle Bin, the power backend, the quick-setting toggles' sources, the web
answers the sync keeps fresh (`Weather`, `Quotes`, `Rates` over `Fetched<T>`, `Feeds`) and the system widgets'
sources (`System`: the hub's `Watch`/`WatchSeries` over `Sources`; `Drives`, `Audio`, `Brightness`,
`Media`, `Loopback`) and the local stores (`ClipboardHistory` with `CopyText`, `Alarms`, `Focus`,
`Notifications`, `Notes`, `Habits`, `ScreenTime`, `Gallery`), never `ShellLauncher`; a cue sounds
through `SoundCue`; a module's menu lines have no host, so what they read of one is installed at start: its
lists (`DriveList`, `AudioDevices`, `GpuAdapters`, `SymbolLookup`) and `SettingsHost` (the notes, the
habit lists, the screen-time history, the launcher, the picker's owner window); a config's sync wants go
through the SDK's `IInterests`/`InterestsBuilder.Of<T>()`, its hub wants through `IReadsSystem`, an
alarm through `IAlarm` and the clipboard history through `IKeepsClipboardHistory`; the account
widgets read `Office` (calendars, contacts, meetings), `Mail` and `Tasks` (`ITaskSource`, its feeds and
`ILocalTaskLists`) and a kit widget `Services`, while the sync services behind them stay host code;
their menu lines read `SettingsHost.Office`, `Tasks` and `AccountsWith(feature)` and choose accounts with
`AccountMenuLines` (or the SDK's `OfficeMenuLines`, [S-20030]). The stores' files (`notes/`, `habits.json`,
`usage_stats.json`) stay host code with their validation; `LocalStoreFixtureTests` pins their shapes. A host test that needs a real widget (the seed, placement, the
add menu, styles over every kind) lives in `tests/Themia.Modules.Tests`, which has every widget and
Core's internals; Core's own tests run over a registry of no widget. The app's settings are the edit
bar's pages ([S-2300]); there is no settings window ([S-3585]) and a widget has no settings page ([S-6536]).

## Engineering principles (non-negotiable)

- **No swallowed exceptions.** No empty `catch {}`. Every error is handled, or logged through
  `Themia.Core.Diagnostics.Log` (and surfaced as a notice where the user must know), or annotated
  `// ignore: <reason>`. Tell "absent" from "corrupt". Never delete user data on a recoverable
  error (a 401 means refresh, not remove the account).
- **No exception may escape a native callback.** Win32 hooks, `WndProc`s, `[UnmanagedCallersOnly]`
  methods and COM callbacks catch, log and return.
- **Validate at every trust boundary:** files, network JSON, clipboard, drag data, user input. Parse
  into typed models; a bad document is rejected or repaired to defaults, loudly, never half-built.
  Closed sets (kinds, providers, actions) are `enum`s, not strings.
- **Persisted writes are atomic** (temp file + rename) and single-writer. Token refresh and every
  read-modify-write are single-flight.
- **RAII for every Win32/COM/GDI/clipboard handle** (`SafeHandle`, `using`); free on every path.
  Subscribe in `Attach`, unsubscribe in `Detach`. A dispatcher timer a view holds is a `HeldTimer`, stopped in `Detach` ([S-23731]: a
  `DispatcherQueueTimer` whose Tick holds its holder is never collected, stopped or not). `--check switch 2 <out.txt>` finds a view that stays.
- **No new wall-clock timing in correctness paths.** No "sleep until it is probably ready"; be event-driven.
- **Design tokens, not literals:** `Fluent.*` spacing and type, theme brushes via
  `ThemeBrush.Of(...)` (Themia.Sdk.WinUI), never a hard-coded colour or font size.
- **One path, never two.** No flag keeping the old implementation beside the new one, no parallel code
  doing the same job. Replace cleanly and de-risk with tests.
- **No backwards-compatibility code.** The app is unreleased: change the schema in place. No
  migrations, legacy-key readers, "old shape" repairs, or tests for loading older files ([S-1050]).
  Corrupt or hand-edited files are still rejected or repaired and logged: that is validation.
- **Native AOT** (`PublishAot`, `IlcTreatWarningsAsErrors`): no reflection JSON (use the source-generated
  `AppStateJsonContext`), no `dynamic`, no WMI / `System.Management`, no `PerformanceCounter`, no
  `Marshal.GetActiveObject`, no culture data (`InvariantGlobalization`: use `LocaleFormat`, not
  `ToString("MMM")`). COM through function-pointer vtables as in `CoreAudio*.cs`. A new NuGet
  package only if unavoidable and AOT-clean.
- **Secrets** never in source, logs or output. `Log` redacts centrally ([S-983]); keep it that way.
- **Resource-conserving:** share services between widget instances, never poll faster than the data
  changes, ask the shared ticker for the slowest cadence that is correct.
- **Tests for logic.** Parsers, formats, rules, state machines, merge/sync, invariants: put the logic in
  Core and test it. Skip pure UI wiring. Every bug fix ships a regression test that failed first.

## Spec and tests

- Read the subsystem's section in `SPEC.md` before changing it. Behaviours are tagged `[S-NN]`; the
  index of sections is at the top. New behaviour gets a tagged line in the right section.
- Mirror tags in test names: `S512_rejects_a_secret_without_its_envelope`.
- Separate refactor commits from behaviour changes. A refactor leaves tests green without editing
  them; a behaviour change edits the test first.
- Write-ups belong in `SPEC.md` or a code comment, and
  new `.md` files are only for docs a user or contributor reads (README, CONTRIBUTING, docs/).

## Working conventions

- **Widget sizing, one path** (SPEC "Widget sizing (SIZE)", [S-20600]..[S-20606], [S-2438]..[S-2448];
  docs/WIDGET-KIT.md 17; owner 2026-12-23, WR-156, WR-157): **the user sizes a widget, in every direction, from one shared
  least up; what it shows there is a short list of forms, stated as data.** A kind states `WidgetDescriptor.Sizing` (a
  `WidgetSizing`) from its config: its Natural alone, what a new card gets (`WidgetSizing.Of`). Least (20) and ceiling are every
  kind's; no kind holds an axis, keeps a shape or has a range of its own, except a desktop icon (`WidgetSizing.Fixed`);
  `OnePathSizingTests` fail on the old names. The host adds a kind at Natural, resizes it one grid cell at a time on each axis
  ([S-14500]), and keeps a card's size when a setting changes ([S-20068]); the grid is always on ([S-06]) and fits every size to
  whole cells (`GridFit`, [S-11807]; a ready-made group as one block, [S-11808]: `ReadyMadeGroups.Laid`), so a kind states
  content's DIPs, never grid sizes.
  **Details leave and come back by one rule** ([S-20602]): a base or view states its forms, richest first (`FormNeed`: detail,
  the room at scale 1, smallest text and glyph), and `FormFit.Fit` returns the form and the scale: the richest legible
  (`ScaleFloor`: text 9, glyph 12), as large as the box holds. Few forms, in pure SDK code with tests; **never an
  `if (width < 120)` in a view**, never a second fit. Insets come from `FamilySpace.InsetAt` ([S-20603]). The reference is
  `RowForms` with `ItemView.FitRow` ([S-20604]). At the least size the one thing the kind is about is readable or its icon
  stands; in a large box the block reaches the inset on one axis, a stacked form where the box is far from its shape.
  **Items of one size** ([S-14810], owner 2026-11-20: "the widget items should actually have a fixed size. ... they should
  just keep their size and the last item will be cutoff to some extent then."): a list's items keep their natural in whole
  cells (`ItemSize.Optimal`) at every card size, stand from the content's top, touching (no spacing, owner 2026-11-19), as many
  as the card reaches, the last cut by its foot; a shorter list leaves the room under its last empty. **Item counts follow
  the card** ([S-14410]): no Size line, no Rows or count setting for identical items ([S-19929], [S-20070]), no stored count
  ([S-14502]); what the items are (which facts, a chart's span) stays a setting.
  Scale a block as one with `ReadingFit`/`BlockLayout`/`ScaleBox` ([S-12808], [S-12809]), a base's own face with its form's
  scale; rows and fills run to the card's edge, text keeps the item's inset. **A kind that is not a list never scales
  its face up to fill its card** (owner 2026-12-23, WR-170, WR-171): type and icons stand on steps, a larger box adds facts and what is left
  stays empty (docs/WIDGET-KIT.md 20.2, 20.3). Review a kind on `--sizes matrix` ([S-20606]).
- **No card header** ([S-12480], [S-12481]; owner 2026-11-16): a card draws its view and nothing over it,
  no title row, at any size. A title is the **Header** widget (`src/Widgets/Themia.Widget.Header`, [S-9600]),
  placed like any widget; every ready-made group starts with one ([S-12485]). What a header
  carried besides a name lives in the widget's own content: the sources' state as `KitStatus` over the
  content's top end, tools as a `ToolLine` (the content's first row, counted in the sizing), whole-widget
  commands on the card menu. Never add a header-like row, title or `SetHeaderTitle`-style hook back. The one exception (owner
  2026-12-17, WR-108; 2026-12-22: "all the lists … should get the header"): the **head base** (`Bases/Head`, SPEC [S-18800]..[S-20304]) is every list
  kind's, and Notes, Calendar and Scratchpad draw it too; the system meters have it (WR-172), and a kind that is a panel of several facts may
  (docs/WIDGET-KIT.md 20.2, D7); a single small fact never. A kind's config is `IHeaded`, its view hands its body to the one container
  `HeadFrame` and never places a head; the settings are the head's own, on the Layout tab, for every kind alike: Title bar (Top, Bottom,
  Hidden), Title bar icon (none; `HeadConfig.Icon`, [S-23800]: the person's pick alone, before the title; a kind that measures its title counts it with
  `HeadForms.IconRoom`), Roll up on click (off). Rolled up it shows an overview (icons or a number); its search is the kind's choice
  (`Head.Searchable`).
  **No context in a widget, no extra band** ([S-12800]..[S-12803]; owner 2026-11-17): a widget never names
  what a Header over its group says once (place, account, device or host, a list's or feed's name, its own kind's
  name, "Last 7 days"; a list's head alone names the list, its body never again; the Header holds the shared place, `showsPlace`); what a reading is, its
  name says once, in the title bar or the body, never a kind's glyph beside it (WR-170). Content stands one inset from every edge and reaches it: the card gives
  the top, the view the sides and foot. **A join is chrome, never layout** ([S-12483]; owner, 2026-11-17): a
  widget's content is laid out the same joined or alone; no view hears of its joins (no join hook, `CardContent`).
  A one-readout face (clock, date, the timers) stands on a type step its box picks, never scaled to fill its card (no Size setting,
  [S-2449] retired; docs/WIDGET-KIT.md 20.2, D2);
  the date is the Date widget's, never the clock's ([S-12805]); a quick toggle has no real minimum ([S-12806]).
- **Design rules, not bases** (owner 2026-12-23, WR-170..WR-174; docs/WIDGET-KIT.md 20): what stands inside a card follows the design rules
  there; a kind that is not a list has a layout of its own, one pure rule with a view that draws it, on the shared frames (20.12)
  where one fits. The bases below hold for the lists, for the message base, and for a kind not yet moved; never put a new single item on one.
- **Bases** (docs/WIDGET-RULES.md WR-25..WR-39; SPEC "The item bases (BASES)", [S-18640]..[S-18646], the gauge
  [S-17860]..[S-17862], its segments [S-18660]..[S-18662]): a base is one item's layout with optional parts, code of its own in the SDK
  (`Themia.Sdk/Bases/<Base>` pure and tested, `Themia.Sdk.WinUI/Bases/<Base>` its view; the item base's machinery in
  `Items/`): the row item (60 tall), the thin row item (one line, 30 tall), the tile (110 x 100, `TileLayout`; all in
  `ItemBase`, `ItemBases`; no column item, narrow or normal: WR-40) and the gauge (a 240 degree arc, the value and one name line
  centred in it, optional coloured segments that always show, the value drawn over each in that segment's colour (WR-43): `GaugeFill`, `GaugeSegments`, `GaugeLayout`,
  `GaugeView`; a usage gauge's sections are the one pressure rule's, `MeterPressures`). A widget maps its data to the base's record and builds no layout; a
  list, columns, a grid or a table is several of one base, never a base. A look is a base or it does not exist: no
  shared view that is not a base (`MeterView` is gone; each meter widget has its own view over `MeterSource` and
  `MeterFeed`, which lay nothing out). A single-item kind offers its base as the shared setting `SharedSettings.ItemBase`
  (`ItemMenuLines.Base`). A widget's error, set-up and empty states are the **message base** (`Bases/Message`: `MessageView`
  in place of the face, stacked and centred, WR-52; one data rule, `MessageRules`: old data keeps the face with the corner
  glyph, WR-54; a kind that can show it is never under its least, `MessageLayout.Holding`; SPEC [S-18670]..[S-18675]).
- **Concise first** ([S-666], user rule): a setting may only add more of the widget's own items (rows,
  columns, a larger number, a meter's history) or one closely related detail of them — never a control,
  panel or fact that is another widget's or Windows' job (a device picker, a detail/reading pane, a note
  list, a counts footer, the next days on "weather now").
- **One family** (SPEC "FAMILY", [S-6700]..[S-6732]; docs/WIDGET-KIT.md 16): a widget is drawn from the
  family's tokens (`FamilyType`, `FamilySpace`, `FamilyShape`, `ColourRole`; `Family.*` in WinUI) and its
  seven blocks (Header (the Header widget's only, drawn by the text base since 2026-12-16), Row, Readout, Chart, Tile, Controls in `Themia.Sdk.WinUI.Kit`, and the message
  base in place of the old Status block; a
  tool line `ToolLine`); the design's look tokens
  (`DesignState.Tokens`, `LookTokens`, [S-2130]..[S-2143]: frost, glass, text levels, weights, tracking, surfaces, row
  dividers, rendering mode) reach a widget only through them (`FamilyLook`, `Family.Brush`'s widget keys, the item
  layer), never per widget; the
  guards (`FamilyGuardTests`, `scripts/family-check.ps1`) hold shrink-only lists of today's offenders.
- **List widgets are built on the kit** (`Themia.Sdk.Kit` pure, `Themia.Sdk.WinUI.Kit` UI; SPEC
  "The widget kit (KIT)", [S-7000]..[S-7071]; design and as-built in docs/WIDGET-KIT.md 5, 6 and 11.2;
  RSS, `src/Widgets/Themia.Widget.Rss`, is the reference). A list widget writes: its config as an
  `IKitConfig` (Needs, Configured, AccountIds, Shows: its setup rule follows); a spec file with its
  `KitSpec` (row look, optional `KitShow` fields, columns, time, untitled and empty sentences), the
  mapping of its data to `KitItem`s (an id that is stable or a position on purpose, plain text, a
  `Uri` link) and its `KitAction`s per item (Open, OpenTo "<verb> on <Service>", CopyLink, CopyText,
  Refresh; no view or sort switch exists); an `IKitSource` over its host contract (`Read` gives items,
  one `KitOutcome` per source, the title; `Changed`; `Busy`; `Show(refresh)`); a view of a few lines
  that owns a `KitBinding` and forwards to it (`Attach`, `ApplyConfig` to `Apply`, `ApplySize` to
  `Size`, `HandleKey`, `ContextActions` to `CardActions`, `Detach` to `Dispose`; children `List`, `State`
  and last `Status`, `Status.Place(this)`); its page lines from `KitMenuLines`
  (`Count`, `Shows`), its accounts from `AccountMenuLines` ([S-20030]; a free input is the menu's ask or list, [S-3719]). The kit decides the screen (`KitScreens`), the plan
  (`KitPlanner`: the rows, lines and fields the config states), the row look (`IKitLook`: a widget's own lead, end part or look
  of its own, never a row of its own, [S-7074]), the keys (`KitKeys`: click focuses, double-click/Enter opens, Ctrl+C copies), the menu
  (`KitMenu`, through `ItemMenu`), the stale rule (`KitFreshness`: a problem glyph, the age on the
  Refresh line, never on the widget) and opening (through `IWidgetHost.Launcher` only). A kit view
  builds no scroll viewer, row focus, menu entry, ring or empty state of its own, and the kit's
  shared code names no service, header or error code (`KitConformanceTests`). Something the kit lacks
  (a row look, page overflow, a lead) is a kit change first, in its own commit with tests.
- **Online services are data plus rules** (SPEC "The service layer (SERVICES)", [S-9900]..[S-9931];
  design docs/WIDGET-KIT.md 5.7 and 13, as built in 11.2). A service is a provider project
  (`src/Providers/Themia.Provider.<Name>`) whose module returns a `ServiceDescriptor` (`Service`),
  its sign-in members (`SignIn`: `OAuthPkceLoopback`, `OAuthDeviceCode`, `PastedToken`), a
  `BuildSecret` key only when a browser member's secret is `BuildTime` (`THEMIA_CLIENT_SECRETS`), and
  its cadence row; its rules are `IServiceQuery<TWire>`s (or a `ServiceReplica<,>` and its views) and an
  `IServiceIdentity`, over its own source-generated wire types. Its widgets add a `ServiceInterest`
  from their config's `IInterests` and read `IWidgetHost.Services.Open(interest)` as their kit
  source. Nothing outside the provider names the service: no host branch, header name or error code
  (the conformance checks). Failures are the one vocabulary (`FetchStatus`: `SignInRequired`,
  `Forbidden`, `NotFound` included), reached only through `ServiceFailures.Classify`. Previews replay
  the provider's `Fixtures/<state>.json` (scrubbed: [S-7070]). Kit services are read-only: a write is
  an `OpenTo` web page.
- **Keyboard lease** ([S-800..812]): outside edit mode the surface is `WS_EX_NOACTIVATE`, so no widget
  receives keys by default. A widget that navigates with keys implements `IWidgetKeys.HandleKey(WidgetKey)`
  and gets the lease on a click; a widget with a text box calls `IWidgetSurface.RequestTextInput`
  from GotFocus/LostFocus. The lease ends on Escape, a click elsewhere or deactivation. One key
  vocabulary: Core `WidgetKey`.
- **Widget styles** ([S-6000]..[S-6010]): a look of the same data. The kind's config implements
  `IStyled` over its own `<Kind>Style` enum (`[JsonConverter(typeof(StyleJsonConverter<…>))]`, property
  `Style`, default first, copied in `Clone`); its labels go in a `Locales/styles-<kind>/` area. The
  registry, the strip's Style choice, load repair and `--style` find it on their own:
  no shared line to edit. An existing look option becomes the style, never a second setting. A style exists only where it shows the
  data differently (WR-173): a kind of one design has none, and a cut one names its successor (`IRetiredStyles<T>`, [S-21330]; docs/WIDGET-KIT.md 20.8).
- **One colour picker, Karpo's** ([S-1549], [S-1574]..[S-1577]). A colour is a menu's one colour row
  (`menu.Colour`, a Core `SettingsColour`; `ColorChoice` behind it): Default and the recent colours, two
  lines of presets, the mixer (spectrum, hue, a fill's opacity), the hex box (a colour may be typed there,
  as in Karpo's) and the eyedropper; layout and rules in `ColourPicker`. Stored as `#RRGGBB`.
- **The edit bar** ([S-2320]..[S-2329], Karpo's command bar, `karpo-app` docs/widgets.md §575): one 48-DIP row
  per display, one width, at the top, in one place, sliding in and out with edit mode and away while a widget is held
  ([S-2329], [S-23580]..[S-23585]: `EditChrome` in Core says how much of edit mode's look shows,
  `DesktopWindow.EditChrome.cs` draws it; a move, a resize or a placement leaves the local grid, the centre lines and the
  held widgets' corners alone; a selected widget under its page is behind it, as anything else, [S-23421]): the pages'
  entries (General, Accounts, Display, Views, Appearance;
  `SettingsPages.Entries`), the divider and the selection's entry in its kept room, no toggle (the grid is always on,
  no Snap to grid, [S-06]; widgets always go over the screen edge, no Over the edge, [S-2330]; widgets may always
  overlap, no Keep widgets from overlapping, [S-11959] retired), the problems' room,
  Add widget (it opens
  the widget gallery, [S-16728]), Add icon (the icon gallery, [S-23460]), Done. Each entry opens
  its own flyout hung from it by a beak (580 wide, at most 70 % of the work area, Windows' ground and cards,
  never the widgets' look), one at a time; the icon gallery's Not on view tab takes desktop icons moved onto it off the view
  (`UnplacedItems.Unplace`, [S-13713]). A click away closes every one of them, the galleries too ([S-23751]); on Not on view only
  a click does, never a drag ([S-23752]). No trail, no Undo/Redo buttons (the keys stay). Layout rules are Core's (`EditBarLayout`, `FlyoutPlacement`), metrics
  `ShellMetrics.Bar`, `.Flyout`, `.Page`, `.Inline`. **One setting, one level** ([S-3590]..[S-3592]): a setting
  is a widget's (its page), a view's (Views), a display's (Display) or Themia's (General, Accounts,
  Appearance), and that page alone sets it; a lower level that follows it just follows it: no copy and no
  link row ([S-3749]: the only link rows lead where the user must go to do something, an account to add or
  manage, `WidgetMenuLines.AccountsLine`), and no widget config holds a format, cadence, theme or language of
  its own. One kind of setting is on several pages: one stored value for all the
  widgets of a kind of data (Refresh, screen time's Hidden apps), on each of their pages, marked for all (`SettingsLine.ForAll`,
  [S-20660], [S-20661]). The guard tests (`S3592_`, `S2306_`) fail on a setting set twice, a widget's link to a setting it
  follows, or a setting without a page.
- **The app's settings are the edit bar's pages** ([S-2300]..[S-2309]), never a window. A page is Core
  lines (`SettingsMenu.<Section>.cs`: `SettingsToggle`, `SettingsChoice`, `SettingsSteps`, `SettingsSlider`, `SettingsMoment`, `SettingsDuration`, `SettingsColour`,
  `SettingsSubmenu`, `SettingsCommand`, `SettingsNote`, `SettingsField`, ...; a time, a part of the day or a date is a `SettingsMoment`, never a list, [S-24010]) keyed by paths that are the same
  in every language, grouped by one rule (`SettingsPages.Sectioned`) and tested in Core (`SettingsMenuTests`);
  the app draws them as Karpo's/Windows' settings cards (`Shell/Pages/PageView` lays them out; every input is one component in
  `Shell/Pages/Inputs/` over `RowFrame`, what a row opens at the row's own name, a child section alone one step in, [S-20120], [S-20121]: a page or a widget asks for an input by
  what it holds and never builds a control, `SettingsInputGuardTests`; Karpo's components one to one:
  the table in [S-2317]; a row that acts a card with a button of its words, one with nothing to say its button
  alone, [S-2318]): a row 48 tall (60 with a caption), at most two levels (a card and one level opened inside it; deeper is a sub-page behind a back
  head), every choice, colour, font, icon and lookup an inline picker in its card, never a popup. **No page of its own
  for one input, anywhere** ([S-2351]; owner, 2026-11-20: "this type of settings component should not exist anywhere in
  themia settings"): a line of text asked is a section in its own card (`SettingsRowKind.Ask`,
  Core's `AskInPlace`, `PageView.Asks`), its row its words, what it holds and the expand chevron; a sub-page holds many
  lines, never one input. **An "are you sure?" is Windows' own dialog** ([S-3727]; owner, 2026-12-25: "these kinds of confirmations should be done
  via system modals"): a widget's through `ConfirmDialog`, a page's through a row's `Asking`/`Confirm`; never an inline section, a flyout or a `ContentDialog`.
  A list is reordered live while dragged, the held item solid (`ReorderDrag`, [S-22970]). Every way
  into settings lands on its row (`RequestSettings(key)`, [S-3534]). The pages follow Karpo's (`karpo-app`
  origin/master): every view, display and account is a **thing**, a card that opens in place
  (`SettingsSubmenu.Card`, its `Caption`, its head's `Tools`, dragged by its grip, [S-2310]); what opens is scrolled
  into sight as little as it takes, gliding, as Karpo's (`PageReveal`, [S-2347]); and no line acts
  on "the selected" view, display or account; the Appearance page opens on a live preview of real cards
  ([S-2311]); the styles are Karpo's palettes plus Liquid glass, a card material drawn from Core's values
  (`DesignPresets`, `LiquidGlass`, [S-2122], [S-2123]). The app-layout editor, Themia's
  one window, is a `PageView` too ([S-20485]).
- **View links** (SPEC "VIEW-LINKS", [S-3300]..[S-3311], [S-11900]..[S-11958]; docs/WIDGET-KIT.md 19):
  what is pointed at in one widget lights the same thing in the others of the view. A kind declares what it
  publishes and follows in its descriptor (`WidgetDescriptor.Links`, a `LinkUse`; its code names exactly
  those `LinkTopics`, `S11906_`), keys through `LinkKeys` only, joins through `WidgetLinks` and draws the one
  look through `LinkLights`/`LinkLook`/`LinkCard` (hover fill; selected fill and accent pill; others at
  0.6 or 0.3). SPEC's topic table is made from the descriptors (`S11907_`).
- **Data sources** ([S-23849]): a widget that shows an outside service's data says so in its descriptor (`WidgetDescriptor.Sources`, a metric's
  `MetricKind.Sources`, out of `DataSources`); About lists `DataSources.All` once, with each site and licence. Never a source line on a widget or its settings.
- **On/off controls** ([S-23840]..[S-23848]): one click is one change. State that is somebody else's (Windows, a player) goes through one `SwitchDriver`
  (`SwitchIntent`) a thing, never a guard that drops clicks; a tap that switches is hooked with `Taps.Each`, never `Tapped` alone.
- **One menu structure** ([S-23690]..[S-23697]; owner, 2026-12-25: "all should have a topbar", "similar actions in the similar
  places"): every right-click menu has a bar in the one slot order (`QuickCommand`: Cut, Copy, Paste, formats, Rename, Share,
  Duplicate, Delete, Refresh, Settings), then lines by `MenuSection` (Open, Act, Copy | Remove | Arrange | Themia), sorted by
  `ContextMenuLayout.Split`, never by a widget. A card's menu is `ShellMenus.ForCard` (a slot a widget has nothing for is greyed,
  never left out); a view gives `WidgetAction`s with a section (its Refresh, Rename, Copy and Paste are read from the glyph); an
  item's menu gets Refresh and Settings from its card (`IMenuHome`), so none lists a Refresh. No line repeats the bar, a click
  or a setting; Show more options is for real files alone. `--check menus` holds every kind to it.
- **Item menus** through `ItemMenu`; icons through `Glyphs`; lists keep `RowFocus`/`ScrollFade`. One leading column
  ([S-12952]): a toggle or choice line shows its check or dot in the icon slot (`MenuMarks.Slot`), never a
  Toggle/RadioMenuFlyoutItem or AppBarToggleButton (`S12952_` guard, no file excepted; the view bar's select menu too).
- **Widget selection, no groups** ([S-1580]..[S-1597], [S-2450]..[S-2457]; owner, 2026-11-17: "actually remove
  the group feature"): there are no groups, no `WidgetGroups`, no view `Groups`, no widget `group`, no Ctrl+G, no
  group page; a state file that still names them loads with those keys dropped loudly (`StateDocument.DropUnknownKeys`).
  Edit mode selects widgets (`WidgetSelection`: a press the widget alone or keeps a selection that holds it, a click
  narrows, Ctrl/Shift+click toggles one, the lasso what it touches, Tab one by one, Escape clears); several selected
  move as one block (snapped, whole device pixels, [S-11873]; over any widget, nothing keeps them apart), resize as one block by the
  selection's frame round them or Shift+arrows (`BlockResize`: scaled about the opposite edge, every edge on a grid line,
  on a common step, each member in its own sizing, [S-2460]..[S-2465]) and are set together on the page
  of several ("For all of them" and Appearance, [S-11754], [S-11755]). One selected card shows its marks; **two or more
  show none of their own** ([S-14310], owner 2026-11-20: "when mutliple widgets are selected the individual widgets
  corners in the group should not be highlighted / show up"): the selection's frame alone marks them (edit mode: its
  hairline, markers and grips, the members' grips inert; the widget gallery: its four corners round the picks), counted by one rule (`SelectionRules.Framed`, the marks by
  `SelectionRules.MarksShown(…, framed)`, re-applied by `DesktopWindow.SyncFrame`); a selected
  card's grips and move area are lifted over every card (`WidgetCard.MarkerLift` on `EditMarkerLayer.Lifts`,
  `SelectionRules.PressTarget`, [S-1597]; a member of several its move area alone) so one under another keeps all its
  handles; the drawing order stays.
  **Any two cards whose cells meet join** (`CardJoins.Paint`: neighbours by cells, [S-2240], [S-2248], [S-2249]):
  square inner corners, one outline with no line at the seam ([S-11870], `CardOutline.Seams`), in Liquid glass one
  body (`CardJoins.Bodies`, [S-2123]); a desktop icon never joins (`WidgetTraits.NeverJoins`, [S-11880]); there is
  no gap between widgets, every card paints its whole cell ([S-11884]); a view whose fill reaches the card's edge
  takes the card's corners (`IWidgetCorners`, [S-11883]). The cards a drag carries join only among themselves
  ([S-2457]). Everything that produces or moves widgets is the one placement session (`PlacementPayload`: a new
  widget, a ready-made group, a copy, a move); a ready-made group lands as loose widgets laid as one block
  (`ReadyMadeGroups.Laid`) and selected ([S-2471], [S-2475]).
- **The widget gallery is the add page** ([S-14910]..[S-14917], [S-16400]..[S-16410], [S-16550]..[S-16566], [S-16721]..[S-16729];
  owner, 2026-11-21 and 2026-11-23): Add widget (every way in: the bar, the menus, Ctrl+N, a lassoed area) opens a window flush
  under the bar hung from Add widget by a beak; the old add page (rail, stacks, preview, pictures) is gone. Its categories are
  tabs at the top, a hint, the switch Cards / Transparent (`WidgetGalleryView.Ground`, what the cards stand on and a widget added keeps, [S-23470])
  and the always-open search box (its first 8 finds) at the line's end, over a well that shows the desktop's own wallpaper
  (`Backdrop.PlainAsync`); no ready-made group while `WidgetGallery.ShowsGroups` is off ([S-16723]); real sample cards on the display's own grid,
  every widget with all its layouts side by side, each card as it is by default with its own title bar, and no second title: none over a card,
  a section's only where its cards do not say their own name (clocks, dates), packed without a hole ([S-23980], [S-23983], [S-23984]; a new kind or style goes into its tab's file, `GallerySectionsTests` fail until it does, [S-23982]), a search's finds each under a small
  title ([S-16721]), every tab exactly the owner's **curated layout** (`CuratedLayout`: columns of fixed widths in blocks two apart (a wider sheet scrolls both ways), titled sections, each widget at
  its own cells in its section (placed and moved in the editor as on the desktop, held in its column), widgets that touch one
  group that picks and places as one, `CuratedBento`; one file a tab, `src/Themia.Core/Widgets/GalleryLayouts/<tab>.json`, edited in
  the gallery's Debug-only editor, `WidgetGalleryView.Editor.cs`, which saves into the repo; [S-16740]..[S-16746], [S-17160]..[S-17165], [S-17220]..[S-17227]), a search one **column bento** (`WidgetGallery.Lay` with `GallerySizes`, Core, tested: columns of different widths
  first, every piece as wide as its column or side by side at one height filling it, as tall as its sizing makes it there plus
  its title's rows, one cell between cards, no hole in a column (`Holes`), the feet evened (`Ragged`)); Quick settings is
  sections under headings instead (`LaySections`: the toggles in each style, square, in this PC's real state, then the power
  buttons, [S-16724]..[S-16726]). A click only picks ([S-16722]), the arrows move the pick, Enter places it; a drag is the one
  placement session (`PlacementPayload.ForGallery`, held where the pointer held it: no jump) and a drop closes the gallery and
  opens the placed widgets' settings page. The model it reads is Core's (`AddTree` the subjects and families, `AddPage` the
  sections and search); a widget places itself in the tree through its descriptor; a recipe is data only.
- **The icon gallery** ([S-23460]..[S-23463]; owner, 2026-12-25): Add icon opens the same window (`WidgetGalleryView.ForIcons`) with two
  tabs, each one `IconPageView` of the desktop's own icon views: **This PC** (a new shortcut, then each drive, Bluetooth device, saved Wi-Fi
  network and adapter by itself, the groups side by side and wrapping, `IconOffers.Lay`, [S-24026], Core's `IconOffers.ThisPc` over `AppHost.Things`; what the view has is marked) and **Not on <view>** (the
  Unplaced icons page). Its head's switch shows them in each icon layout, a preview only: an icon lands in the desktop's ([S-24040], [S-24041]).
  Desktop icons are never in Add widget (`WidgetDescriptor.IsDesktopIcon`). Renders and checks read
  `SampleThings`, never this PC's names.
- **The owner's widget review** ([S-17240]..[S-17248]): the gallery's Review (Debug only), a table of every widget grouped by verdict with its styles as rows and a preview, writes his notes per widget kind
  into `review/widgets.json` (git-ignored; `review/widgets.md` the same as a list): verdict, priority, ready-made comments,
  each style and setting Keep/Refine/Remove with a note, styles and settings to add, a comment. Read it when asked to work
  through the review; set a widget's `"handled"` (date and what was done) when its notes are done, never delete his notes.
- **Samples and previews** ([S-11850]..[S-11854]; docs/WIDGET-KIT.md 6.8): **a widget's sample ships, its
  render-only states do not, by folder.** The sample (the gallery's card, on the sample day's data in
  `Themia.Sdk/Samples`) is `IWidgetSample.ShowSampleAsync` in the module's `Samples/<Name>View.Sample.cs`,
  compiled in every configuration; error, loading, empty, hovered and edge-case states are
  `IWidgetPreviewState` in `Preview/`, removed outside Debug by `src/Widgets/Directory.Build.targets`, and
  their `sample` state calls the sample. No `#if` in either. A sample holds its data in the view alone, never
  writes a store, the clipboard or anything another widget reads; a view whose host already hands it
  sample data (the meters over the sample PC) has none. The sample PC and a gallery service reach a
  picture's cards only through their host (`SampleWorld`, `PreviewCardHost.Samples`), never a static.
- **The locked desktop** ([S-2008], [S-11874]..[S-11879], [S-12950]; owner, 2026-12-25: "locking widgets should not be a
  separate thing anymore. the widgets should always be locked when not in edit mode. (except for the icon widgets)"):
  outside edit mode only desktop icons move, are selected or are deleted; every other widget, a fence's card included,
  stays, and a press on it is its own. One rule, Core's `WidgetLock` (`IsIcon`, `Holds`), never a setting, a menu line or a
  flag. An icon pressed and dragged moves (with the selection it is in, [S-11879]) on the first press ([S-13060]), snapped,
  the local grid round where it lands (`LocalGrid`: a faint rectangle fading out of the box, [S-11886]) with the moving
  icons' and nearby cards' corner marks ([S-11881]); edit mode never turns on by a drag; a move may land over any widget (no keep-apart rule, [S-11959]
  retired). Edit mode is entered and left by one menu line, **Edit mode**, its pencil on and off, never a check ([S-65], [S-23970]). Desktop icons are widgets for placement (`DesktopGrid`: whole cells, arrivals in reading order);
  an icon's move becomes the shell's drag only off the desktop or over a drop target (`DesktopDragOut`); on the desktop the
  icons themselves move and nothing is under the pointer ([S-16460]); the shell's drag it becomes carries the held icon alone
  however many move, never a stack or a count ([S-13046]..[S-13048], `DragGhost.OfMove`). Several icons land in a fence
  together or not at all, by where the held icon drops (`DesktopFences.Land`'s `held`, [S-16461]..[S-16463]). One
  selection, of icons alone (`DesktopSelection` + `DesktopPicks`), one lasso; `--render drag` draws them. A
  selected icon shows its highlight alone; its corners only in edit mode and a move ([S-11889]). Ctrl+Z / Ctrl+Y
  on the desktop step the one history; a desktop delete's step puts its items back from the Recycle Bin
  (`DesktopDeleteStep`, an `IUndoEffect` the undo log carries both ways, [S-5597]), and a paste, a drop from outside,
  New ›, Ctrl+Shift+N, Paste shortcut and a rename are steps too (`DesktopFileStep`, `DesktopFileUndo`, recorded when a
  read of the desktop sees what the command's landing named, [S-13102]; the background menu's "Undo …" line, [S-13103]).
  Explorer's own undo is out of reach (its process): never claim it, carry the step. Parity with Windows' desktop is the
  bar (owner, 2026-11-19: "without noticing a difference to normal windows"): SPEC PARITY lists what is left and why.
- **Fences** (SPEC FENCES, [S-13000]..[S-13014], [S-13040]..[S-13044]; the module `src/Widgets/Themia.Widget.Fence`,
  [S-10900]..[S-10920]; owner, 2026-11-19: "the fence should basically just be a helper to align the icon on the
  underlying engine without this transition in between"): a fence is a widget whose config holds real desktop items by key
  (`IHoldsDesktopItems`), a **region of the desktop's grid**: its title bar is grid rows, its body whole icon boxes of its **own**
  item size and style, never the desktop's icon size or layout ([S-19950], WR-123; its icons wear them, `DesktopLook.Of`; in a List each is a row as wide as the fence, in a Horizontal list
  one line, [S-19957], [S-19958]), and
  each item it holds is the desktop's own icon (its item widget on that view) laid on a cell of the body by
  `DesktopFences.Lay` in every `Mutate` (`AppHost.LayFences`). It draws no item of its own (only a search's files and a
  picture's items, in the same cells, `FenceGrid.Layout`). An icon moved into, inside or out of a fence is the desktop's one
  move; where it lands is `DesktopFences.DropCell` for the free desktop and a fence alike, and `DesktopFences.Land` makes it
  the fence's or free on the drop. While it is held the fence shows what the drop would give (`DesktopFences.Preview`: the drop's own
  decision, read and never written, [S-20220], WR-154), the items that give way glide (`CardGlide`), and the held icon wears the look of
  what it is over ([S-20222], WR-155); no hand-off and no second drag. Never write a second layout, drop rule or drag for
  fence items. On its view its items are never free icons (`DesktopViews.Free` leaves them out; `Shown` = `Free` +
  `DesktopFences.Held`); auto arrange, Sort by and the settle lay the
  free icons only (`DesktopFences.FreeIcons`). Rolling up is the head base's, the same on every kind with a head ([S-20160]..[S-20164], `AppHost.Roll`;
  a rolled-up widget stands by `FenceCells.Standing`, its open box kept). What is the fence's (scroll by whole rows, remove, drops of files,
  paste, new folder) is asked of `IDesktopItems.Fences`, carried out by Core's `DesktopFences` through `Mutate`;
  `AppHost.PlaceInFence` puts items into one from elsewhere. Membership is the arrangement: the undo snapshot copies it
  (`WidgetShape.Held`). Removing a fence never deletes a file (its icons stay where it showed them). Made by a right-drag rectangle on empty
  desktop ("Create fence here"), "Create fence from selection" in the icon menu, or Add widget. Rules route new items
  (`FenceRules`; first matching fence of each view).
- **Item selection** (files: anything selected like desktop icons) through the SDK's one rule set
  `ItemSelection` (+ `SelectionBand`) and one look `SelectionChrome` ([S-6620]..[S-6629]); never a selection of its own.
  A desktop icon is one kind, `desktopItem`, with two sources ([S-5600]): a desktop item (a key, the
  reconcile's) or an own icon (what the Shortcut widget was), which may stand for a **live thing** (`DeskThing`: a drive,
  a Bluetooth or battery device, a saved Wi-Fi network, a network adapter; [S-21760], [S-23220]; faces in the SDK's
  `DeskThings`, the picture a live tile in the icon's slot, [S-24020]..[S-24025]: one closed model `DeskTile` (level, graph, steps, lit, lines, leaf, sky, picture) laid by `DeskThingTile`, drawn by `ThingTile`, a change of figures alone in place, a number in the picture or in the label and never in both; another kind of thing is a row in `DeskThingRules` (SDK, pure) and one in the module's `ThingKind` with its `LiveThing`, and no switch anywhere else, [S-24060]; today drives, devices, networks, readings, quick settings, power actions, weather, stocks and rates, the calendar, mail, what is playing, [S-24064]..[S-24087]; never a kind of their own; no Wi-Fi call that makes Windows ask for the location). Both are in the host's one desktop selection
  ([S-5540], keys by `DesktopItemKeys.Of`), drawn in the SDK's one cell (`DesktopCell`, at the desktop's one
  icon size, [S-5593]: a preference the host puts in force, never an icon's own) with the highlight
  behind the whole cell in its own palette (`SelectionLook.DesktopIcon`); what a command does to a selection
  of both is the SDK's `DesktopCommands` ([S-5580]..[S-5587]). A view shows the desktop items placed on it; its one setting,
  **Place new desktop icons** (on by default, in its card on the Views page), says whether a new item is placed there or waits in the gallery's Not on tab
  (Core's `DesktopViews`, [S-5525]..[S-5529]; owner, 2026-12-25). A new view starts empty or from a prefilled one (`ViewTemplates`, data only, [S-22971]; its tile a picture of real cards, `ViewPictures`, [S-23465]). The kind states
  `WidgetTraits.StartsTransparent` to start on no card.
- **The selection's page** ([S-2340]..[S-2343]): selecting widgets adds their entry to the bar ("Clock",
  "2 × Clock", "3 widgets") and opens nothing; a click on the widget selected already opens its flyout, the next one closes it
  (`WidgetSelection.FlipsSettings`, [S-23590]; every click, however quick, [S-23753]), as the entry does: a header card (the kind's tile, the
  name, Cut / Copy / Remove), then three tabs ([S-2345], [S-19920], `SelectionPage.Tabs`, the one tab component
  `PageTabButton`; `SelectionTab.Settings` and `.Style` in code): **Content** (What it shows), **Layout** ("Background", Card or Transparent,
  first on every page, [S-20051], [S-20067]; then a list config's, `IListLayout`, dropdown "List type" where it offers two kinds or more, any other styled kind's looks as pictures;
  then the kind's lines, `ListLayoutLines` for a list, and the widget's own layout lines) and **Appearance**. Every option a widget has lives
  there; there is no widget settings page ([S-6536]): its module's `MenuLines(WidgetMenuLines, config)` adds
  `Lines` (Content) and `StyleLines` (Layout: what `config.Offers` says the look draws) as `SettingsLine`s, the
  settings pages' one row model (the pure SDK's `SettingsLines`; `ItemMenuEntry` is the context menus' alone): `Toggle`,
  `Choice`, `Steps` (an amount from an ordered row of numbers with a unit), `Slider` (a number with a range), `Number` (one
  without), `Date`, `Time`, `Moment`, `Duration`, `Text`, `Path`, `Colour`, `Fill`, `Submenu`, `Search`, `Command`, `Ask` (a `SettingsPrompt` carrying its
  `WidgetTextAsk`), `Confirm`, `Note`, `List` (its items dragged or Ctrl+Up/Down to reorder), `PickFolder`, a link row
  `AccountsLine` (a `SettingsLink`, to the accounts only, [S-3749]), separators between its groups, and marks the line the Set up button
  opens with `WidgetMenuLines.SetsUp` ([S-1862]); `PageRows` maps the one type into the page's row of its kind. An
  Ask or a Confirm is asked in place, in its own card ([S-2351]): never a page of its own. The desktop icon (an own icon's lines, `OwnIconMenu`) and Clock are the references; docs/WIDGET-KIT.md 15 is
  the guide. A setting several kinds hold (a place, accounts, a drive, a host, a span, a list's density) is an
  entry of the SDK's `SharedSettings` over a config contract, and its standard line is marked with
  `WidgetMenuLines.Shared` ([S-11750]..[S-11753]); a new kind that holds one implements the contract and
  uses (or marks) that line. **The page of several** ([S-11754], [S-11755], `SelectionPage.Of` in Core,
  `SelectionRows` in the app, `SharedRowLines` in Sdk.WinUI): For all of them (each shared setting once: the first holder's
  own line over a scratch copy, every write set on every holder, Mixed while they disagree) and Appearance,
  never a widget one by one ([S-11755]).
- **Text** goes through the `Str` layer (`Str.X.Text()`); a new key goes into `en.json` and its
  `$englishOnly` list. Dates and numbers through `LocaleFormat`.
- **A change a user sees adds its line** to `CHANGELOG.md` under Unreleased, in plain words ([S-20200]).
- **Out of scope by decision:** tray icon, always-on-top pin, pop-out windows, Lemon Squeezy, updater,
  telemetry. The old hub is gone. Distribution is the Microsoft Store (MSIX) only.
- Match the surrounding style: `sealed partial` views, file-scoped namespaces, `///` comments that say
  why. No AI attribution lines in commits or PRs. Do not create branches unless told to.

## Definition of done

1. `dotnet build` (Debug) is green with warnings as errors, and the tests pass at the tier below.
2. New behaviour has a test; a fixed bug has a regression test.
3. UI work: rendered through `--render editbar`, `--render widget` (and the other render commands) and looked at. Widget layout is
   checked at its min, natural and max on the showcase views (`--render showcase-views`) on the live desktop: a manual pass, say so.
   **Any change to a widget, the kit, widget layout or the gap check ends with the widget audit** (the saved workflow
   `.claude/workflows/widget-audit.js`, args `{repo, out, exe?, kinds?}`): every kind it audits × every owner rule in
   `docs/WIDGET-RULES.md` gets a verdict from a reviewer who did not build the change, failures are re-measured by a
   skeptic, and a critic lists exemptions the owner never granted. Not done until it returns `pass: true`; report its
   verdict, not "looked fine". The rules file is the owner's words only; a check script or SPEC entry that allows less is the bug.
4. **Check tiers** (owner, 2026-11-20: "you dont have to test everything everytime"; [S-14344]). The checks
   (`scripts/item-check.py`, `scripts/gap-check.py`, `scripts/size-check.py`, the audit; the stretch check went 2026-12-16 with the stretch:
   nothing is drawn on stretched cells, so WR-88 holds by construction, [S-19602]) share one cached render pass a build ([S-14341]: a second
   check on the same build draws nothing) and take `--changed [range]` (the default: the branch against winui, uncommitted
   files included), `--kinds a,b` or `--all`; each kind picked is printed with why (`scripts/changes.py`, [S-14342]).
   Always pass `--exe` (your own build) and `--artifacts`/`--artifacts-path` your own folder.
   - **While working:** `python scripts/test.py` (the tests the change touches); for widget work
     `python scripts/item-check.py --exe <exe>`, `python scripts/gap-check.py --exe <exe>` and
     `python scripts/size-check.py --exe <exe>` (the kinds it touches; `--kinds a` for one); the audit with its default kinds.
   - **Before an install or a merge:** `python scripts/test.py --all`, and the three checks with `--changed since-sweep`
     (every kind changed since this checkout's last full sweep; no sweep recorded: `--all`).
   - **A full sweep (`--all`)** only when shared layout code or the check rules change: `--changed` then picks every kind
     itself and says why (the card, the render path, the scripts, `docs/WIDGET-RULES.md`, the shared build); the audit
     with `kinds: 'all'`. A full sweep is recorded (`TestResults/last-full-sweep.txt`) for `since-sweep`.
5. Touched interop, focus, z-order, displays, autostart, Store or sign-in code that cannot run in CI:
   say exactly what still needs a manual pass (multi-monitor, mixed DPI, a live account, the
   packaged build). Never imply it was verified.
6. `SPEC.md` matches the behaviour.
