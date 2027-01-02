# Modules, the kit and services

What a widget or provider is made of. How the tags work: [SPEC.md](../../SPEC.md).

## Widget modules and the registry (MODULES)

Every widget is a module: an id, a descriptor and a view factory, found at build time (design:
`docs/WIDGET-KIT.md` section 4). Owning files: `Themia.Sdk/Modules/*`, `Themia.Sdk.WinUI/Modules/*`,
`Themia.Modules.Generator/*`, `Themia.App/Widgets/Modules/*`, `src/Widgets/Directory.Build.*`,
`src/Providers/Directory.Build.*`, `scripts/new-module.ps1`. Tests: `ModuleIdsTests`,
`ModuleRegistryGeneratorTests`, `WidgetRegistryTests`, `LocaleModuleTests`, and in
`tests/Themia.Modules.Tests` `ModuleConformanceTests`, `EveryKindTests`, `UnknownWidgetTests`.
Module sections live in `src/Widgets/*/SPEC.md` and `src/Providers/*/SPEC.md` ([S-6912]).

- **[S-6900]** A module id (widget, provider, feature, cadence) is camelCase: a lowercase ASCII
  letter, then ASCII letters and digits, at most 64 characters (`weatherNow`, `quickToggle`).
  A widget's id is its config's discriminator in `state.json`, so the files keep the shape they had
  before ids. An id is checked wherever one is made or read; a malformed one in a document is a
  corrupt value, never a new widget.
- **[S-6901]** The registry is generated at build time (`Themia.Modules.Generator`): every
  `[assembly: ThemiaWidget(id, typeof(M))]` and `[assembly: ThemiaProvider(id, typeof(M))]` in an
  assembly the app references becomes one `new M()` in `ModuleRegistry`, in id order; the app
  declaring one itself fails the build (THEMIAMOD005). No reflection and no run-time loading, so
  Native AOT keeps every module. A malformed id fails the build (THEMIAMOD001), so does an id declared twice (THEMIAMOD002), a type that is not
  a public, non-abstract module class with a public parameterless constructor (THEMIAMOD003), and a
  module project (`Themia.Widget.<Name>`, `Themia.Provider.<Name>`) declaring anything but the one
  module its name says, `<name>` in camelCase (THEMIAMOD004). A **family** project
  (`[assembly: ThemiaWidgetFamily]`; owner, 2026-11-19: widgets split into smaller pieces, "the amount of "widgets" in
  the library will explode") declares several widgets, each a kind of its own id sharing the project's code (the
  weather facts, a widget a fact, [S-13900]); it still declares no provider and no id another declares. Folding projects into a family moves code, never an id: the build's
  kind ids are pinned (`KindIdsTests`; the toggles, the power buttons and the screen-time widgets are families so).
- **[S-6902]** Each widget has one `WidgetDescriptor`, the pure half of its module: what the host
  knows of it without its UI. The host installs the registry into `ModuleCatalog` before it reads
  any widget (the app first thing in its constructor), once; a registry with a missing
  descriptor, an empty id, or an id or kind given twice is refused at that install, and so is a
  module whose descriptor's id is not the id its attribute declares. Every per-widget question the
  host asks is answered from the catalogue, not from a table of its own. Every widget is a module
  project ([S-6911]) that declares its descriptor on its module class; Core and the app declare no
  widget, no widget config and no widget page, and Core's tests run over a registry of none.
- **[S-20280]** A kind may be **experimental** (owner, 2026-12-22: "mark this as experimental. (should be shown in the gallery
  as experimental)"): its descriptor's trait `WidgetTraits.Experimental`. It says so in the gallery ([S-20281]), on its page
  ([S-20282]) and in the catalog (`--render catalog`, its traits), and differs in nothing else: it is added, stored and synced
  as every kind. The first is `fileQuery`.
- **[S-6903]** A state document is read and written with one set of options (`StateJson`): the
  host's own metadata, then each installed widget's source-generated resolver, and a contract
  modifier that adds every widget's config type to the `WidgetConfig` union with its id as the
  `kind` discriminator. No attribute or list in the host names a widget's config; the union holds
  exactly the registry's configs, and every widget's resolver uses the host's options (camelCase,
  indented, nulls left out), so a module's config is written as a built-in one is. A host with no
  widget installed reads and writes a state with none (the load drops every widget of an unknown
  kind first).
- **[S-6905]** What a widget's card offers is stated by its descriptor's `Traits`, in full (the member is required, so
  no widget takes another's by omission): `HasItems` ([S-6570], checked against what its view paints), `OneReadout`
  ([S-6737]) and `StartsTransparent` (a new one is on no card, its background Transparent,
  `WidgetInstance.DefaultBackground`: what is drawn as a desktop icon, the one kind `desktopItem` for both of its
  sources, [S-5600]; the user can still give it a card).
- **[S-6906]** What the host asks a widget's state is asked of its config, never by a switch over
  config types: whether it waits for setup and whether it runs while it waits (`ISetupRule`,
  [S-1860], [S-1881]), whether and where its content aligns (`IContentAligned`, [S-6581]), what the
  background sync keeps fresh for it (`IInterests`, [S-2608]; an SDK contract over the SDK's
  `InterestsBuilder`, one typed list per interest kind, `Of<T>()`, so a module's config adds its
  wants without the SDK naming the host's sources). A widget that reads an account (its
  descriptor names providers) has a setup rule and interests. Which quick setting or power action a toggle or
  power widget stands for is its config's (`QuickToggleConfig.Toggle`, `PowerButtonConfig.Action`;
  `QuickToggleRules`/`PowerActionRules` read them off the catalogue), and whether a place widget
  reads the weather feed and for how many days (`WeatherConfig.ReadsWeather`, `ForecastDays`).
- **[S-6907]** A widget places itself in the add menu ([S-3510]) through its descriptor (`Add`): the
  folder it is at home in, the run of rows it is in (a line parts two runs) and its place in the
  run, and its place among Popular's rows when it is one of them. The folders (the subjects under
  Browse and the families inside them, with their own places) are the host's and name no widget; a
  folder's row wears its first widget's icon, and a family named after its reading (Processor,
  Memory, Graphics, Network, Ping, Battery) takes its first widget's name as its title. No two widgets share a place, and none is at home in
  Popular, Browse or More. A folder no widget of the build is at home in (every one of its modules
  absent from the build) is not in the tree, as a folder left with none is not in the menu ([S-3511]).
- **[S-6909]** Strings per module: a project that sets `ThemiaStringsEnum` (`ClockStr`, a
  name ending in `Str`, else THEMIALOC010) gets its own enum, tables and `Text()`/`Format()`/
  `Plural()`/`Local()` extensions from its own `Localization/Locales`, in its own namespace, under the
  same file rules as the host's ([S-1101], [S-1111]); the SDK sets none and gets `Str`. Every table,
  the host's included, looks up through one `StringTable` ([S-1104]: the language, else English
  noted once, else the key). A descriptor hands the host its texts as `LocalText` (a table and an
  id, or a fixed brand name such as "Microsoft"), read in the current language each time.

- **[S-6910]** Providers are modules too (`IProviderModule`, `[assembly: ThemiaProvider(id, typeof(M))]`):
  each states its id, its name (`LocalText`), the features its accounts offer, how they sign in
  (`AccountAuth`), its place in ⚙ › Accounts › Add account and whether it is offered there
  ([S-3562]), and its own cadence row or none
  (its accounts follow the host's Accounts row, [S-3780]). The host installs them into
  `ProviderCatalog` with the widgets, checking each id against its attribute; every question about a
  provider is answered there. A widget's descriptor names the providers whose accounts it reads by id
  (`Providers`), each a registered provider; their ids are what search matches ([S-943]). The five account providers of today are declared in Core
  (`HostProviders`) until their sign-in runs on descriptors (docs/WIDGET-KIT.md section 11.2, step 11).
  `accounts.json` keeps its shape: `AccountsFixtureTests` loads a file of every provider, generated
  with the build from before provider ids, without a repair and writes it back byte for byte.

- **[S-6911]** A module is a project one folder under `src/Widgets` (`Themia.Widget.<Name>`, a WinUI
  library) or `src/Providers` (`Themia.Provider.<Name>`, plain `net10.0`), and adding the folder is
  the whole registration: the app and the module test host reference `..\Widgets\*\*.csproj` and
  `..\Providers\*\*.csproj`, the registry generator finds its declaration. The folder's
  `Directory.Build.props`/`.targets` give every module its framework, the SDK reference
  (`Themia.Sdk.WinUI` for a widget, `Themia.Sdk` for a provider), its strings generator
  (`<Name>Str`, [S-6909]), and keep its `Tests/` out of its build (they compile into
  `tests/Themia.Modules.Tests`), its `Preview/` and `Fixtures/` in Debug only; its csproj is
  `<Project Sdk="Microsoft.NET.Sdk" />` plus the providers it reads. A module builds on the SDK and
  providers only, never on Core, the app or another widget; code two widgets share goes into the
  SDK. The module test host checks every module the registry holds (`ModuleConformanceTests`): its
  folder is its id (a family's folder is its kinds', [S-6901]), its name and description are its own table's and said in English, its strings
  are whole in every language or `$englishOnly` with matching placeholders, its default config
  round-trips through the state under its id with the host's options, it references nothing it may
  not, and its `Traits.HasItems` matches whether its view paints items ([S-6570]). The host
  installs into it every widget of the build (Core's descriptors and the modules'), so the state
  fixture of every kind ([S-44]) and the unknown-id rules ([S-6908]) are tested there.
- **[S-6912]** Every module carries its own `SPEC.md`: its section, the tags only it defines and
  what needs a manual pass. The root `SPEC.md` keeps the host's sections and points at a moved one.
  A tag is defined once across all the SPEC files, and a module's tests name only its own tags.
  `scripts/new-module.ps1` scaffolds a module folder with all of the above.
- **[S-6913]** A widget's view asks the host for what it needs through the `IWidgetHost` its
  module's `CreateView` is handed, never through the host's statics: the shared ticker and the UI
  thread's dispatcher, the one launcher (`IShellLauncher`: every target classified on the literal
  string, each link kind on its own allow list, never a command line, [S-24970] but for a program of the user's own; a file starts in its own folder, as from
  Explorer, `LaunchTargets.StartFolder`, issue 206), whether its card is a
  preview ([S-1251]), ⚙ › Accounts (false where there is none, a debug render), and the
  host's services a widget reads: the Recycle Bin (`IRecycleBin`: the one answer how full it is and
  Windows' own empty, [S-4863]) and what runs a power action (`IPowerBackend`: the machine's calls,
  inert on a preview, [S-1243], [S-1251]) and the quick settings (`IQuickToggles`: one
  shared `IToggleSource` per toggle, [S-3907]) and the web answers the background sync keeps
  fresh ([S-2663]: `IWeatherAnswers` for the conditions, forecast, air and rain, `IQuoteAnswers` for
  the quotes, `IRateAnswers` for the ECB table, `IFeedAnswers` for the Rss widgets' feeds ([S-2661]); each a `Fetched<T>` per want, the key it is synced
  under, `Show`/Refresh and `Updated(key)`; where the sync is not running, a debug render, what the
  shared caches hold), and the system widgets' sources: the system figures (`ISystemFeeds`: the one
  hub's `Watch` over a typed `SourceId<T>` and `WatchSeries`, null before the host has started it,
  [S-2500]), the drives (`IDrives`: the one walk, [S-4655]), the output devices (`IAudioOutputs`: the
  one Core Audio worker's subscriptions, levels, mutes and default-output switch, [S-1220]), every
  display's brightness (`IBrightness`, [S-4441]), Windows' media session (`IMediaSessions`) and what the
  speakers play (`IAudioCapture`: the one loopback capture, [S-3203]); and the local stores: the
  clipboard history (`IClipboardHistory`, null where none is kept, with `CopyText` for putting text on
  the clipboard, [S-1458]), every alarm widget's alarm (`IAlarms`, [S-4623]), the one focus session
  (`IFocusSession`, do not disturb held host-side, [S-4421]), Windows' notification list
  (`INotifications`, [S-4408]), the notes (`INotes`, [S-1348]), the habit lists (`IHabitLists`,
  [S-1420]), the screen-time history (`IScreenTimeSource`, [S-458]) and the gallery's sources and
  decodes (`IGalleries`, [S-3410]), each the host's one, its files and their validation host code; and
  the file shell: a file's icon, thumbnail, type and count (`IFileIcons`, [S-1324]), files on the real
  clipboard (`IFileClipboard`, [S-1329]), a folder's listing, watch, repository, New file types and a
  ZIP (`IFolders`, [S-1321], [S-1333]), the shell's own operations with its dialogs and undo, delete
  always recycling, and a drag out (`IShellFileOps`, [S-1330]), File Explorer's own menus and Open with
  (`IExplorerMenus`, [S-6416]), Recent Items (`IRecentItems`, [S-4841]), the app-layout editor and
  launch (`IAppLayouts`, [S-1411]; the editor finds an item through `IHoldsAppLayouts` on a config),
  camera connections (`IVideoStreams`, [S-471]), the installed apps (`IInstalledApps`, [S-24893]) and a site's
  icon (`IFavicons`, [S-1304]); a drag's shell items are `IWidgetDrag.ReadShellItems`. A module's
  menu lines have no card: their host lists are seams installed at start (`DriveList`, `AudioDevices`,
  `GpuAdapters`), and `SettingsHost` holds the stores a menu edits (the notes, the habit lists, the
  screen-time history), the launcher, the owner window of a menu's file picker and the app-layout
  editor (`AppLayouts`); so are a process's
  executable and name (`ProcessPaths`) and a row's shell icon (`AppIconSource`). The host makes one per card, every member shared by all of them. What a widget shares with the host's
  own UI is in `Themia.Sdk.WinUI` too: `ColorChoice`, the item menu (`ItemMenu`), `Notices`, a drop target's contract
  (`IWidgetDropTarget` over `IWidgetDrag`); the parts that need Win32 (the eyedropper, a file's
  shell icon, the OLE drag) stay host code behind a seam the host installs at start, as do the
  place lookup and the Stocks settings' symbol search (`SymbolLookup`, [S-1307]).

### One kind, several widgets: presets (PRESETS)

The owner, 2026-11-23: *"you should be able to select what they toggle, this means that they should actually be merged into
one widget and not be multiple ones. in the gallery and everywhere else they should still appear as if they were multiple
widgets though. but in the backend it is the same one."* One mechanism, for any kind: `WidgetPreset` and `WidgetPick`
(`Themia.Sdk/Modules/WidgetPreset.cs`). Tests `WidgetPresetTests` (made-up kinds), the quick setting's own (a real one).

- **[S-24893]** **The installed apps** (`IInstalledApps`, `InstalledApps`): what the Start menu holds, the shortcuts of this user and of all users with one name once, and the Store's apps from Windows' Apps folder, which have no
  file (`shell:AppsFolder\…`, `PackagedApps.InAppsFolder`). Read once off the UI thread and shared; read again when a Start menu folder or a package changes, and never on a timer. An
  item that starts nothing (a web link, a help file, an uninstaller) is none. A Store app has no file to drag, copy or point a shortcut at. `--check installed-apps <out.txt>` reads this PC's and checks them.
- **[S-16680]** **A kind may be offered as presets.** A descriptor's `Presets` (empty: the kind is offered as itself) are
  entries that each stand as a widget of its own: a key (the same in every language), a name, a caption, a glyph, search
  words, a place on the add page (`AddPlacement`, as a kind's), what it sets on a new config (`Apply`) and which configs it
  is (`Holds`). What is offered is a **pick** (`WidgetPick`: a kind, or a kind and one of its presets; `Descriptor.Picks`,
  `ModuleCatalog.Picks`), and every word, glyph, sizing and new config the offer shows or makes is read from the pick, so no
  caller tells a kind and a preset apart.
- **[S-16681]** **The add page lists one tile per preset.** The tree (`AddTree`) has a leaf per preset where the kind would
  have one (`AddLeaf.Preset`), each in its own place, popular on its own; the page's homes, tiles and counts follow
  (`AddHome.Preset`, `AddWidgetTile.Preset`, key `kind:<kind>/<preset>`); the kind itself has no tile.
- **[S-16682]** **Data names a preset as `kind/preset`.** A ready-made group's widget, a first-run seed and a scene's recipe
  part name a pick by its key (`quickToggle/wifi`; `WidgetPick.TryParse`, `.Split`); a name this build does not have (a kind,
  or a preset its kind does not have) leaves the group out of the menu and the seed out, logged, as a missing kind does.
- **[S-16683]** **Placing a preset makes its kind with the preset applied.** The placement session's new widget
  (`PlacementPayload.ForNew(pick)`, `NewPick`), a picture's, the gallery's card, a group's and a seed's
  widget are `WidgetInstance.Create(pick)`: the kind's default config with `Apply` over it; its sizing is that config's
  (`SizeFit.Of(pick)`).
- **[S-16684]** **A placed preset is named as itself.** A widget's pick is the first preset of its kind that holds its config
  (`WidgetPick.Of`): the placing hint and the ghost say "Wi-Fi", the selection's entry "Wi-Fi" or "2 × Wi-Fi", and a
  Wi-Fi and a Bluetooth selected together "2 widgets" (`QuickSetOffer.CommonPick`; `CommonKind` is null when the presets
  differ); the selection's page heads it with the preset's glyph, name and caption.
- **[S-16685]** **The gallery shows one piece per preset.** Its pieces carry the preset (`GalleryPiece.Preset`, `.Pick`): its
  card, its sizes, its words' card and its styles in focus are the preset's.
- **[S-16686]** **The search finds a preset as the widget it stands for**, on its own name, caption and search words (and its
  subject's), never on the kind's: "wifi" finds Wi-Fi alone (`AddSearch.Doc(pick, path)`); a group is found on the names of
  the presets it places.
- **[S-16687]** **The registry refuses a bad preset key**: one that is not an id-shaped word, or given twice by one kind
  (`ModuleCatalog.Check`).

## The widget kit (KIT)

The shared parts a list widget is built from, and the rules they keep (design and recipe:
`docs/WIDGET-KIT.md`). Pure parts in `src/Themia.Sdk/Kit/` (namespace `Themia.Sdk.Kit`), tested in
`tests/Themia.Core.Tests/KitTests.cs`. The kit knows no service: a source hands it items and outcomes.

- **[S-7000]** `KitItem`: one row's data (id, title, subtitle, preview, lead, when, tone, emphasis,
  badges, link, group), plain text only. `KitLead` (none, icon, initials, the site's own icon, a
  status dot), `KitBadge`, `KitTone` (neutral, accent, success, caution, critical; brushes in the
  App), `KitGroup`, `KitSummary`, and `KitIcon`, the closed set of glyphs an item or action names.
- **[S-7001]** `KitWhen` is an instant or a day, never both: a due day does not move with the zone.
- **[S-7002]** Every item passes `KitItems.Clean` on its way to a list: no id, dropped; an id seen
  before, dropped (the first wins); strings cut to `KitBounds` (never through a character); a link
  kept only when it is an absolute web address without a user name or password (http or https for a
  feed's links; https on the source's own hosts when it names them), else the row stays and opens
  nothing; a summary's fraction clamped to 0..1, dropped when it is not a number.
- **[S-7003]** `KitText`: a count as 999, 1.2k, 12k, 3.4M in the language's digits, never rounded up;
  an item's time per the spec (`KitTime`): an age ([S-1302]: the shared freshness for a week, then
  the date), a clock time or a date; a day is written as its date.
- **[S-7010]** `KitAction`: what an item offers, a closed set (`KitActionKind`: Open, OpenTo,
  CopyLink, CopyText, Toggle, Rename, Delete, Change). None changes how a widget looks ([S-1746])
  and none writes to a service: a change the user wants made is an OpenTo to the service's page.
- **[S-7011]** `KitMenu.Lines`: one order for every kit item menu: Open, a check, the web
  pages and the changes in the spec's order, then the copies ([S-23691]). One Open, check, Rename and Delete per item; no
  Refresh, which is the widget's and put in the bar by the menu's builder ([S-23693]).
  A line whose kind lacks what it needs (an Open without an address, a copy without text) is shown
  disabled. The first copy, Rename and Delete are the bar's ([S-1740]). A line whose
  key the list takes shows it ([S-1753]): Enter on Open, Ctrl+C on the first copy, F2, Delete. The
  primary action (double-click, Enter) is the item's Open when it can run; an item with no Open at all
  opens for editing, its Rename (a task, [S-616]). A toggle whose label says what it does ("Mark as
  done") is a plain line, not a check.
- **[S-20939]** A kit list lends a row's menu to an element that stands for the row (`KitList.Lend`, `KitList.OpenMenu`): the row's
  own entries by the one builder, off again when disposed; an item that is not there lends nothing. `--check lent-menu`.
- **[S-7013]** A kit service is read-only; the host's account widgets (mail, tasks) keep the writes
  their own sources make: `Change` (mark read, archive, move to junk: several per item, in the item's
  group after the web pages, carried out by the view's handler by id), Toggle, Rename and Delete. An
  Open or OpenTo with an id and no address is opened by the view itself (mail opens where the user
  reads it, a reply in the user's mail program); with neither it is shown disabled.
- **[S-7012]** `KitIcons`: one map from every `KitIcon` and action kind to its glyph. Open is the
  open glyph, as every widget's Open line (fixed: a feed's Open drew Explorer's "Show more options"
  picture, its glyph being the code point that art is matched to, [S-1754]).
- **[S-7020]** `KitKeys.Decide`: one key map for every kit list over `ListKeys`, in reading order
  (Left and Right step like Up and Down, across columns): with nothing focused a movement key lands
  on the first item, End on the last ([S-812]); Page Up/Down jump ten; Enter opens, Space toggles,
  Ctrl+C runs the first copy, F2 renames, Delete deletes, the Menu key opens the menu, Escape lets go
  ([S-813]); Alt+Shift+Up / Down move the focused item a place, never past an end ([S-3802]).
- **[S-7030]** `KitSpec`: a kit widget's shape (the optional fields it offers, `KitShow`: lead, subtitle, preview, when; its
  time; how its items stand in columns; its untitled and empty sentences).
- **[S-2280]** An item in no group (`KitItem.Group` null) has no heading over it: its rows start at the list's top.
- **[S-7037]** The `Check` look (Tasks' ladder, [S-780]..[S-784], as the kit's, `KitChecks`): a Row
  block per item, its lead the item's check (`KitLead.Check`: a 16 ring of stroke 2, secondary or
  the item's tone on a late one; the accent's filled circle with the tick when done; a click on it
  toggles the item, drawn at once, then the widget's write); the title as the name, BodyStrong when
  emphasised and open, struck through and tertiary when done; the due as the value (`KitDue`, the
  source's words, in the item's tone while open): only urgent on a Compact-wide tile, none on a
  Compact × Compact one, long from Expanded × Expanded; the subtitle (a list's name) on a second
  line from regular both ways, never with the compact style (`KitChoices.OneLine`). Rows of one
  height in one or two columns (two on a Huge-wide tile when one would not hold them), filled column
  by column, whole lines only, never ending on a heading; the bottom lines fade while there is more
  below ([S-1281]); the done group under its heading (one row of 28, BodyStrong secondary) from
  Expanded height. The keyboard's ring is the Row block's.
- **[S-7038]** The check look's editing: a row renamed in place (the title's column becomes a box with
  the whole title; Enter or leaving it commits, Escape cancels, Tab commits and opens the next row's
  box, none past the last; Shift+Tab commits and closes); the add row under the list ([S-3850], the
  spec's words; Enter adds and stays open for the next item); a row dragged past 5px is lifted, the
  rows it passes in its group make way, the drop raises the new order once; Alt+Shift+Up / Down move
  the focused row within its group. While a row is lifted or a row's box is open no show redraws
  under it (the held show is drawn when they let go); a box whose item has gone goes with it. The
  widget carries every change out (`Renamed`, `Added`, `Reordered`) and asks its surface for the
  keyboard while a box is open (`TextInput`, [S-808]).
- **[S-7040]** `KitScreens.Decide`: the one state machine. A widget that reads accounts: none at all
  is the card's Set up; its accounts all gone, all needing a sign-in, or all refused, each its
  sentence with the Accounts link. Then items held: the list, one header line per failed source
  ("World News: HTTP 404 Not Found"); a source not answered yet: loading; every source answering
  with nothing: the spec's empty sentence (a filter on: its no-match one); else every failed
  source's line in the sources' order, as one sentence: the one source's line, or with several
  "World News and 2 more could not be loaded", every line in its details (the first row's tooltip, [S-16959]).
  A source's line uses its own words when it has them, else the shared sentence ([S-62]).
- **[S-7041]** The accounts a kit widget reads: every account offering its need when it names none,
  else the named ones still signed in.
- **[S-7063]** `KitMenuLines`: a kit widget's standard lines on its properties menu ([S-3719];
  user request 2026-10-19: they were `KitRows`, a settings page's rows), built only from the menu's
  vocabulary: a count (`Count`, a number, [S-3726]); its optional fields
  are its parts' cards ([S-19003]), the kit's `KitShow` derived from them; a free input is the menu's ask or list, checked by the widget's own validator
  as it is typed ([S-3721], [S-3729]). The accounts it reads are the one Accounts block's ([S-20030]).
- **[S-20030]** **One way to choose the accounts a widget shows** (WR-125; owner, 2026-12-22: "to select from which accounts
  to show what you should do that similarly everywhere. mail, contacts, tasks, etc."): `AccountMenuLines.Block` builds the
  **Accounts** block of every account widget (Mail, Contacts, the calendars, the meetings, Tasks), the first thing on its
  first tab, the same title, glyph, words and switches whatever the category: **All accounts** ("Also accounts you add
  later"), a divider, a switch per signed-in account that feeds the category, its provider under its name (or its problem
  in its words), a divider, **Manage accounts** ([S-3745]). A widget gives it its category, its accounts, its choice and
  what stands under an account; it writes no account switch and no account sentence of its own. Guard
  `KitConformanceTests.S7063_`; tests `AccountMenuLinesTests`.
- **[S-20031]** The choice (`AccountChoice`): every account, those added later too, or the ones named, stored as their ids in
  the accounts' order (none stored is every account, [S-3566]). All accounts off names the accounts there are now, so
  nothing disappears; an account off under All accounts names the others; the last one off is every account again, never an
  empty widget; a switch whose flip would change nothing (the only account there is, under All accounts) is greyed.
- **[S-20032]** No account signed in for the category: the block is one row, **Accounts**, "No account signed in for Mail"
  under it, which opens ⚙ › Accounts (`SettingsLink.Caption`).
- **[S-20033]** An account whose provider offers the category and that has it switched off ([S-3563]) stands greyed among the
  others, off, "Switched off for Mail" under it (`SettingsHost.AccountsSwitchedOff`); one that is named stays named.
  A named account that is signed out is one note ("An account chosen here is signed out") and goes with the next change.
- **[S-20034]** A widget with a source of its own beside the accounts (the tasks' lists on this PC) gives it as the block's
  last switch (`AccountOwnSource`), after a divider: beside the accounts, or alone, which is All accounts switched off
  while it is on. With nobody signed in it is still there, over the row that says so.
- **[S-20035]** Shut, the block says what is shown: "All accounts", the one account's name, "2 of 3 accounts", "Work and This
  PC", "This PC"; where nothing is, "Switched off", "Signed out" or "No account signed in for Mail".
- **[S-20036]** Where a widget reading several places writes to is one line right under the block
  (`AccountMenuLines.WriteTarget`: Tasks' **Add to**), a choice, only while at least two could take it.
- **[S-20037]** What an account holds (its calendars with their colours, [S-567]; its task lists) stands under its switch, a
  step in (`SettingsLine.Inset`), while the account is chosen and works: a line per kind ("Calendars", "Lists") saying the
  one shown or "2 of 5", opening on a switch each; what is still read says so ([S-3746]).
- **[S-20373]** **Nothing to choose from no account** (WR-136): while no signed-in account that offers the category is chosen
  (`AccountMenuLines.Feeds`), the Content lines that pick among what accounts bring are not there: Email's Folder, a Contact's
  Person, a Meeting's Which meeting. The look (Layout,
  what an item shows) stays. Tests `EmailMenuTests.S7512_S20373_`,
  `ContactsMenuTests.S20385_S20373_`, `MeetingTests.S16960_with_no_account_`.
- **[S-7042]** `KitFreshness`, the one stale rule's words: one line per source and problem, folded,
  stamped with the oldest copy among them ("Work: No network · updated Mon 10:42", [S-2664]); the
  Refresh line with the age of the oldest copy on screen ("Refresh · updated 4 min ago").
- **[S-23823]** **The warning waits for a real failure** (owner, 2026-12-25: the "!" stood on the weather "immediately"). It showed after any
  one failed attempt, over a copy a minute old too, and stayed until the next try, the weather's a whole half hour later; a PC just started,
  woken or moved to another network asks before the network answers. Now an attempt the network did not answer (offline, unreachable, timed
  out) is made again after 30 s, then doubling, never past the usual back-off (`Backoff.Delay`), and the first is said nowhere
  (`SyncSchedule.Passing`: a copy stands as it is, with nothing held it is still loading, but no network at all is said). A failure is told over a
  copy only once the copy is old: for the web's answers three of their intervals, at least five minutes (`FetchState.IsStale`, `ShownAnswer`), for the
  lists 15 minutes (`KitFreshness.Allowance`). What only the user can mend (a sign-in, a refusal) is told at once. Tests
  `ShownAnswerTests.S23823_`, `FetchStateTests.S23823_`.
- **[S-7039]** `KitStatePanel` holds the message base ([S-18670]) in the list's place: the kit screen's state, its tone by the
  one rule ([S-18672], `MessageRules.Of(KitScreen)`): no account, an account gone, a sign-in again or access refused the set-up
  tone with Accounts; a failed load with nothing held the problem tone with its way out (the grant page, the source's own fix,
  else Retry, the source's Refresh: `KitStatePanel.Retry`); loading, empty and no match quiet. Items held with a source that
  failed are the list with the corner glyph (`KitStatus`, `KitFreshness`, WR-54). Before 2026-12-10 the list's rows stood as
  placeholders with the state inside the first ([S-16959], WR-41).
- **[S-7062]** One launcher: a kit item's address opens through the host's one launcher
  (`IWidgetHost.Launcher`, which classifies it again on the literal string it hands the shell), never
  a process of the widget's own; a preview opens nothing. Nothing in the source starts a process but
  the launcher and a short list of host files with their reasons (`KitConformanceTests`).
- The kit's conformance checks over source (`KitConformanceTests`), each from an explicit list of
  today's offenders that may only shrink:
  - **[S-7066]** The kit's parts name no colour at all.
  - **[S-7067]** No view sets a literal font size or family beyond today's four. Code in a text takes the family's one face of fixed
    columns (`FamilyType.CodeFont`, `Family.CodeFont`: Consolas, which every Windows has).
  - **[S-7068]** No view or kit part shows a literal sentence (an example web address in a
    placeholder and a preview's sample data aside; none today).
  - **[S-7069]** A kit widget's view (its config an `IKitConfig` or a kit list's rows, `IKitRows`) builds no list
    plumbing of its own, and only the kit's list turns actions into menu entries; today's two offenders (the contacts'
    own list, the task list picker's menu) are named with their reasons.
  - **[S-7070]** Every fixture parses and holds no token's shape, bearer header or address outside
    the reserved example names.
  - **[S-7071]** The kit's shared code names no service, provider, service header or error code;
    outside the provider projects nothing names a kit service or reads a service's own header beyond
    today's two (the rate-limit rules' `X-RateLimit-*`, the calendar's iCalendar `X-` properties).
- **[S-7072]** A row's value may be a reading instead of a time (`KitItem.Value`: a battery's
  level, "45%"), drawn where the time would be, in the item's tone (the Critical role for a low
  battery), cut to 24 characters, an empty one none; the ticker never rewrites it. `KitIcon` names
  a peripheral by kind for a row's lead (headphones, mouse, keyboard, phone, controller, pen, watch,
  any other device).
- **[S-7074]** **One list** (owner, 2026-11-21, audit phase 8: "the widgets have too much variance in themselves. they should
  reuse more of the same components."). A list widget's items are the item base's, drawn by its one `ItemList` through `ItemKit`
  ([S-16958]). A **check list** alone (Tasks, the habit tracker), whose rows are ticked, renamed, dragged and added to in place,
  stands in `KitList`: it lays the rows of the plan (`KitChecks.Plan`), wraps each in the item that takes the pointer, the menu,
  the keys and the focus ring, and puts the add row under them. A look (`IKitLook`) draws one row: `KitCheckLook`, the item
  base's row led by the check, or the habit tracker's own with its days at the end. The viewport never ends in a heading.
- **[S-7075]** One open gesture: a click or Enter runs an item's primary action in every list on the item base (a mail or a
  headline opened, a clipboard entry copied back, [S-1444]); in a check list a click focuses the row and a double-click or Enter
  runs it, for its first click is the tick's or a drag's. The primary action of an item with neither an Open nor a Rename is its
  first copy. The card makes a widget inert in edit mode ([S-1751]); a list checks no edit mode of its own.
- **[S-7076]** A state only the widget's own source knows is said in the kit's one state, as the message ([S-18670]) (`KitRead.Stated`,
  `KitStated`): an address its rules refuse, access Windows has not given, a radio that is off, a history whose
  listener never started; a problem (the warning) or a plain state (the widget's glyph), with its one way out where it
  has one (`KitFix`: "Allow", "Open settings", "Try again").
- **[S-7077]** **One office feed** (`OfficeFeed<T>`, `OfficeScreens`, pure, `OfficeFeedTests`): the calendar, the week
  planner, the contacts and the meetings (Next meeting, After this) load through one feed: one load at a time (one asked
  for meanwhile runs after it, forced if any ask was), what the last said as the kit's screen (`KitScreen`: loading, the
  card's Set up for no account, the accounts gone with the Accounts link, the worst problem of a load that brought
  nothing, one only the user can mend before any other, with the Accounts link where only they can; a load that threw
  its own sentence), the data of the last load that had any, and the one stale rule's outcomes (`KitOutcome`, by the
  account's label, stamped, [S-7042]) for the status's problem glyph and the Refresh line's age. No office widget keeps
  a screen enum, a worst-problem rule or a refresh flight of its own; Tasks says its states as the kit's screens too.
- **[S-7050]** `IKitConfig`: a kit widget's config states what it needs (a feature, or none for a
  web source), whether it is configured, the accounts it reads and the fields the user has on; its
  setup rule follows ([S-1860], [S-1861]): it waits while it has nothing to read, or while no
  signed-in account offers what it needs.

## Account services (SERVICES)

How a provider's accounts sign in, how their lists are paged and their throttles waited out, and the vocabulary every
account and service failure is said in. Pure parts in `src/Themia.Sdk/Services/` (namespace `Themia.Sdk.Services`),
tested in `SignInDataTests`, `AccountPagingTests`, `AccountOAuthTests` and `AccountHttpRulesTests`; the account service
in `src/Themia.App/Services/Accounts/`.

- **[S-9900]** One failure vocabulary: `FetchStatus` names what went wrong, and an account's failure
  reaches it without being folded away. A sign-in only the user can renew (a 401 after the one
  renewal, a revoked grant) is `SignInRequired`, a refusal that is not a throttle `Forbidden`, a
  missing item `NotFound`, each with its own sentence in every language; an account that is gone
  is "not set up"; a server failure and a body that did not parse are "unexpected". None of the
  three is retried on the cadence: they wait the back-off's ceiling ([S-2609]) until the user acts
  or a Refresh asks. A sign-in problem never removes the account ([S-530]).
- **[S-9901]** A throttle's own retry time is kept: an account failure carrying `RetryAt` (the
  provider's `Retry-After` or rate-limit reset, `RateLimitRules`) holds its schedule until then, never shorter
  than the back-off, and the user's Refresh does not jump it ([S-2609]).
- **[S-9906]** Paging is one loop (`ServicePager`) for every account list and change round: Graph's next address, Google's
  page token. It stops at the items wanted, at the most pages, on an empty page (a change round reads past one), on the
  service's own end, and on a token or address seen before (a loop is a bad response, never an endless fetch). A next
  address is followed only on the page's own https origin, without user info: the token goes with it.
- **[S-9910]** How a provider's accounts sign in is data the provider gives (`IProviderModule.SignIn`, an
  `OAuthPkceLoopback`): the browser flow with PKCE and a loopback, one host path for every provider. Scopes are joined
  by a space or a comma as the provider wants. A provider the host adds through a password form (IMAP, CalDAV, CardDAV)
  has none.
- **[S-9913]** A loopback redirect is written as its rule says (`localhost` or `127.0.0.1`, the path,
  the port): any free port where the provider ignores the port of a registered loopback redirect,
  else the listed ports tried in order.
- **[S-9914]** A provider's refresh tokens are stable or rotate; a rotating one is written before the
  new access token is used, inside the one refresh ([S-530]), and the old one is never sent again
  past the provider's reuse grace: when the write fails, the new pair is kept in memory and is what
  the next refresh sends (the failure is logged).
- **[S-9916]** Who signed in, for a provider whose identity is one GET with the new token, is data
  (`IdentityEndpoint`): the address, the id field, the fields that may hold the address (the first
  one given, else the id), the name, and the id's prefix, so an account signed in again keeps its id
  ([S-505]).
- **[S-9917]** Client secrets a provider insists on are build environment, never source: one
  variable, `THEMIA_CLIENT_SECRETS` (`google=...`), keyed by the provider's `BuildSecret`,
  parsed by one rule (`ClientSecretRules`: a key is a module id, a secret 8 to 256 letters, digits,
  `_ - .`; any broken entry fails the whole value, a key given twice too). The log names the keys a
  build holds, never a value.
- **[S-9920]** A throttle is a 429, or a 403 or 503 that names a time to come back (`RateLimitRules.PlainThrottle`). The
  wait is `Retry-After` (seconds or a date), else a minute, never past two hours.
- **[S-9930]** Every registered provider is checked (`DescriptorConformanceTests`): its sign-in names https addresses (no
  user info) and a client, a loopback's fixed ports are user ports, it asks the build for a secret exactly when its
  sign-in needs one, under a key the one rule accepts, and no two providers share a cadence row or a secret key.
- **[S-9932]** The account syncs are one machine: one engine ([S-2691]: mail folders, calendars, birthdays, calendar
  lists, address books, task accounts and web answers are its entries), one write drain ([S-2692]), one send
  ([S-2694]), one pager ([S-9906]) and one failure vocabulary: the calendar and contacts widgets read
  `Synced<T>.Status`, a `FetchStatus` (an account signed out is `NotConfigured`), and `OfficeProblems` says it per
  subject; there is no second set of names.

## Widget styles (STYLES)

A different look of the same widget with the same data and the same settings, chosen next to the widget on the
properties panel ([S-6007], its one place, [S-6536]). Owning files: `Themia.Core/Widgets/WidgetStyles.cs` (the
registry), each styled kind's config (its style enum), `Themia.App/Shell/Pages/SelectionRows.cs`. Tests:
`WidgetStylesTests`; the online widgets' styles in `OnlineStylesTests`.

- **[S-6000]** A kind's styles are one setting: where a kind already had a look option (the clock's
  face, a gallery's layout, a forecast's layout), that option **is** the style, never a second
  setting beside it. A style never adds or removes data, only how it is drawn.
- **[S-6001]** A styled kind's config implements `IStyled` over its own int-backed enum
  (`<Kind>Style`, property `Style`, the default the first value): `Styles` lists one
  `StyleOption(Value, Name, Label, Glyph)` per style in menu order, the name camelCase (its wire
  name), the label a `Str`, the glyph a Segoe Fluent Icons code point. `WidgetStyles` discovers every
  styled kind from its default config (`WidgetConfig.CreateDefault`), never from a list kept beside
  them, so giving a kind styles touches only its config, its view and its strings.
- **[S-6002]** A kind offers a style choice when it has two styles or more (`WidgetStyles.Offers`).
- **[S-6003]** `WidgetStyles.Set` writes only one of the kind's own styles, and reports whether
  anything changed.
- **[S-6004]** Stored as `"style": "<name>"` (`StyleJsonConverter`, which never throws: a throw in
  one config refuses the whole state file). An unknown name, a number or any other token reads as
  unknown, and load validation (`WidgetStyles.Repair`, for every styled kind at once) sets the
  kind's first style and logs the repair.
- **[S-21330]** **A style that goes names the one that took its place** (`IRetiredStyles<T>`, read by
  `StyleJsonConverter<T, TRetired>`): a kind that drops styles lists their wire names with their successors, a closed set
  beside its enum. A stored retired name reads as a value that is no style's, and `WidgetStyles.Repair` puts the successor in
  and logs it once ("... style retired; many"); the state is then saved with the successor's name. Without a line there the name is unknown and the kind's
  first style takes over ([S-6004]). Tests `WidgetStylesTests.S21330_` and one per name in the kind's own.
- **[S-6005]** A view receives a style change like any config change (`ApplyConfig`): it re-lays
  itself for the style on the same responsive ladder ([S-660]..[S-666], concise first), and lets go
  of whatever the previous style built or subscribed.
- **[S-6006]** Debug: `--render widget <Kind> <out.png> --style <name>` draws any styled kind in one of
  its styles; a wrong name prints the kind's styles.
- **[S-6007]** The properties panel ([S-3707]) shows **Style** first, a drop-down with the
  current style's icon and name, whose menu lists the kind's styles with icon and name, the current one
  ticked, built as it opens, when every selected widget is of **one** kind and that kind offers
  styles (`QuickSetOffer.StyleKind`). Several of one kind with different styles tick nothing
  (`QuickSetOffer.Style` null). Mixed kinds: no Style.
- **[S-6008]** A pick sets the style of every selected widget (`QuickSet.SetStyle`) in one `Mutate`:
  one undo step however many it reached.
- **[S-6075]** A style that cannot change anything now is not offered (user request 2026-10-19,
  [S-6070]): the config says so (`IStyled.StyleApplies`, read by `WidgetStyles.Applies`), and the menu
  has no Style line while no selected widget's look would differ (a gallery of one picture, a file or
  the photo of the day, drawn full-bleed in every look). The style is kept for when it applies again.
  The options only the look draws with that still apply (a single picture's Picture size) keep their
  place at the top of the menu, in a section of their own, without the Style line over them. With
  several of the kind, the line is there when any one's look would differ, and a pick sets every one.
- **[S-6070]** A widget's properties menu offers only the lines that change what it visibly does or
  shows in its current style and state (user rule). The rule is one Core property per config,
  `IShownSettings<TSetting>.ShownSettings` (the kind's own `<Kind>Setting` enum, menu order), read by
  the menu lines through `Offers(setting)`, never a check written in a menu; an option every style
  and state uses is not listed and always offered. A line left out is not built at all (no greyed
  lines). The values of options left out are kept for when they apply again. Size is not a state
  here: no size sheds a part ([S-11800]), so no option depends on one. A rule never reads a typed value,
  so typing a number never reshapes the menu.
- **[S-6074]** The options each kind offers only in some styles or states: Mail: Subject/Account in List
  and Compact, Preview lines in List, the columns in Table. Folder: [S-4121]. Calendar: [S-3641].
  Clock: Seconds in Digital, Analog, Stacked and Flip; Date and Offset in all but Minimal and Date
  (its own Text size is gone, [S-1476]). Quote: Shuffle and
  Refresh with two quotes or more, Reshuffle with Shuffle on too. Gallery: a folder's rows (folder, subfolders, pictures, shuffle, Explorer) for the
  folder source, the slide time for its Slideshow, Picture size for Slideshow and Grid (Scatter and
  Mosaic always crop), for a picture file without an outline and for the photo of the day; a
  picture file's rows (image, rotation, outline) for that source, the outline's colour and width
  with the outline on. *(Retired with the Shortcuts list, 2026-11-13: its tile size, icons only, stretch,
  row size and file extensions.)* Meters (CPU, memory, GPU, disk, network,
  battery, ping): Chart span (and its History heading) in the graph style only, each meter's first
  ([S-6300]). Current weather: Show detail in Standard. Stocks: Closed indicator for a listed symbol
  (not crypto), Extended hours for a listed symbol over one or five days (`WantsPrePost`), high and
  low markers in Chart. Sun: Events (and its Sky heading) not in Times, which is the events. Moon:
  Longitude in Disc only. Week planner: "Tasks from" while today's tasks show and there are two
  accounts with tasks or more. Tasks: Show due date, Due and Important only for an account's tasks,
  Important only for one whose tasks can be important (Microsoft To Do, not Google). Calendar and
  week planner: Show contact birthdays while a chosen account has contacts (not CalDAV alone). Next
  meeting: no calendar colours (it draws none), so Calendars only for an account with two or more. Habits: Interval under the custom period. Pomodoro and Alarm: Volume while a sound is chosen. Contacts: the columns in
  Details. Debug: `--render editbar` opens a kind's menu (and a
  style's lines under Style) to look at them.

Needs a live pass: picking a style on the strip for one widget and for several of one kind, the
undo of it, the gear opening the right page, and the flip turning over on the desktop with Windows'
animation effects on and off.

## The parts (PARTS)

What a widget's face shows of itself, set the same way on every widget (docs/WIDGET-RULES.md WR-81, owner 2026-12-12: "the
now playing widget has individual customization options to show the individual buttons for example. this should
implemented for all the other widgets where it makes sense as well."; "make sure that you implement it in the same way that
it is already implemented. with that i mean i would like the settings to actually always have the same structure, for all
the configuration options. think of a system that we can use here, possibly one that is compile save"). Owning files:
`Themia.Sdk/Parts/*` (the contracts, the table, the converter, the rules), `Themia.Sdk.WinUI/Parts/PartLines.cs` (the page's
lines), `Themia.Sdk/Items/ItemParts.cs` (the item base's table). Tests: `PartsTests` (Core), `PartsGuardTests` (Modules).
How a widget declares its parts: docs/WIDGET-KIT.md 15.

- **[S-19000]** **A part is an enum member; a config holds the ones left out.** A kind whose face has parts that can be left
  out declares `enum <Kind>Part` (a kind drawn by the item base uses `ItemPart`) and its config implements
  `IHasParts<TPart>`: `HiddenParts`, the parts left out. Hidden, not shown: a part added to the enum later shows on every card
  that exists. A new card holds what its table starts hidden (`PartRules.Initial`: a clock's
  seconds); every other part shows. Copied in `Clone`.
- **[S-19001]** **The kind's part table, checked by the compiler.** `IPartTable<TPart>` is a type of the kind's
  (`<Kind>Parts`) with static `Group(part)` and `Name(part)` (through the kind's `Str`), each a switch expression with an arm
  per member and no discard arm, and optional `StartsHidden(part)` and `KeepsOne`. The build treats warnings as errors and
  silences only CS8524 (an undefined value, which the repair drops first, `Directory.Build.props`), so a member added without a
  group or a name fails the build with CS8509 (checked 2026-12-12: a member added to `ItemPart` failed both of
  `ItemParts`' switches).
- **[S-19002]** **What the look draws.** A part shows where the look the config is in offers it (`IHasParts.Offers`, every
  part by default) and it is not hidden (`PartRules.Shows`, `PartRules.Shown` in the
  enum's order). A part not offered is neither drawn nor on the page. A hidden part takes no room: the face closes up as it
  did when the part was a yes/no property.
- **[S-19003]** **One page structure, one builder.** `PartLines.Add<TPart, TTable>(menu, config)` adds to the lines under the
  looks (`WidgetMenuLines.StyleLines`: the Layout tab) one card per
  group that has a part the look offers, in `PartGroup`'s order (Content, Details, Progress, Controls: one closed set for every
  widget, its words and glyphs `PartGroups`'), each part a switch named by the table. A group of one part has no card: its switch stands on the level
  itself (owner, 2026-12-25: "showing or hiding seconds for the clock should not be hidden under details section. it should be shown one level higher."). No widget builds a part's switch by
  hand. The item lists keep their one reorderable checklist of parts (`ItemMenuLines.Parts`, [S-16672], [S-16950]) over the
  same contract and rules.
- **[S-19004]** **Turning a part on or off** (`PartRules.Set`) keeps the list in the enum's order. Where the face is its parts
  and nothing else (`KeepsOne`: Now playing, [S-16501]) the last offered part shown stays: the switch does nothing (a face
  of nothing is no face). A face that stands without its parts (a clock without its seconds) may leave every one out.
- **[S-19005]** **One wire shape.** `"hiddenParts": ["album", "next"]`, the members' camelCase names, through the one
  `PartsJsonConverter<TPart>` on the property (an item list's `"partOrder"` too). It never throws: an unknown name, a number or
  any other token in the list reads as an undefined value the repair drops, with a note; a value that is no list reads as one such value (none hidden, a note). It
  is attribute-made and generic, so the source-generated contexts build it under Native AOT as they build
  `StyleJsonConverter<T>`.
- **[S-19006]** **The load's repair** (`PartRules.Repair`, from the config's `Repair`): unknown and repeated parts dropped with
  one note, the rest in the enum's order; where the face is its parts and every part it offers is hidden, every part shows
  again, with a note.
- **[S-19007]** **The item base is on the contract.** `IItemParts` is `IHasParts<ItemPart>` plus its `PartOrder`; its table is
  `ItemParts` (the base's words; a kind may name a part its own way on its checklist, a device's end its "Percentage"). An
  item list may leave every part out (no `KeepsOne`): its items then show their title ([S-16950]).
- **[S-19008]** **The guards** (`PartsGuardTests`): no widget config holds a public `bool` named `Show*` (nor `SearchBox`,
  `YearNumbers`, `HoverControls`) but the names on a shrink-only list, each with why (a filter of which items a list holds,
  how a name reads, which prices a chart reads; no item base kind's own piece is left on it since [S-19012]..[S-19017]); every enum a config's `IHasParts<T>` names has its
  `IPartTable<T>`, and that table names and groups every member, no two names alike in one kind.
- **[S-19009]** **A kit list's fields follow its parts.** A kit config's `Shows` (the planner's `KitShow`) is derived from
  the parts shown, never stored; the kit has no switch line of its own (`KitMenuLines.Shows` is gone), its parts' cards stand
  there ([S-19003]). RSS is the reference: `source` (the site's icon and name), `preview`, `date`.
- **[S-19010]** **A kind on the item base keeps its own pieces as details, a second set on the same machinery.** Its config
  holds the base's `IHasParts<ItemPart>` (`IItemParts`) and, for what the base's slots do not name, `IHasDetails<TDetail>`:
  an enum of its own (`<Kind>Detail`), its table (`IPartTable<TDetail>`, `<Kind>Details`), `HiddenDetails` stored as
  `"hiddenDetails": ["place"]` beside `"hiddenParts"` through the one `PartsJsonConverter`. Both contracts are an
  `IPartSet<T>` (`LeftOut`, `Offers`), the one shape `PartRules` (Initial, Shows, Shown, Set, Repair), `PartLines.Add` and
  the guards read: no second rules class or card builder. The details are the parts' cards under the looks
  (`menu.StyleLines`, [S-19003]), or rows of the base's reorderable checklist ([S-20115]: Mail). Copied in `Clone`, repaired in `Repair`; a retired `show*` key is an unknown key, dropped ([S-1050]).
- **[S-20115]** **A detail as a row of Each item shows** (owner, 2026-12-22, WR-139, of Mail's preview: "should go into the each
  item shows section."): a kind may hand its details to the parts' checklist in place of their card
  (`ItemMenuLines.Details<TDetail, TTable>`, each with the part whose slot its words stand in, to `ListLayoutLines.Add`): a row
  with its box like a part's, right under that part (in a table wherever the user puts it), only while the look offers it. It has no
  order of its own; a part moved over it goes to the next part (`ItemOrder.PartMove`). What is stored stays
  `hiddenDetails`. Tests `ItemBaseTests.S20115_`, `EmailMenuTests.S20116_`.
- **[S-19011]** **Which way a piece goes.** A piece that is exactly one base slot and nothing else fills that slot for the
  kind is that slot's part (its switch the base's), never a detail; a piece that shares a slot with others (a meeting's
  place in its note beside the organiser, a device's connection word in its line beside its kind, a message's preview
  after its subject, a day's rain after its sky) or is no slot (a search box) is a detail; a kind not on the item base
  that has its own parts makes the piece one of them, never details.
- The item base's kinds' own pieces, each in its module's SPEC: Meeting [S-19012], Bluetooth [S-19013], Contacts
  [S-19014] (retired: its search is the head's, [S-18803]), Mail [S-19015]; the folder's path and date joined its parts [S-19017].
- **[S-19018]** **The details' guards** (`PartsGuardTests`): every enum of a config's `IPartSet<T>` (parts and details) has
  its table naming and grouping every member; a config holds at most one parts set and one details set, details only on a
  kind on the item base (`IItemParts`), `HiddenDetails` with the converter on it. Rules and wire shape in Core's
  `PartsTests.S19010_`.

## One sample day (SAMPLE-DAY)

The Debug previews ([S-1917]) are the Store's screenshots: whole desktops of widgets side by side.
Every kind's main data state (`sample`, or its first data state: `messages`, `tasks`, `list`, ...)
tells one story, so any set of them agrees with itself. The facts live once, in the SDK
(`Themia.Sdk/Samples/`, in every build since the add page's pictures draw them, [S-11850]), and the
samples and previews read them; tests `SampleDayTests`.

- **[S-2050]** One moment: `SampleDay.Now` is the day the render runs on at 10:42 local (the clock's
  sample). A preview that shows a time relative to now, today, a countdown or an age computes it
  from there, never from the real clock, so renders at 9 am and at 3 pm draw the same picture apart
  from the date. A view whose sample needs it has a clock seam (`_clock`, the real clock by default)
  that only its preview sets; outside previews the widgets read time as before.
- **[S-2051]** One place: `SamplePlace`, Zürich (spelled so on every card, 47.37 N 8.54 E). Its
  sunrise and sunset come from the same astronomy the Sun and Moon widgets draw with, so the forecast's
  and the Sun widget's agree; the Sun and Moon samples are drawn at the sample moment.
- **[S-2052]** One weather: `SampleWeather`, an overcast autumn morning at 9.4 °C, today 6.2 to
  12.8 °C with light rain from a quarter past eleven (the rain nowcast's shower), UV 1.1 now. Weather
  now, the forecast, air quality and rain in the next hour read these numbers.
- **[S-2053]** One cast: `SampleCast`, invented people on `.example` addresses. Robin Keller (product
  manager at Lumen Labs) owns the desktop; colleagues Ana Silva, Dana Ruiz, Priya Natarajan, Alex
  Morgan and Sam Okafor, the client Bea Lindqvist and Liam O'Brien of Northwind, and friends Lena
  Fischer, Mia Chen and Jonas Weber write the mail, organise the meetings, fill the address book and
  send the notifications.
- **[S-2054]** One schedule: `SampleSchedule` (Work on a Microsoft account, Home on a CalDAV one: only what Themia offers, [S-3562]) over
  the `SampleCalendarData` seam the calendar, the week planner and the next meeting all read. Today:
  Standup 9:00, "Design review: new onboarding" 11:00 to 11:45 in Room 4.12 · Microsoft Teams,
  organised by Ana Silva (the next event, "in 18 min", with two lines of notes), Lunch with Lena 12:30, 1:1 with Sam 14:00,
  Budget check-in with Northwind 16:00. Every other day within four weeks follows its weekday (two or
  three events on a workday, one or two at the weekend); a weekend in the mountains, an offsite in
  Lisbon, a conference and holidays run over several days, an all-hands falls on each month's first
  Tuesday, a night train crosses midnight; Mia's birthday is today.
- **[S-21899]** **Every case is in the sample schedule whatever day it is**: the first day after today without a trip has two events that overlap, one declined
  and an entry of one whole day; yesterday overlaps too. In the state `running` two events are under way at the sample moment. Test `S21899_`.
- **[S-2055]** One errands list: `SampleTasks`, ten tasks; the tasks widget shows them and the week
  planner the ones due by today, overdue first.
- **[S-2056]** Lists fill a large card: mail ten messages over the last day (two accounts where the
  state shows accounts), notifications, clipboard, recent files, contacts, feeds and tasks eight to
  twelve items. Numbers are believable: the rates and the stock are seeded random walks, the main
  screen-time sample is under its limits (`over` is the state over them), battery devices sit at
  ordinary levels with one low. No preview reads a picture, a folder or a name from this PC: the
  music art, the gallery's pictures and the folder widget's pictures folder are the sample day's ten
  pictures, real illustrations by real illustrators, never painted in code or generated (WR-80, owner
  2026-12-12): the Store wallpapers under the Unsplash License (`store/wallpapers.json`), scaled and cropped
  to 1600 × 900 JPEGs by `scripts/sample-pictures.py` and embedded in the pure SDK (`Samples/Pictures/`,
  manifest resources by name). `SamplePictures` is their catalogue: each one's file name (its slug's words,
  the first capitalised: `Beach sunset.png`), slug, author and source page, and its bytes; THIRD-PARTY-NOTICES.md
  names each with its author and licence. A picture fills the size asked ("cover": scaled to fill, its middle
  kept, `PictureFit.Cover`), decoded off the UI thread (`SamplePictureFiles`); the album cover is the square
  round the moon of `night-trees` (`SamplePictures.CoverCrop`). The folder, recent files and recycle bin
  list invented documents with the shell's stock icons by extension.
- **[S-15163]** The sample's folders (`SampleFiles.Write`) are each process's own (`%TEMP%\themia-sample\<process id>\`),
  written once while their files stay the same: several folder cards of one render and renders drawing at once list the
  one folder, never one writing it again under another's listing (the delete failed or emptied it, and a card kept the
  user's own profile folder with an empty label, or listed a part of the documents). A process's first write deletes the
  folders of processes no longer running.

## Removed widgets (R7-REMOVE)

Taken out of the app by the user's decision, with everything that existed only for them (views,
settings pages, services, Core rules, glyphs, strings in all nine languages, tests). Their tags are
retired with them and are not reused.

- **[S-1902]** Removed: Themia (the mark), Help (getting started), Claude usage, GitHub (repository, issues,
  notifications, reviews), the view switcher (the view **bar** stays, [S-906]..[S-916]; a new one over the bar's parts since 2026-12-26, [S-24620]), Group, Stack and Tabs (containers for widgets of any kind; **fences** have tabs again since 2027-01-02, by the owner's Fences list,
  "several fences in one frame, as tabs", [S-25050]..[S-25065], built otherwise: no widget has a parent), the
  mood tracker, the colour swatch, web search, OneDrive, Apps, the calculator and the process list. Retired with them:
  [S-100]..[S-105], [S-639], [S-120]..[S-126], [S-131], [S-410]..[S-419], [S-480]..[S-492], [S-510]..[S-512], [S-514],
  [S-537], [S-606]..[S-609], [S-654], [S-790]..[S-796], [S-810], [S-861]..[S-871], [S-875], [S-876], [S-951]..[S-956],
  [S-1144], [S-1145], [S-1151]..[S-1155], [S-1290]..[S-1294], [S-1449]..[S-1455], [S-1562], [S-1565], [S-1566],
  [S-1570], [S-1573], and the sections on the developer widgets, the GitHub widgets, the calculator keypad and colour
  swatch modes (PK), Apps/Search/Help/Themia (PI-A) and the view switcher (PI-B).
- **[S-6275]** Removed (user decision 2026-10-16): Disk space, the list of every drive's space. Drive ([S-4670]) covers
  it, one drive per card; the disk meter stays throughput. Retired with it: [S-2420]..[S-2422].
- **[S-6276]** Removed (user decision 2026-10-25): Year progress, the share of the year, month, week or day gone by. A
  stored one is a kind this build does not have ([S-1900]). Retired with it: [S-4800]..[S-4805], [S-6040]..[S-6042].
- **[S-6277]** Removed (owner 2026-12-17: "remove the mascotts as widgets", docs/WIDGET-RULES.md WR-109): the Character
  widget, the animated mascots Mochi and Bolt that played with the pointer. A stored one is a kind this build does not
  have ([S-1900]). Retired with it: [S-10200]..[S-10209].
- **[S-6278]** Removed (owner 2026-12-17: "remove the spacer widget", docs/WIDGET-RULES.md WR-109; no widget was named a
  spacer, the Elements' Divider, a hairline and nothing else, is taken as it): the Divider widget (`divider`). Gone with it:
  its module, config and view in the Elements family, its strings, its test and its card in the gallery's Notes & tools tab.
  The family's one kind left, own text, is its own module, `src/Widgets/Themia.Widget.Text` (a family declares several
  kinds, [S-6901]), its id unchanged. A stored one is a kind this build does not
  have ([S-1900]). Retired with it: [S-10103].
- **[S-1903]** The model is flat: a widget has no parent, and nothing holds other widgets. There is no "Move into", no
  dropping a widget into another, no picker target but the desktop, and no side header. A selection is copied, moved,
  layered and deleted widget by widget.

## Shared widget settings: region and updates (SETTINGS-AUDIT)

What every widget shares instead of carrying its own copy, and the audit of every widget page that
moved it there. Core: `RegionFormat` (`Localization/RegionFormat.cs`), `UpdateCadence`
(`Sync/UpdateCadence.cs`), `RegionPreferences` / `RefreshPreferences` (`Model/AppPreferences.cs`).
SDK `Settings/FormatLines.cs` (the formats' lines, [S-24372]) and `Model/WidgetFormats.cs`, Core
`Settings/RefreshLine.cs` ([S-20660]), both on the widgets' pages, `AppHost.Region.cs`,
`Interop/SystemRegion.cs`.
Strings in `Locales/language-region` and `Locales/widget-prefs`. Tests `WidgetPreferencesTests` (`S37xx_`).

- **[S-3770]** The regional formats (12- or 24-hour clock, first day of the week, temperature scale)
  are `AppPreferences.Region`, one set for every widget: no widget stores `use24Hour`, `unit` or
  `weekStart` any more, and a stored one is ignored like any unknown JSON. `RegionFormat.Current` is
  what is in force; a change raises `Strings.Changed`, so every widget redraws its text as it does for
  a language change (the weather widgets ask again under the new scale).
- **[S-24370]** **A widget says which formats it writes** (`IShowsFormats` on its config: `WidgetFormats` Clock, WeekStart, Temperature), as it is
  set up now: a clock with hands writes no 12 or 24 hours, a calendar of one day starts no week. It counts what stands on the card or under
  the pointer in normal use; not when the last answer came while a source fails, nor the units of the page it opens. A desktop icon answers for what it shows
  (`DeskThingRules.Formats`: the weather's temperature, today's next event).
- **[S-24371]** **What it says is proved** (`WidgetFormatTests`): from every method of a widget's module the test follows the compiled calls to
  `RegionFormat`'s values and `LocaleFormat`'s times (`FormatReach`) and holds what it reaches against what the module's kinds say; one that is reached and
  not shown stands in the test's table with its reason, and a row no longer needed fails. The date's styles and the weather's facts are held one by
  one against what they draw.
- **[S-24372]** **A format is set on the pages of the widgets that write it** (owner, 2026-12-26, WR-235: "the format settings, move them into the
  individual widgets that use the setting and mark them as global, like the refresh settings"): **Time format**, **Start of week** and **Temperature
  unit** (`FormatLines`), added by the host after the widget's own lines and before Refresh (`HostLines`), each with Refresh's mark, "All widgets"
  ([S-20661]). One stored value ([S-3770]): a change on one page is every widget's at once. Several widgets selected have each line once
  (`SharedSettings`, one for all: never Mixed).
- **[S-24373]** No page of the bar holds a format, and there is no reset of all three: each has "Windows (…)" as its first option. Guards
  `SettingsMenuTests.S3592_`, `SettingOwnershipTests`.
- **[S-3771]** Each format offers "Windows (…)" first, naming the value Windows has, then the
  fixed choices: 12-hour / 24-hour; Monday / Sunday / Saturday; Celsius (°C) / Fahrenheit (°F).
- **[S-3772]** "Windows (…)" reads the user's regional format through `GetLocaleInfoEx`
  (`LOCALE_SSHORTTIME`: an `H` is the 24-hour clock; `LOCALE_IFIRSTDAYOFWEEK`: 6 is Sunday, 5 Saturday, any
  other day Monday; `LOCALE_IMEASURE`: 1 is Fahrenheit), never `CultureInfo` (`InvariantGlobalization`). It
  is read again on every state change. An unreadable value falls back to the app language's habit
  (`RegionFormat.Language`). An unknown stored value follows Windows again, loudly; a null block is
  the defaults.
- **[S-21471]** **The week's number** has one rule for every widget (`WeekOfYear`, `Themia.Sdk/Time`): the calendars' week start with
  Windows' first week of a year (`LOCALE_IFIRSTWEEKOFYEAR`: the one with 1 January, the first whole one, the first of four days;
  `RegionValues.FirstWeek`, no setting of its own). Where Windows does not say, a week from Monday counts by ISO 8601 and any
  other by 1 January. `WeekOfYear.DaysLeft` is the whole days after today until the year ends. Tests `WeekOfYearTests.S21471_`.
- **[S-21472]** **A face's lines** (`Themia.Sdk.Faces`; the clock's and the date's): a pure plan states every line of a face with its runs on the family's steps
  and its box in whole DIPs from the card's top left; `FacePanel` draws them there and decides nothing. Figures are placed by their digits, from
  cap to baseline, not by their line's leading. Which form a box takes is one rule (`FaceGrowth`): a face states its facts in one order and its
  forms; the form that says most of that order is drawn, on the largest step that fits, and a card too small for a fact is held to the step the
  face has where that fact joins. So a card that grows never says less and never draws its text smaller, in every language. A row of two
  parts has the first at the left inset and the last at the right one (`FaceRules.Row`). A run never ends in a space: a text block leaves it out of its width.
- **[S-24896]** **A face's text takes its size from its box alone**: Windows' own text size (Accessibility) does not enlarge it, in the clock, the date and the flip leaves, as it drew
  and as it is measured. Windows enlarges small text more than large, so a size planned to fill the box came out wider and was cut. Themia's Text size ([S-821]) still
  counts on the steps. (Test `FaceTextSizeTests`; above 100 % needs a live pass.)
- **[S-3773]** `HourCycle.Locale` in `LocaleFormat.Time` is the clock setting once the app has read it,
  so every time a widget prints (clock, agenda, mail, countdown, sun, freshness lines) follows one
  switch. Before that (and in the tests) it is the language's habit.
- **[S-3780]** How often online sources are asked is `AppPreferences.Refresh`, one cadence per kind of
  source, set on the page of any widget it feeds ([S-20660]): Weather (now and forecast, rain, air quality: [S-5101]), Stocks, News feeds, and
  Mail, calendars and tasks; and, in seconds, how often this PC's own figures are read ([S-24830]). No widget has one of its own. Each row is a
  `CadenceRow` (the host's five are `HostCadences`; a provider module may add its own, [S-6910]) and
  `Refresh` is a map from the row's `CadenceId` to minutes, `system` to seconds: `"refresh": { "weather": 30, "markets": 5,
  "feeds": 30, "accounts": 2, "system": 1 }` (schema changed in place, [S-1050]: the four `…Minutes` properties of
  before are entries no row has, dropped on load, so those cadences start at their defaults again).
- **[S-3781]** The choices are the one row of [S-20662], from the least each service takes: weather 15 minutes (open-meteo
  publishes every 15; default 30), stocks 1 (default 5), feeds 15 (default 30), accounts 1 (default 2). No default is
  under its least, and none changed with the row. A stored value off the list snaps to the nearest step, a tie to the
  slower one, and says so (the 2 hours of before 2026-12-23 become 3). An entry that is no row's id is dropped and said; a
  row without an entry follows its default (not a repair). A new state writes the host's five at their defaults.
- **[S-3782]** The accounts cadence probes every mail folder, asks the calendars' near window and
  every task list (`SyncInterests.AccountInterval`); contacts stay at 15 minutes and the calendar's
  whole window at 6 hours. The sync reads the cadences from the state itself
  (`SyncInterests.From`), so a change is heard on the same state change.
- **[S-20660]** **Refresh, on the widgets' pages** (owner, 2026-12-23, WR-161: "Updates tab in General settings should be removed, these
  settings should go into the widgets but should be marked as global settings somewhere"): the Content tab of every widget
  whose data has a cadence has one line **Refresh** (`RefreshLine`, a slider of steps, [S-20122]), after the widget's own lines
  in a card of its own, at the end. Which widgets is not a list: each config that
  asks for data names its cadence (`IInterests.Cadence`, a required member), the host adds the line (`HostLines`), and
  `RefreshLineTests.S20660_` changes every cadence under every kind and preset and holds the name against what the sync
  then asks for. No line: exchange rates (every 3 hours, [S-5147]), contacts ([S-3782]), tasks kept on this PC alone. Air
  quality and the air readings follow the weather's cadence from an hour on ([S-5101]): their slider starts at "Every hour" and
  says what they are asked at. A pick is stored with no relayout and every open page shows it.
- **[S-20661]** **The mark of a setting for all**: under its name a small globe and whom it is for, "All weather widgets", "All
  stock widgets", "All news feed widgets", "All mail, calendar and task widgets", "All system widgets" (`SettingsLine.ForAll`, drawn by `RowFrame.Lay` alone,
  so it is the same everywhere; a screen reader says it with the name). Every line of a widget's page that is stored once for
  all of them has it: Refresh, and the screen time's Hidden apps ([S-3322], "All screen time widgets"). Several widgets
  selected: Refresh stands once among what they share, never Mixed (`SharedSetting.OneForAll`, [S-11751]).
- **[S-20662]** **One row of intervals** (WR-161: "the intervalls that can be selected should be the same for all the different
  types"): 1, 2, 5, 15 and 30 minutes, 1, 3, 6 and 12 hours, 1 day (`UpdateCadence.Steps`). A service that may not be asked so often
  has the same row without the steps below its least ([S-3781]). This PC's figures have a row of seconds ([S-24830]).
- **[S-3790]** Stocks has no market choice. A search pick sets the symbol, its service (Yahoo or CoinGecko) and its
  name together (`StockQuoteConfig.Choose`); a symbol typed in full is a listed one (`ChooseTyped`: Yahoo quotes coins
  too, as `BTC-USD`) and drops the old name. The name row is gone: the pick's name is the header title, and the card's
  own title overrides it.
- **[S-3791]** A field that only renamed the header is gone where the card's own title does the same:
  the feed's `title`, the ping host's `hostLabel` (meter and statistics).
- **[S-3792]** Every gallery re-reads its folder or Bing's photo hourly (`GallerySourceKey.RescanInterval`);
  "Refresh images" reads now. No refresh setting.
- **[S-3793]** No local reading has a refresh setting of its own: meters and system details read on the system
  hub's one cadence, one setting for all ([S-24830], [S-1120], [S-2401], [S-2503]); a stored `intervalSeconds` is ignored. Bluetooth
  enumerates every 30 seconds ([S-3794]). The camera's snapshot interval stays the stream's own
  ([S-470]): it is how a camera is read, not how often a service is asked.
- [S-3794]: moved with the Bluetooth widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Bluetooth/`).
- **[S-3795]** Long widget pages fold related rows into groups: Stocks' period and colours (timeframe, high and low,
  colours; whether a chart is drawn is the style, [S-6165]); the clock's zone (offset); Shortcuts' view (tile and row
  size, icon only, stretch) and the Windows locations; Folder's sort (reverse, folders first) and filter (hidden items,
  extensions). Descriptions are one short line, or none where the title says it. Repeated actions are not repeated:
  Folder's "Open in File Explorer" is on the widget's menu only.
- **[S-3796]** Removed outright, with the behaviour that replaced them: the clock's 24-hour switch, the
  weather unit, the calendars' week start ([S-3770]); every online refresh row ([S-3780]); Stocks'
  market and name rows and the fill-under-the-line switch (always filled); the feed title and the
  ping name ([S-3791]); the gallery, meter, detail and Bluetooth refresh rows ([S-3792]–[S-3794]);
  Bluetooth's device count; Notes' word wrap (always wraps); the contacts' starting search
  ([S-584]); the mail page's sort row (the widget's own sort button stays).
