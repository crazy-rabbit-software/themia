# The widget kit

The widget kit is the set of shared parts a new widget is built from, plus the checks that keep
every widget built from them honest. It exists so that an agent asked to "build widgets for
<an online service>" gets menus, rows, states, keys, styles, settings and sizes right the first
time, by composing parts that are already right, instead of copying the nearest existing widget
and its quirks. The service layer knows no service: a service is a descriptor (data) that picks
from closed sets of typed strategies, plus its own wire types and rules (section 5.7). GitHub is
the first pilot user; Linear and Todoist are the second and third, and section 13 shows on paper
that all three fit without the kit knowing any of them.

**Widgets and providers are projects** (section 4). A new provider is a new project under
`src/Providers/`, a new widget a new project under `src/Widgets/`; each implements a small module
contract from `Themia.Sdk` / `Themia.Sdk.WinUI`, and the app finds every module at build time
(glob project references plus a source generator that writes a static registry). Adding one
changes nothing in the app, Core or the SDK. A spike proved the mechanism end to end under Native
AOT (section 4.11).

Status: the module architecture (M1..M4, section 11.1), the kit's core and UI parts with their
first widget, RSS (section 11.2 steps 1..3, 7 and 8), and the service layer (sections 5.7 and 6.5;
steps 9..12, "service layer as built" in 11.2) are built, and every widget is a module project
(the account widgets as group 8 of 11.1); Email, the calendar's agenda and Tasks draw through the
kit ("account widgets on the kit" in 11.2); the pilots (steps 13..15) are not. Where the build
differs from the design below, the "as built" paragraph of 11.2 says how and why, and it wins. The
plan of commits is kept outside the repository; this file is the design an implementation must
follow, and the guide new agents read afterwards.

Scope of a service widget: **read-only.** A widget shows what the service holds. Anything that
would change it (merge a pull request, close an issue, mark a notification done) is an item
action that opens the service's own web page at the right place ("Merge on GitHub", "Complete in
Todoist"). Themia never sends a write for a kit service.

Read `CLAUDE.md` first. This file adds to it and never overrides it.

---

## 1. What exists today (inventory)

The kit is distilled from the widgets that already show a service's data. What each does now:

| Widget | Data path | Rows and list | Keys | Item menu attached by | Open gesture | States | Header extras | Preview |
|---|---|---|---|---|---|---|---|---|
| Mail (`EmailView*`) | `MailService` (`IMailSource`/`IMailFeed`, own merge, own probe/fetch), shelves | own rows in three styles (list, inline, table with column header), `RowFocus`, `ScrollFade`, hover quick actions | own `EmailView.Keys` over `ListKeys` | `ItemMenu.ShowAt` from its own `RightTapped` | double-click, Enter | `MailScreens.Decide` (Core), own `HyperlinkButton` to Accounts, own `FitEmptyState` (literal 36) | warning glyph (14 px), busy ring (16), compose, sort, unread badge | `EmailView.Preview.cs` fixture source |
| Tasks (`TasksView*`) | `TaskService`/`TaskFeed`, `PendingWrites` | own rows, **real XAML focus** with system focus visuals (not `RowFocus`), drag reorder, inline editor, add footer | `TaskLayout` key map | `ItemMenu.Show` | Enter/Space ticks | own `_screen`, own sentence per failure | warning glyph (16) with "Last refresh failed: … Showing items from …", busy ring | `TasksView.Preview.cs` |
| Calendar agenda (`CalendarView.Agenda`) | `IOfficeSource`, shelves | own rows, **paged** not scrolled, day headings, two columns from a width | `CalendarFit.Key` | `MakeOpenable` (own) | own | `OfficeStatePanel` (glyph, sentence, Accounts link) | warning glyph (16), `SyncFreshness.Stamp` | `CalendarView.Preview.cs` |
| Contacts (`ContactsView`) | `IOfficeSource` | own rows and cards, **selection** model, search box | `ContactRules.MoveSelection`, type-ahead | `ItemMenu.ShowAt` | Enter writes/calls | `OfficeStatePanel` | warning glyph, `SyncFreshness.Stamp` | none |
| RSS (`RssView*`) | `FeedSync` over `AnswerSync<T>`, **plus its own `RefreshSchedule`** | own rows in columns, `RowFocus`, `ScrollFade`, `FeedLayout` plan, favicons | `ItemCursor.Move` | `ItemMenu.Attach` | double-click, Enter; opens with **its own `Process.Start`** | `Fluent.EmptyState`, joined failure sentences | age text, caution colour when stale, 12 px spinner | none |
| Stocks, Exchange rates | `WebSync` over `AnswerSync<T>` | hero figure, chart band | none ([S-1996]) | none | none | `Fluent.EmptyState` | age text in caution colour (own copy of the freshness rule) | `StocksView.Preview.cs`, `OnlineViews.Preview.cs` |
| Weather now | `WebSync` | the weather group's answer frame (`AnswerView`, [S-21180]) | none | none | none | `Fluent.EmptyState` | age via `OnlineParts` | `WeatherNowView.Preview.cs` |
| Clock | none | hero (`HeroFit`, `ClockText`), six styles | none | none | none | none | none | `ClockView.Preview.cs` |
| Meters (each its own view on the bases, [S-17862]) | `SystemHub` | the meters' non-visual plumbing (`MeterSource`, `MeterFeed`) over the item and gauge bases | lane rule [S-1564] | card actions only | none | own | none | each view's `Preview/` partial |
| Folder | `FolderListing`, watcher | Explorer semantics (multi-select, drag, rename) | rich, grid aware | `ItemMenu` + Explorer commands | Enter/double-click | own | busy ring (14) | `FolderView.Preview.cs` |

*2026-12-23, WR-171: the bases the meters and Weather now stand on here are superseded; see section 20.12.*

Shared pieces that already exist and that the kit builds on (*exists*):

- Core: `FetchStatus`/`FetchState`/`Backoff` (`Widgets/FetchState.cs`), `LayoutMath`, `WidgetArea`,
  `ListKeys`, `ItemCursor`, `TypeAhead`, `ListFade`, `WidgetSetup`, `IStyled`/`WidgetStyles`,
  `IShownSettings<T>`/`SettingRules`, `PageSections.Keep`, `ItemKinds`, `ContentAlignment`, `AddTree`,
  `WidgetKeywords`, `SyncSchedule`, `SyncFreshness`, `SyncInterests`, `SyncVault`/`SealedBlob`,
  `UpdateCadence`, `RateLimitRules`, `AccountHttpRules` (`AccountError`, `AccountException.ToFetchStatus`,
  `RedirectRules`, `ErrorBody`), `AccountProviders`, `OAuthFlows`, `Secrets`/`Pkce`, `KeyChord`/`KeyChordText`,
  `ContextMenuLayout`/`QuickCommand`, `LaunchTargets`.
- App: `ItemMenu`/`ItemMenuEntry` (the one menu builder, [S-1740]), `RowFocus`, `ScrollFade`,
  `Fluent` (type ramp, spacing, rows, icons, `EmptyState`, `Hover`), `ItemFill`, `EmptyStatePanel`,
  `OfficeStatePanel`, `AddFooterRow`, `OnlineParts`,
  `Glyphs`, `ShellLauncher` (the one place that opens anything), `AnswerSync<T>`,
  `WebCache<T>`, `AccountService` (`SendAsync` with conditional headers, `AccountReply.Headers`,
  `IsNotModified`, token refresh), `SyncHost`, `Ticker`.
- History: the GitHub widgets on this branch before `e09beef` (read with `git show e09beef^:<path>`):
  `Core/Developer/GitHubPolling.cs` (conditional requests, `X-Poll-Interval`, anonymous floor,
  `NextPoll`), `App/Services/Developer/GitHubService.cs` (one client, ETag body cache keyed by
  account and address, rate-limit block per account, anonymous requests), `DevFeeds.cs`
  (`DevFeedHub`: shared feeds keyed by query, a slot per account, merge, saved copies), the
  GitHub device-code sign-in (`AccountService.SignIn.cs`, `DeviceCodeSession` in `OAuthFlows.cs`),
  `OAuthClients.GitHub`, and the provider `AccountProvider.GitHub` / `AccountFeatures.GitHub` /
  `AccountAuth.BearerToken`. The kit's service source takes that design's good parts (one client,
  conditional requests, a rate-limit block, shared feeds) but not its shape: what was GitHub's code
  (Link paging, `X-Poll-Interval`, `X-RateLimit-*` names, device flow) becomes one member each of the
  strategy sets of section 5.7, chosen by GitHub's descriptor, beside the members Linear and Todoist
  need.

## 2. Inconsistencies the kit removes

These are what an agent copying "the nearest widget" gets wrong today. Each is a reason for a
part or a check below.

1. **Stale data says it four ways** ([S-2612]): Mail "Could not refresh Work: no network. Updated
   10:42."; Calendar and Contacts "Work: No network · updated Mon 10:42" (`SyncFreshness.Stamp`);
   Tasks "Last refresh failed: … Showing items from …" (`WidgetUi_RefreshFailedSince`, also used by
   RSS's tooltip); RSS, Weather and Stocks put the age in the header in the caution colour, each
   with its own copy of the rule (`RssView.UpdateFreshness`, `StocksView.UpdateFreshness`,
   `OnlineParts`). `SyncFreshness.Line` exists for exactly this and is used only by a test.
2. **Four failure vocabularies:** `FetchStatus`, `AccountError`, `SyncProblem` (Office) and
   `MailScreenKind`, and Mail has its own sentence per `FetchStatus` (`WidgetsB_Email_Status_*`)
   beside `FetchState.Message`.
3. **Three focus models in lists:** `RowFocus.Mark` (Mail, RSS, Folder, Recent files), real XAML
   focus with system focus visuals (Tasks), and a selection (Contacts). Two cursor maps do the same
   job and disagree at the edges: with no cursor yet, Up lands on the last item in `ItemCursor.Move`
   (RSS, screen time) and on the first in `ListKeys.Decide` (Mail, Clipboard, Recent files,
   Notifications, details, removable drives); only `ItemCursor` takes Left/Right, only `ListKeys`
   names Enter, Delete, F2 and Menu.
4. **Three ways to attach an item menu:** `ItemMenu.Attach` (RSS, Recent files), `ItemMenu.Show`
   from a hand-wired `RightTapped` (Tasks), `ItemMenu.ShowAt` with the pointer position (Mail,
   Contacts). They behave the same only by care.
5. **Opening an item:** double-click (Mail, RSS, old GitHub [S-627]) versus single click (Recent
   files, Notifications). Recent files also checks `EditMode` itself, which [S-1751]'s card guard
   already does.
6. **A second launcher:** `RssView.Open` calls `Process.Start` itself, although `ShellLauncher` says
   it is "the one place in this app that opens anything".
7. **Two schedules for one feed:** RSS keeps a `RefreshSchedule` (App) for its empty text while
   `AnswerSync` keeps the real `SyncSchedule` (Core).
8. **Header extras differ in size and order:** warning glyph 14 px (Mail) or 16 (Calendar, Contacts,
   Tasks); busy ring 12 (RSS), 14 (Folder) or 16 (Mail); order warning-busy-buttons-badge in Mail,
   busy-age in RSS.
9. **Empty and problem states:** Mail builds its own Accounts link and height rule beside
   `OfficeStatePanel`, which does the same for Calendar and Contacts.
10. **Account rows on settings pages exist three times:** `MailAccountRows`, `OfficeAccountRows`
    (Calendar, Contacts) and Tasks' `AccountListRow`.
11. **Ladder numbers live in views:** `AgendaNarrowBelow = 260` (`CalendarView.Agenda`),
    `WarningNeedsWidth`/`SortNeedsWidth` (Mail), literal sizes 12/14/36; the rule says breakpoints
    and costs are Core's.
12. **Preview fixtures live inside views** (`*.Preview.cs` partials, `#if DEBUG`), which [S-1863]
    forbids in spirit ("no `#if DEBUG` sample data inside widget views or services").
13. **Literals the checks do not catch yet:** `FontSize = 12` (`HabitTrackerView.Rows`), hard-coded
    icon and ring sizes, colour fallbacks are allowed only as `Themed(key, fallback)` but nothing
    enforces it.
14. **Registration points are not all listed or checked.** `CLAUDE.md`'s "Adding a widget touches"
    misses `AddTree`, `WidgetKeywords` (and `.Providers`), `SyncInterests`, `UpdateSource`,
    `ItemKinds`/`ContentAlignment` declarations, and says the settings dispatch is in
    `WidgetSettings.cs` (it is `ConfigPages.Widget.cs`). Nothing checks that every `WidgetKind` is
    in `WidgetCatalog.All` and `CreateView` (an unregistered kind silently draws a clock).
    Section 4 removes the list: every registration point becomes a member of the module.
15. **Seven copies of `FindRoot()`** in the source-scanning tests.
16. **Tag hygiene:** [S-1902] retires the GitHub tags only partly ([S-510]..[S-512], [S-861]..[S-871]);
    the GitHub section's [S-615]..[S-629] and [S-745]..[S-749] were removed without a retirement
    line, and [S-610]..[S-614] are now Tasks' tags. New kit and service tags start at fresh blocks
    (section 12).
17. **Service code is shaped by its first provider.** `RateLimitRules` reads GitHub's header names
    (`X-RateLimit-Remaining`, reset in epoch seconds) for every reply; `SignInWithBrowserAsync`
    picks Microsoft or Google with ternaries; the build-time client secret is Google's alone
    (`THEMIA_GOOGLE_CLIENT_SECRET` in the csproj target); `AccountException.ToFetchStatus` folds
    sign-in-required, forbidden and not-found into `NotConfigured`/`BadResponse`, and its `RetryAt`
    is computed but never read. A third provider today means editing each of those. Section 5.7
    replaces them with descriptor-chosen strategies.

## 3. The kit at a glance

```
Themia.Sdk  (pure, tested; what modules may use)     Themia.Sdk.WinUI  (WinUI parts modules may use)
-----------------------------------------------      -------------------------------------------
KitItem, KitLead, KitBadge, KitTone, KitTime         KitList          rows, columns, groups, overflow
KitAction, KitActionKind  ---- KitMenu.Entries -->   KitMenu          -> ItemMenuEntry, KeyChord
KitKeys (one key map)                                KitStatus        busy ring, problem glyph
KitPlan = KitPlanner.Plan(area, spec, choices)       KitStatePanel    loading / empty / problem + link
KitScreen = KitScreens.Decide(...)                   KitBinding       source <-> KitList, Detach-safe
KitFreshness (the one stale rule)                    KitMenuLines     standard properties-menu lines
IKitConfig  (setup, interest, shown rows)            IWidgetModule, IWidgetView & co, Fluent, Glyphs
ServiceDescriptor (data) picks strategies:
  Transport, Paging, Auth, Freshness,                Themia.App  (host, generic)
  RateLimitScheme, ErrorScheme, Replica              ServiceSync      one per app: entries, cadence, shelves
Module contracts, ids (WidgetId, ProviderId, ...)    ServiceClient    one generic client, AccountService
                                                     ServiceSignIn    runs the chosen auth strategy
                                                     ModuleRegistry   generated: every module compiled in

src/Providers/Themia.Provider.<Service>/   descriptor, wire, rules, queries, strings, fixtures (pure)
src/Widgets/Themia.Widget.<Name>/          config, KitSpec, view, settings rows, strings, SPEC.md, Tests/
```

A kit widget's own code is its project: its config, a `KitSpec` (which fields, which actions,
which sentences), a view of about a hundred lines that hands the spec and the source to
`KitList`, and properties-menu lines made of `KitMenuLines`. A service is its provider project: descriptor,
wire types, rules, queries. A service has **no App code of its own**: the client, sign-in,
cadence and storage are generic host code and read the descriptor.

## 4. Modules: widgets and providers as projects

### 4.1 The rule

A new provider is a new project; a widget is a project that implements a module contract. Adding
`src/Providers/Themia.Provider.<Name>/` or `src/Widgets/Themia.Widget.<Name>/` (the folder, its
csproj and its code, written by the scaffolder, section 8) is the whole change: no file outside
the folder is edited, not in the app, not in Core, not in the SDK, not `SPEC.md`, not a locale file,
not `Glyphs`. When a module needs something the SDK does not offer (a strategy member, a UI part, a
host service), that is an SDK change first, in its own commit with tests, exactly as section 5.7's
rule says for strategies; the module then uses it. Section 4.12 lists, honestly, what is left
outside the folder.

### 4.2 Assemblies and dependencies

```
 build time only:   Themia.Localization.Generator        Themia.Modules.Generator
                    (Locales/*.json -> <Name>Str)        ([assembly: ThemiaWidget/Provider] -> ModuleRegistry)

                  +------------------------------------------------------------------+
                  | Themia.Sdk  (net10.0, pure, AOT/trim-compatible)                  |
                  |  module contracts, ids, WidgetConfig base, IStyled, setup/liveness/|
                  |  interest contracts, Kit core (5.1-5.6), service strategies (5.7), |
                  |  localization runtime, LocaleFormat, Log, WidgetArea, LayoutMath  |
                  +------------------------------------------------------------------+
                     ^             ^                    ^                     ^
                     |             |                    |                     |
     Themia.Provider.*      Themia.Sdk.WinUI      Themia.Core (net10.0)        |
     (net10.0, pure)        (WinUI library)       host rules: state, store,    |
          ^                  view contracts,      validation, shell rules,     |
          |                  Fluent,               account and offline stores  |
          |                  Glyphs, ItemMenu,           ^                     |
          |                  RowFocus, Kit parts,        |                     |
          |                  IWidgetHost                 |                     |
          |                     ^      ^                 |                     |
          +---- Themia.Widget.* -+      +------ Themia.App (exe) --------------+
                (WinUI library)                 shell, cards, host services,
                      ^                         ServiceSync/Client/SignIn,
                      |                         generated ModuleRegistry
                      +-- glob ProjectReference -----+
```

- **`Themia.Sdk`** references nothing of ours. It is the surface a module may use: the module
  contracts and ids (4.3, 4.5), `WidgetConfig` and the config contracts (`IStyled`,
  `IShownSettings<T>`, `IKitConfig`, `ISetupRule`, `IInterests`), the Kit core of sections
  5.1..5.6, the service strategy layer of 5.7, and the shared pure rules modules call today from
  Core (`Strings`/`Locale`/`LocaleFormat`, `Log`, `WidgetArea`, `LayoutMath`,
  `ListKeys`, `TypeAhead`, `FetchState`, `SyncFreshness`, `LaunchTargets`, ...). Those files move
  out of Core into the SDK (refactor commits, section 11).
- **`Themia.Core`** becomes host-only: `AppState`, the atomic store and load validation, the shell
  and view rules, the account and offline stores, the sync host's rules. It references the SDK.
  **Modules never reference Core**, so a module cannot reach a host internal; a conformance test
  reads every module csproj.
- **`Themia.Sdk.WinUI`** holds the view contracts (`IWidgetView`, `IWidgetSurface`,
  `IWidgetSizeAware`, `IWidgetKeys`, `IWidgetContextActions`,
  `IWidgetAligned`, `IWidgetPreviewState`), `IWidgetModule`, `IWidgetHost`, `Ticker`, and the UI
  parts every widget uses (`Fluent`, `Glyphs`, `ItemFill`, `ItemMenu`, `RowFocus`,
  `ScrollFade`, `EmptyStatePanel`, the `Kit*` parts of section 6). Today 151 widget files use
  `Themia.App.Shell`; these parts leave the app for this library (refactor commits, section 11).
- **Providers** reference the SDK only: a provider has no UI (section 5.7), so it builds and tests
  as plain `net10.0`.
- **Widgets** reference the SDK, `Themia.Sdk.WinUI` and the provider projects whose data they show
  (a GitHub widget references `Themia.Provider.GitHub` for its query enum). A widget never
  references another widget.
- **The app** references Core, `Themia.Sdk.WinUI` and every module, by glob.

**One project per widget** (Q16, decided). There are no *family* projects: code or a UI element
that two widgets share (the power widgets' action rows, the quick-setting toggle, the meters'
graph, a service's list rules) moves into Themia's core, that is the SDK (`Themia.Sdk`, or
`Themia.Sdk.WinUI` when it is UI), in its own commit, and both widget projects use it from there.
Shared code is never duplicated into widget projects and never put in a project that several
widgets reference. A service's widgets share their provider project (data and rules, no UI), which
is not a family: it declares a provider, not widgets.

### 4.3 Module contracts

```csharp
// Themia.Sdk
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class ThemiaWidgetAttribute(string id, Type module) : Attribute;     // module: IWidgetModule
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class ThemiaProviderAttribute(string id, Type module) : Attribute;   // module: IProviderModule

public sealed record WidgetDescriptor(
    WidgetId Id,
    Type ConfigType, Func<WidgetConfig> CreateDefault, IJsonTypeInfoResolver Json,  // 4.6
    LocalText Label, LocalText Description, string Glyph,                           // catalogue, picker
    Func<WidgetConfig, WidgetSizing> Sizing,   // its sizes from its config (section 17; was DefaultWidth/Height)
    AddPlacement Add,                          // the add menu shelf (closed SDK enum) and an order key
    IReadOnlyList<LocalText> Keywords,         // search ([S-943])
    IReadOnlyList<ProviderId> Providers,       // search by service name, the provider-gone screen
    WidgetTraits Traits,                       // HasItems, OneReadout, StartsTransparent, NeverJoins, Experimental (flags)
    StringTable Strings);                      // its own table: completeness tests, settings search

public interface IProviderModule
{
    ProviderId Id { get; }
    LocalText Label { get; }
    ServiceDescriptor? Service { get; }        // a kit service (5.7); null for a host provider
    ProviderSignIn SignIn { get; }             // the auth members ⚙ › Accounts offers
    IReadOnlyList<FeatureId> Features { get; } // what widgets may ask of its accounts
    CadenceRow? Cadence { get; }               // the Refresh line of its widgets' pages ([S-20660])
    string? BuildSecret { get; }               // the key in THEMIA_CLIENT_SECRETS, when BuildTime
    StringTable Strings { get; }
}

// Themia.Sdk.WinUI
public interface IWidgetModule
{
    WidgetDescriptor Descriptor { get; }
    FrameworkElement CreateView(IWidgetHost host);                                  // implements IWidgetView & co
    void MenuLines(WidgetMenuLines menu, WidgetConfig config) { }                    // its options on the properties menu (section 15)
}
```

Behaviour the host asks of a widget stays on its **config**, as section 5.6 already does for
`IKitConfig`: `ISetupRule` (what `WidgetSetup.Needed` and `WidgetLiveness` ask), `IInterests`
(what `SyncInterests` collects), `IStyled` ([S-6000]..[S-6010], unchanged), `IShownSettings<T>`,
`Repair`. The host reads them off the instance, so no host switch grows per widget.

`IWidgetHost` is what a view may ask of the host instead of the static `AppServices` it reads today:
the shared `Ticker` and dispatcher, `Launcher` (`ShellLauncher`, the one place that opens
anything), `Accounts` (a read-only view of signed-in accounts and `ShowAccounts`), `Services` (the
`ServiceSync` source of section 6.5), `Notices`, `Clipboard`, `PlaceSearch`, `Links` and the
`IWidgetSurface`. A module that owns a service shared by its instances (RSS's feeds, the alarms)
declares an `IModuleService` the host creates once, on first use, and disposes at exit, so
"share services between widget instances" holds without a static.

### 4.4 Discovery at build time

- **Glob project references.** `Themia.App.csproj` (and the module test host, 4.9) reference
  `..\Widgets\*\*.csproj` and `..\Providers\*\*.csproj`, one folder level deep. A new folder is in
  the next build.
- **A registry generator.** `Themia.Modules.Generator` (Roslyn incremental generator,
  `netstandard2.0`, referenced as an analyzer, nothing ships) reads the assembly-level
  `[ThemiaWidget]`/`[ThemiaProvider]` attributes of every referenced assembly, and checks at build
  time: the id's shape (THEMIAMOD001), that no id is declared twice (002), that the type is public,
  non-abstract, implements its contract and has a public parameterless constructor (003), that
  the id is the project's suffix in camelCase (004, `Themia.Widget.WeatherNow` declares
  `weatherNow`), and that the hosting compilation declares no module itself (005: since the last
  widget left the app, 2026-10-18, it no longer reads its own attributes; Core keeps the host's own
  providers). It emits `ModuleRegistry` with one `new M()` per module in id order, plus the id
  lists. Static construction means Native AOT sees and keeps every module type: no reflection, no
  runtime loading, nothing to root by hand.
- **Shared csproj boilerplate.** `src/Widgets/Directory.Build.props` and
  `src/Providers/Directory.Build.props` set the target framework, `UseWinUI` (widgets), the
  package and SDK references, the strings generator with `ThemiaStringsEnum` defaulting to
  `<Suffix>Str`, remove `Tests\**` from the module's compile, compile `Preview\**` in Debug only,
  copy `Fixtures\**` into Debug builds only, and treat `SPEC.md` as a plain item. A module csproj is
  `<Project Sdk="Microsoft.NET.Sdk" />` plus its provider references.
- **Rejected: `[ModuleInitializer]` self-registration.** The spike measured it: under CoreCLR (every
  Debug build, F5, the test runner) a module's initializer did not run until the host touched the
  module ("initializers before touching the registry: []"); under Native AOT the same initializers
  ran eagerly at startup. Debug would see no modules and the shipped build all of them: two
  behaviours, rejected. **Rejected too:** loading plugin assemblies at run time (no
  `AssemblyLoadContext` under Native AOT, and nothing to distribute separately anyway), reflection
  scanning (trimmed away), and a hand-kept list (a main-code edit per module).

### 4.5 Ids: closed sets without enums

An enum in Core cannot be extended by another assembly, so the closed sets become ids:
`WidgetId`, `ProviderId`, `FeatureId` and `CadenceId`, each a `readonly record struct` over a
string in the SDK, with its own JSON converter. The set stays closed: the generator fixes it at
build time (and rejects bad or duplicate ids), and at run time the host installs the registry
(`ModuleCatalog.Install`) before anything is read, so every id from a file, the clipboard, a
drag or a command line is validated against the modules compiled in. Ids are camelCase and equal
to today's JSON discriminators (`clock`, `weatherNow`, `rss`), so state files keep their shape.

- **One id per widget, everywhere:** the config's discriminator in `state.json`, `--render widget
  <id>`, the module's strings enum, its SPEC fragment, the showcase view.
- **`WidgetKind` goes.** It has 1,095 references in 134 files today; most are per-kind switches and
  tables that become descriptor data (`WidgetCatalog.All` and `CreateView`, `CreateDefault`,
  `AddTree`, `WidgetKeywords`, `ItemKinds`, `ContentAlignment`, `CanHaveHeader`, `WidgetSetup`,
  `SyncInterests`, the settings dispatch). `WidgetInstance.Kind` goes too: the config's
  discriminator *is* the kind, so the mismatch the store checks for today cannot happen. Host code
  never names a particular widget; a source scan of Core and the app for widget id literals has an
  allow list that ends empty.
- **An unknown id on load** (a settings file exported from a build with a module this one lacks, a
  hand edit) is **dropped** with a logged notice (Q15, decided): the widget leaves its view, the
  rest of the document loads, the log names the id and the view, and the next save no longer holds
  it. No placeholder card, no raw JSON kept. This is a deliberate exception to `CLAUDE.md`'s "never
  delete user data on a recoverable error": a widget whose code is not in this build is not a
  recoverable error (nothing this build can do brings it back), so it is treated like any other
  closed-set value the build does not know. `SPEC.md` states it in the store's section when the
  behaviour lands (M2: [S-6908], done). A known id with a broken config is repaired by its module to the default
  and logged, as today. The spike confirmed what has to change for that: System.Text.Json rejects
  an unknown discriminator for the whole document ("Read unrecognized type discriminator id
  'nope'"), so the store reads `widgets[]` element by element.
- **Providers.** `AccountProvider` becomes `ProviderId`. `AccountFeatures` becomes a set of
  `FeatureId`: the host's own features (`mail`, `calendar`, `contacts`, `tasks`) are SDK
  constants, a kit service's feature is its provider's id (one feature per kit service, section
  5.7). `UpdateSource` becomes the providers' `CadenceRow`s (plus the host's own rows for
  weather, markets and feeds while those are host sources), and `AppPreferences.Refresh` a map
  keyed by `CadenceId`, repaired to the row's default when an entry is missing. The offline
  store's service shelves are keyed by provider id under the one `service` kind (section 6.5); no
  shelf kind per provider. ⚙ › Accounts lists the registered providers that have sign-in
  members (`ServiceSignIn`, generic). Build-time secrets are looked up by the provider's
  `BuildSecret` key in `THEMIA_CLIENT_SECRETS` (section 5.7).
- **Microsoft and Google** become provider modules (`Themia.Provider.Microsoft`, `.Google`) once
  their sign-in runs on descriptors (section 11, step 11). Their mail, calendar, contacts and tasks
  sources stay host code and are keyed by `FeatureId`, not by provider.

### 4.6 JSON across assemblies

Each module has its own source-generated `JsonSerializerContext` with the host's options
(camelCase, `WhenWritingNull`; a conformance test asserts them). The host builds the state options
once, after the registry is installed:

```csharp
var options = new JsonSerializerOptions(AppStateJsonContext.Default.Options)
{
    TypeInfoResolver = JsonTypeInfoResolver.Combine([AppStateJsonContext.Default, .. moduleContexts])
        .WithAddedModifier(info =>
        {
            if (info.Type == typeof(WidgetConfig) && info.PolymorphismOptions is { } union)
            {
                foreach (var m in widgets)
                    union.DerivedTypes.Add(new JsonDerivedType(m.ConfigType, m.Id.Value));
            }
        }),
};
```

The `[JsonDerivedType]` list on `WidgetConfig` and the configs in `AppStateJsonContext` go; every
config, built-in ones included, joins the union this way (one path). Resolver combination,
contract modifiers and `JsonDerivedType(Type, string)` are AOT-safe: the spike's AOT publish had no
IL warnings, and the AOT executable round-tripped a built-in `ClockConfig` and a module's
`HelloConfig` through these options. One trap the spike hit: a module config's `Kind` override
without `[JsonIgnore]` fails at run time ("contains property 'kind' that conflicts with an existing
metadata property name"); the SDK base class seals the id property as ignored so no module can
repeat it. Whatever else a module persists (a provider's replica in its service shelf, a module
store) goes through the module's own context; the host serialises a module type only through the
combined options.

### 4.7 Localization per module

- The strings generator gains a module mode: a module's `Localization/Locales/<code>.json` (and
  area folders) become `public enum <Name>Str` in the module's namespace, its table class and
  `Text()`/`Format()`/`Plural()` extensions over `Strings.Current`. Spike-proven in Debug and under
  AOT with the generator reading two MSBuild properties (`ThemiaStringsEnum`, `RootNamespace`). The
  real build reuses the host's lookup (fallback to English, plural rules, the missing-key note)
  through a public SDK `StringTable`, so a module's strings behave exactly like `Str`.
- `LocalText` (a `StringTable` and an id) is how a descriptor hands its label, description and
  keywords to the host (catalogue, picker, search, settings search) without the host knowing the
  module's enum.
- The rules of [S-1105], [S-1106] and [S-1112] (every key in 40 languages or `$englishOnly`,
  placeholders and plurals match) run per module over its `StringTable`, in the module test host.
- Each module owns its keys; tables never mix, so no key prefix rule is needed.

### 4.8 Views, XAML and settings in a WinUI library

- **Code-only views** (all widgets but Clock) live in the module's WinUI class library.
  Spike-proven: drawn by `--render widget hello` in Debug and from the AOT executable.
- **XAML in a module** works too: a `UserControl` compiled in a module library landed as
  `Themia.Widget.Bye\ByeBadge.xbf`, the existing `PublishCompiledXaml` glob copied it, and it drew in
  Debug and from the AOT executable. The MSIX package builds with a module library in it (M3:
  `package.ps1` puts a module's `.pri` (then Year progress's, since removed) beside `resources.pri`, as it does the
  toolkit's); installing it and a XAML module in it are a manual pass. Clock can move as it is.
- **A widget's options** come from `IWidgetModule.MenuLines` over a `WidgetMenuLines` (section 15);
  there is no widget settings page (it went 2026-10-19, [S-6536]).
- **Glyphs** moves to `Themia.Sdk.WinUI`. A module whose glyph is not there declares its own code
  point constant in its project instead of editing `Glyphs`; the menu-art rule applies to it as to
  any glyph.
- **Preview states** (`IWidgetPreviewState`, section 6.7) live in the module's `Preview/` folder,
  compiled in Debug only by the shared props; the gallery finds a module by its id. The widget's
  **sample** (`IWidgetSample`, section 6.8) lives in `Samples/` and ships.

### 4.9 Tests

- **One module test host**, `tests/Themia.Modules.Tests` (`net10.0-windows`, xUnit), references
  every module by the same globs as the app, compiles every module's own tests
  (`<Compile Include="..\..\src\Widgets\*\Tests\**\*.cs" />`, the same for providers), and runs the
  registry generator. So a module keeps its tests in its folder (`Tests/`), one test run
  covers all modules, and the conformance tests iterate exactly the modules that ship. Adding a
  module adds no test project. Spike: the host ran a module's own tests and three registry
  theories (7 passed); pure types of a WinUI library load in the test process without the Windows
  App SDK bootstrap.
- **Host conformance over the registry** (in that host): every module has an English label and
  description; its default config is its `ConfigType` and round-trips through the state options
  with its id as discriminator; its strings are complete or `$englishOnly`; it has a `SPEC.md`
  whose tags are in its block and each has a test `S<tag>_...` or a "Needs a manual pass" line; its
  glyph is set; its add-menu shelf exists; the providers it names are registered and the feature
  its config needs is offered by one; its csproj references only the SDK, `Themia.Sdk.WinUI` and
  providers; `Traits.HasItems` matches whether its view paints items (today's [S-6570] scan, per
  project) and `Traits.Aligns` whether it implements `IWidgetAligned` ([S-6581]); its view's
  `Detach` is idempotent (where the test host can build a view, else the render checklist).
- `tests/Themia.Core.Tests` stays for Core and the SDK's rules.

### 4.10 SPEC fragments

Every module carries `SPEC.md` in its folder: its section, its own tag block (`[S-7100]..[S-7199]`
for GitHub, and so on), its owning files, its tests and what needs a manual pass. The root
`SPEC.md` keeps the host's sections and says once that module sections live in
`src/Widgets/*/SPEC.md` and `src/Providers/*/SPEC.md`. A test fails on a tag used twice across all
SPEC files and on a module without a `SPEC.md`. The scaffolder picks the next free hundred across
all files.

### 4.11 The spike (2026-10-17)

A throwaway worktree at `945c980` (detached, removed afterwards; nothing of it is committed) built
the smallest end-to-end proof: `Themia.Sdk` (contracts; in the spike it sat *above* Core for
`WidgetConfig` and `Str`, the design puts it below), `Themia.Sdk.WinUI`, `Themia.Widget.Hello`
(code-only view, config, JSON context, one locale file), `Themia.Provider.Hello` (descriptor only),
the glob references and the registry generator in the app, `StateJson.Build` in Core, and a debug
render path. The widget card was bypassed (a bare card): the card needs `WidgetKind` to become an
id first, which is the large mechanical step of section 11, not a feasibility question.

| Check | Command | Result |
|---|---|---|
| Debug build, warnings as errors | `dotnet build src/Themia.App/Themia.App.csproj -c Debug --artifacts-path …` | pass, 0 warnings |
| Registry and JSON (JIT) | `Themia.exe --list-modules` | widgets `[hello]`, providers `[hello]`; `ClockConfig` and `HelloConfig` round-trip; unknown discriminator: `JsonException` |
| Module widget render (JIT) | `Themia.exe --render widget hello out.png` | drawn: the module's own string, its provider's host name |
| Built-in render unaffected | `--render widget Clock out.png 280 140` | drawn |
| Release AOT publish | `scripts/publish.ps1` (IlcTreatWarningsAsErrors) | pass, 0 warnings, 48.6 MB; 48.7 MB with the registry rooted from Release code |
| Debug AOT publish, then run | `publish.ps1 -Configuration Debug`, the published `Themia.exe --list-modules` and `--render widget hello` | pass, 0 warnings; registry, JSON round trip and render all work in the native binary |
| A second module by folder only | copy to `Themia.Widget.Bye`, rebuild | registry `[bye, hello]` with no edit outside the folder |
| Build-time id checks | id `hello` twice; id `Bye_1` | `THEMIAMOD002`, `THEMIAMOD001` (beside a misleading `WMC9999` XAML-pass error the failed compile causes) |
| XAML in a module | `ByeBadge.xaml` in the module | drawn in Debug and from the AOT executable |
| Module initializers | probe before touching the registry | CoreCLR: none ran; AOT: all ran at startup (4.4) |
| Module test host | `dotnet test tests/Themia.Modules.Tests` | 7 passed |
| Core tests touched by the generator change | `dotnet test … --filter Locali\|Store\|Strings` | 569 passed |

Found on the way: the module config `kind` conflict (4.6); the generator's errors arrive with
XAML-compiler noise; and an old quirk unrelated to modules, `PublishCompiledXaml` globbing
`$(OutDir)**\*.xbf` also copies a previous `publish\` folder into `publish\publish\` on the second
publish (harmless, to be fixed in its own commit).

### 4.12 What "no change to main code" means

Adding a widget or a provider is creating its folder; the build, the registry, the JSON union,
the catalogue, the add menu, search, settings, ⚙ › Accounts, the cadence rows, the strings,
the tests and the SPEC index all pick it up. What is left outside the folder, and why:

1. **`Themia.slnx`** does not glob. Build, test and publish do not read it; the scaffolder adds one
   line so the project shows in an IDE.
2. **A Windows capability** a module needs that `Package.appxmanifest` lacks (none of the kit
   services needs one; the app is full trust) is a host change, reviewed as such.
3. **`THIRD-PARTY-NOTICES.md`** when a module bundles third-party files: the module keeps a
   `NOTICES.md` and the notices test collects the fragments (the root file is generated from them
   in the commit that adds this test).
4. **A build secret** (`todoist=` in `THEMIA_CLIENT_SECRETS`) is build environment, not source.
5. **SDK gaps** by design: a new strategy member, UI part or host service is an SDK change first.

### 4.13 What stays host code

The shell (surfaces, cards, edit mode, the properties panel, the edit bar's menus, the picker),
the generic service host (`ServiceSync`, `ServiceClient`, `ServiceSignIn`), the account and offline
stores, the mail, calendar, contacts and tasks sources of the host providers, the registry and
`ModuleCatalog`. None of it names a module.

## 5. SDK parts (pure)

All in `src/Themia.Sdk/Kit/` (namespace `Themia.Sdk.Kit`) unless noted: the SDK of section 4.2, so
every widget and provider project can use them. Pure, no UI types, tested in
`tests/Themia.Core.Tests/Kit*Tests.cs`.

### 5.1 The item

```csharp
/// One row's worth of a service's data, already validated and cut to its bounds.
public sealed record KitItem(
    string Id,                       // stable across refreshes: the cursor, hover and menus follow it
    string Title,                    // never markup; empty -> the spec's "Untitled" sentence
    string? Subtitle = null,         // one line: repository, sender, list name
    string? Preview = null,          // wraps to the plan's PreviewLines
    KitLead Lead = default,          // what leads the row
    KitWhen? When = null,            // drawn per KitTime
    KitTone Tone = KitTone.Neutral,  // the row's accent: unread, failing check, overdue
    bool Emphasis = false,           // unread / needs you: BodyStrong title
    IReadOnlyList<KitBadge>? Badges = null,
    Uri? Link = null,                // the primary open target; https, on one of the descriptor's WebHosts
    KitGroup? Group = null);         // group; its heading is drawn by the kit

public readonly record struct KitLead(KitLeadKind Kind, string? Value = null, KitTone Tone = KitTone.Neutral);
public enum KitLeadKind { None, Icon, Initials, SiteIcon, StatusDot, Avatar }   // Icon value is a KitIcon name
public readonly record struct KitBadge(string Text, KitTone Tone = KitTone.Neutral);  // "Draft", "3", a label
public enum KitTone { Neutral, Accent, Success, Caution, Critical }               // -> theme brushes in App
public enum KitTime { None, Age, Clock, Date, Due }                               // via LocaleFormat only

/// An instant, or a day without a time (a Todoist or Linear due date, an all-day event).
/// A day is never turned into midnight UTC: "due today" must not move with the time zone.
public readonly record struct KitWhen(DateTimeOffset? At, DateOnly? Day);

/// A group: a day (heading "Today", "Tomorrow", "Mon 20 Oct" via LocaleFormat) or a named key
/// whose heading the rules give (a repository, a project, a cycle).
public readonly record struct KitGroup(string Key, string? Heading = null, DateOnly? Day = null);

/// One answer of a source: the items, the optional summary line of a KitSpec with Summary, and,
/// when the items are empty for a reason the rules know ("No active cycle"), which of the
/// widget's own sentences says so instead of the spec's plain empty sentence.
public sealed record KitPage(IReadOnlyList<KitItem> Items, KitSummary? Summary = null, Str? EmptySentence = null);

/// The line above the list: "Cycle 42 · ends Fri", "main · checks passing". Fraction draws the
/// thin progress band under it (cycle progress, a milestone); never a control.
public sealed record KitSummary(string Text, string? Detail = null, double? Fraction = null, KitTone Tone = KitTone.Neutral);
```

Rules (each a test): an item without an id is dropped at the boundary, ids are unique within a
list, strings are cut to their bounds, a link that `LaunchTargets.Classify` would not open or whose
host is not one of the service descriptor's `WebHosts` is dropped (the row stays, without open
actions), a `KitWhen` holds exactly one of `At` and `Day`, a `Fraction` is clamped to 0..1 and
NaN is dropped, counts are written by one formatter (`KitText.Count`: 999, 1.2k, 12k, 3.4M, in the
language's digits). Service markup in titles (Todoist's Markdown links, GitHub's backticks) is
reduced to plain text by the service's rules, never rendered.

`KitIcon` is a closed Core enum of the glyphs kit items may lead with (pull request, issue, commit,
check passed, check failed, comment, review, release, mail, task, event, feed, ...). App maps each
member to a `Glyphs` entry in one switch; a source-scan test fails when a member has no mapping.
Core never carries code points.

### 5.2 Typed actions

```csharp
public enum KitActionKind
{
    Open,        // the item's Link; the primary action unless the spec names another
    OpenTo,      // "<verb> on <Service>": a web page where the user does what Themia will not
    CopyLink,    // the Link to the clipboard
    CopyText,    // a named text (a SHA, an issue number, an address)
    Toggle,      // a local state flip owned by the widget (a task's tick); never a service write
    Rename,      // F2; only for a widget with local items (Tasks, a local list)
    Delete,      // Delete; danger; only for local items or a queued change the widget owns
    Refresh,     // the widget's sources now
}

public sealed record KitAction(
    KitActionKind Kind,
    Str Label,                       // "Open", "Merge on GitHub", "Copy commit SHA"
    KitIcon Icon = KitIcon.Default,  // Default -> the kind's own glyph
    Uri? Target = null,              // Open, OpenTo: validated https
    string? Text = null,             // CopyText
    bool Disabled = false,
    string? Id = null);              // Toggle/Rename/Delete: which handler of the view runs
```

`KitMenu.Lines(item, actions)` (Core, tested) turns an item's actions into ordered menu lines, and
App's `KitMenu.Entries` turns those into `ItemMenuEntry`s. Nothing else builds a kit item menu.

| Kind | Menu place | Icon row ([S-1740]) | Shortcut shown ([S-1753]) | Gesture under the lease |
|---|---|---|---|---|
| Open | first line | no | Enter | double-click, Enter |
| OpenTo | second group, after a separator, in spec order | no | none | none |
| CopyLink, CopyText | copy group | CopyLink is `QuickCommand.Copy` (first copy only) | Ctrl+C for the first | Ctrl+C |
| Toggle | first group, a check line | no (toggles never go to the row) | Space | Space, the lead's own click |
| Rename | edit group | `QuickCommand.Rename` | F2 | F2 |
| Delete | last group | `QuickCommand.Delete`, danger | Delete | Delete |
| Refresh | last line, "Refresh" or "Refresh · updated 4 min ago" | no | none | none |

Menus never change how a widget looks ([S-1746]): there is no `KitActionKind` for a view, sort,
column or "show" switch, so a spec cannot express one. The Menu key and Shift+F10 open the
focused row's menu at the row ([S-1748]); a right-click opens it at the pointer.

Web actions ("open to do X") are how write scope stays out of Themia. A service's rules produce
them from the item: a pull request offers `OpenTo("Review on GitHub", <pr>/files)` and
`OpenTo("Merge on GitHub", <pr>#partial-pull-merging)`, a Linear issue `OpenTo("Change status in
Linear", <issue url>)`, a Todoist task `OpenTo("Complete in Todoist", https://app.todoist.com/app/task/<id>)`.
The label says where the click goes. The target goes through `ShellLauncher` like every other open,
and only to an https address on the descriptor's `WebHosts`. App deep links (`todoist://task?id=`)
are not offered: a custom scheme opens whatever registered it, and the web page reaches the same
place.

### 5.3 One key map

`KitKeys.Decide(WidgetKey key, KitCursor cursor, KitListShape shape) -> KitKeyResult` is the one
list key map, built on `ListKeys.Decide` (which already names the commands) with `ItemCursor`'s
Left/Right for columns. The two disagree on Up with no cursor (first or last item); the kit keeps
`ListKeys`' answer (the first item), which six widgets already use, and RSS's keyboard change is a
tagged SPEC line of its own when RSS migrates (no pixel changes). Up/Down (and Left/Right across columns), PgUp/PgDn, Home/End move; Enter
runs the primary action; Space a `Toggle`; F2 `Rename`; Delete `Delete`; Ctrl+C the first copy;
Menu opens the menu; Escape drops the cursor ([S-813]). With `Overflow = Page`, Left/Right and
PgUp/PgDn page instead ([S-3624]). Optional type-ahead goes through the existing `TypeAhead`.

### 5.4 The plan

A kit list states its rows (`IKitRows`, section 17.3): how many, how many lines each, and in a table
which columns. `KitPlanner.Plan(area, spec, choices)` turns them, the spec's optional fields and the
user's choices into one `KitPlan` (its look, columns, lines, lead, subtitle, preview, time, badges, a
table's columns at their widths), the same at every size of the list's range: the box only gives the
columns their widths. Rows are the family's Row block (16.2); more items than rows scroll inside them.
Concise first ([S-666]): no field adds a control, a detail pane, a counts footer or another widget's
job. (The disclosure ladder that once lived here, `KitLadder` over `Disclosure`, is gone: SPEC [S-11800].)

### 5.5 Screens: the one state machine

```csharp
public enum KitScreenKind
{
    Items,            // draw the list (possibly with a problem in the header)
    Loading,          // nothing held yet, a fetch is out
    Empty,            // the source answered with nothing: the spec's own sentence ("No reviews waiting")
    NoMatch,          // a filter left nothing: "No pull requests match these filters"
    AccountsGone,     // the widget names accounts and none is signed in any more -> Accounts link
    SignInRequired,   // every account it reads needs signing in again -> Accounts link
    Forbidden,        // signed in, the service refused this data (scope, SSO) -> Accounts link
    Problem,          // nothing held and the last attempt failed: FetchState.Message(status) + detail
}

public sealed record KitScreen(KitScreenKind Kind, string? Sentence, bool OffersAccounts, bool OffersGrant, IReadOnlyList<string> HeaderProblems);

public static class KitScreens
{
    public static KitScreen Decide(
        IReadOnlyList<KitAccount> signedIn, IReadOnlyList<string> chosen,
        IReadOnlyList<KitOutcome> outcomes, int itemCount, bool filtered, DateTimeOffset now);
}

public sealed record KitOutcome(string Owner, FetchStatus Status, KitAccountState Account, string? Detail,
    DateTimeOffset? HeldAt, DateTimeOffset? RetryAt);
public enum KitAccountState { Ok, Gone, SignInRequired, Forbidden }
```

It is `MailScreens.Decide` and `SyncProblem` generalised: one decision for every kit widget, so
"no account at all" (the card's Set up, [S-1861]), "account gone", "sign in again", loading,
offline, rate limited (with the time it will ask again) and empty each have exactly one look and
one sentence. Views never see an `AccountError`, an HTTP status or a GraphQL error code.

**The one failure vocabulary.** `FetchStatus` gains the three members the inventory found folded
away: `SignInRequired` (401 after the one renewal, a revoked grant, a GraphQL authentication
code), `Forbidden` (403 that is not a throttle, a missing scope, SSO not authorised, a GraphQL
forbidden code) and `NotFound` (404: a repository renamed, a project deleted; not retried on the
normal cadence, held like a refusal). `AccountException.ToFetchStatus` maps to them instead of
`NotConfigured`/`BadResponse`, and `FetchState.Message` has one sentence each. Every service's
answer reaches this vocabulary through exactly one function, `ServiceFailures.Classify(descriptor,
reply)` (section 5.7), so an HTTP 400 carrying Linear's `RATELIMITED` and a GitHub 403 with
`x-ratelimit-remaining: 0` are both `RateLimited` with a `RetryAt`, and nothing downstream knows
which service it was. `KitAccountState` is derived from the status (`SignInRequired` and
`Forbidden` name the account; `Gone` comes from the account list, not a reply).

**The one stale rule** (`KitFreshness`, built on `SyncFreshness`): while a stored copy is on screen
and the last attempt for some owner failed, the header shows the problem glyph, and its tooltip has
one line per owner and problem, folded as [S-2664] folds them: `"Work: No network · updated Mon
10:42"` (`SyncFreshness.Stamp`). The card menu's Refresh line says the age ("Refresh · updated 4 min
ago", as Mail does). The age itself is never drawn in the header in the caution colour any more.
This is a behaviour change for Mail, Tasks, RSS, Weather and Stocks and ships as its own SPEC
change after the migrations (section 11, step 7; decided, Q3).

### 5.6 The config contract

```csharp
/// A widget built on the kit. Implemented by its config, discovered by the shared rules,
/// so a new kit widget adds no line to WidgetSetup, SyncInterests or the settings dispatch.
public interface IKitConfig
{
    /// What it reads: the feature it needs (null for a web source without accounts). A kit
    /// service's feature is its provider's id (section 4.5).
    FeatureId? Needs { get; }

    /// False while it has nothing to read (no repository, no query): the card's Set up ([S-1860]).
    bool Configured { get; }

    /// The chosen accounts; empty is "every account offering Needs" ([S-623] in the old GitHub section, Mail's [S-549]).
    IReadOnlyList<string> AccountIds { get; }

    /// What the background sync keeps fresh for it ([S-2608]); null when not configured.
    KitInterest? Interest(RefreshPreferences refresh);

    /// The fields the user may turn on or off (IShownSettings<KitShow> drives the page's rows).
    KitShow Shows { get; }
}
```

`WidgetSetup.Needed` gains one arm (`IKitConfig kit => !kit.Configured || (kit.Needs is { } need
&& Lacks(signedIn, need))`), and `SyncInterests.From` one loop over `IKitConfig` configs that
collects `KitInterest`s; neither grows per kind again (and with section 4, neither names a kind
at all: non-kit widgets answer through `ISetupRule` and `IInterests` on their configs). Styles stay `IStyled` exactly as
[S-6000]..[S-6010] say; a kit style is a different `KitSpec` (row looks, columns), never a second
setting.

### 5.7 The service layer (SDK): a descriptor choosing typed strategies

**Principle.** The kit's service code knows *strategies*, never *services*. Everything a service
does differently on the wire (how it is asked, paged, signed into, throttled, how it fails, how it
says "nothing changed") is one member of a closed set below, and the service's
`ServiceDescriptor` picks members and fills in their parameters: header names, endpoints, scopes,
codes. The descriptor is data (a `static readonly` record in the service's folder, no virtual
methods, no callbacks). What cannot be data (building an address from a query, mapping a wire
shape to `KitItem`s) is the service's rules, pure functions with fixed signatures the kit calls.
Every strategy is AOT-clean: JSON through the service's own source-generated context, GraphQL
documents as `const string`s, no reflection, no `dynamic`, no runtime schema.

Shared code lives in `src/Themia.Sdk/Services/` (namespace `Themia.Sdk.Services`); each service
is a provider project, `src/Providers/Themia.Provider.<Service>/` (section 4). Sign-in is the one part shared with the non-kit
providers: Microsoft and Google get a `ProviderSignIn` entry (the descriptor's `SignIn` list and
token header, nothing else) when their sign-in moves onto `ServiceSignIn` (section 11, step 11);
their data paths are not kit services and stay as they are.

#### The descriptor

```csharp
public sealed record ServiceDescriptor(
    ProviderId Provider,                         // the provider module's id (section 4.5)
    FeatureId Feature,                           // what widgets ask for ([S-502]); the provider's id for a kit service
    CadenceRow Cadence,                          // the Refresh line of its widgets' pages ([S-20660])
    TransportKind Transport,                     // RestJson | GraphQL | FormPost
    Uri ApiRoot,                                 // https; the GraphQL endpoint for GraphQL
    ApiRootRule Root,                            // Fixed | PerAccount (an Enterprise server, Q6)
    ProviderSignIn SignIn,                       // ServiceAuth members in the order ⚙ › Accounts offers
                                                 // them, and the default TokenScheme (Bearer | Raw)
    IReadOnlyList<HeaderPin> Pinned,             // Accept, an API version; never a credential
    RateLimitScheme Limits,
    ErrorScheme Errors,
    FreshnessHints Freshness,                    // the default; a query may narrow it
    AnonymousRule Anonymous,                     // None | PublicReads(TimeSpan floor)
    int MaxPages, int ItemBound,                 // the hard bounds of any one answer
    IReadOnlyList<string> WebHosts,              // hosts an item link or OpenTo may name
    TimeSpan IdleFloor);                         // the shortest cadence the service's budget allows
```

The descriptor is the provider module's `Service` (section 4.3); the host finds it through the
generated registry, so there is no `ServiceDescriptors.For` switch and no provider table to edit.
`AccountProviders` (labels, wire names, features) becomes a view over the registered providers.

#### Strategy sets

**Transport** (`TransportKind`, service-level):

| Member | Request | Answer | Who uses it |
|---|---|---|---|
| `RestJson` | GET (conditional headers when held) to a rules-built address | the body is the wire type, parsed with the service's `JsonTypeInfo<T>` | GitHub, Todoist REST |
| `GraphQL` | POST `application/json` `{"query": <const>, "variables": {...}}` to `ApiRoot`; the body is serialised by the rules through the service's context (`GraphQLRequest<TVars>`) | `GraphQLResponse<TData>` (`data`, `errors[]` with `message`, `path`, `extensions.code`); `errors` go to the `ErrorScheme`, `data` to the rules; **partial data** (a 200 with both) is used when the list's own path is present, and the errors are logged once and become the outcome's `Detail` | Linear |
| `FormPost` | POST `application/x-www-form-urlencoded` with rules-built fields (`sync_token`, `resource_types` as a JSON array string) | as `RestJson` | Todoist Sync (Q12: decided) |

A transport owns only the envelope: content type, how a body is framed, where errors live. It
never reads a service field by name.

**Paging** (`PagingKind`, per query, because one service mixes them):

| Member | Next page | Where the cursor comes from | Who uses it |
|---|---|---|---|
| `None` | never | | a single resource, a summary query |
| `LinkHeader` | the `rel="next"` address of RFC 8288 `Link` (`LinkPaging.Next`): https only, same host as the request, at most `MaxPages` | the reply's headers | GitHub REST |
| `BodyCursor` | the same request with the cursor set (a query parameter for REST, a variable such as `after` for GraphQL) | the rules' map returns it (`endCursor` while `hasNextPage`; Todoist `next_cursor` until null) | Linear `pageInfo`, Todoist `results`/`next_cursor` |
| `PageToken` | as `BodyCursor`, parameter named by the query | `nextPageToken` from the map | Google style; no kit service yet, kept because it is the same code as `BodyCursor` with another name |
| `OffsetLimit` | `offset += limit` until a short page | counted by the pager | services without cursors |

`ServicePager.Next(paging, request, reply, chunk, heldCount, bound)` is the one loop: it stops at
the widget's count, at `MaxPages`, at `ItemBound`, on an empty page, and on a cursor that repeats
(a loop is a bad response, never an endless fetch). Page sizes are the query's (`PageSize`, capped
by the service's documented maximum in the query: GitHub search 100, Linear the GraphQL
`first`; Todoist Sync has no pages).

**Auth** (`ServiceAuth`, a closed set of sealed records; a service lists the ones it offers):

| Member | Flow | Secret | Stored as |
|---|---|---|---|
| `OAuthPkceLoopback(AuthorizeUrl, TokenUrl, ClientId, Scopes, ScopeSeparator, Loopback, ClientSecret, Refresh)` | the existing browser flow ([S-1780]..[S-1784]): system browser, loopback listener, `state`, PKCE S256 | `ClientSecret = None` (Microsoft, Linear), or `BuildTime` (Google, a confidential Todoist app): read from `BuildSecrets.ClientSecret(Provider)`, never in source | `OAuthRefresh` (or `Token` when the service issues no refresh token) |
| `OAuthDeviceCode(DeviceUrl, TokenUrl, ClientId, Scopes, ScopeSeparator, Refresh, GrantPage)` | RFC 8628: show `user_code` and open `verification_uri`; poll at `interval`, +5 s on `slow_down`, stop on `expired_token`/`access_denied` (`DeviceCodeSession` restored from `e09beef^`) | none | `Token`, or `OAuthRefresh` when the answer carries a refresh token |
| `PastedToken(TokenPage, Shape, Scheme)` | the user creates a token on the service's page (`TokenPage`, opened from ⚙ › Accounts) and pastes it; validated by `Shape` (length, alphabet) and then by the identity request | none | `Token`, DPAPI-sealed through `Secrets` like every secret |
| `Anonymous` | no sign-in; only where `AnonymousRule.PublicReads` | none | no account; entries keyed by `anonymous` |

Parameters that differ between services and are data, not code:

- `ScopeSeparator`: space (RFC 6749; GitHub, Microsoft, Google) or comma (Linear, Todoist).
- `LoopbackRule(Host, Path, Port)`: `Host` is `Localhost` (Microsoft matches only that) or
  `Loopback4` (`127.0.0.1`, Google, GitHub); `Port` is `Any` (the provider ignores the port of a
  registered loopback redirect: Microsoft, Google, GitHub) or `Fixed(ports)` (the provider matches
  the registered URI exactly: the listener tries the listed ports in order and the registration
  lists the same ports). The listener is the existing raw-socket one; it gains the port list.
- `RefreshRule(Rotates, ReuseGrace)`: a rotating refresh token (Linear, Todoist, GitHub expiring
  tokens, Microsoft) is persisted atomically **before** the new access token is used, inside the
  existing single-flight refresh; a test drives "refresh answered, write failed" and asserts the
  old pair is not reused after the grace (Todoist revokes every token of the user and app on reuse
  outside its 60 s grace).
- `TokenScheme`: `Bearer` sends `Authorization: Bearer <t>`; `Raw` sends `Authorization: <t>`
  (Linear personal API keys). Chosen per auth member, because Linear's OAuth tokens are Bearer and
  its API keys are not; the descriptor's `TokenHeader` is the default.
- `GrantPage`: where the user widens what an account may read, when the service grants access per
  resource rather than per scope (a GitHub App is *installed* on chosen organisations and
  repositories: `https://github.com/apps/<slug>/installations/new`). ⚙ › Accounts shows it
  under the account, and a `Forbidden` or `NotFound` screen of that provider offers it beside the
  Accounts link (`KitScreen.OffersGrant`). Null for scope-based services.
- The identity request: every service has one query (`<Service>Queries.Identity`) whose map
  returns the account id and display name. It runs after every sign-in and on a pasted token
  before it is stored (a token that fails it is not saved).

Sign-in is one App class, `ServiceSignIn`, with one method per auth member; ⚙ › Accounts lists
the providers and, under each, the members of its `SignIn` list (a device-code panel, a paste box
with the token page link, a browser button). No provider is named in App sign-in code; the
ternaries of `SignInWithBrowserAsync` go when Microsoft and Google move onto descriptors.

Build-time secrets are generalised once: the csproj target reads one variable,
`THEMIA_CLIENT_SECRETS` (`google=…;todoist=…`), validates each value's alphabet as today, and
generates `BuildSecrets.ClientSecret(string key)`, where the key is the provider module's
`BuildSecret` (section 4.3); the SDK's `ClientSecretRules.Parse` holds the parsing rule and is
tested, and a conformance test fails when a provider says `BuildTime` without a `BuildSecret` key. `THEMIA_GOOGLE_CLIENT_SECRET` is replaced by it (one path; `CLAUDE.md`
and `docs/STORE.md` updated in the same commit). A service whose descriptor says `BuildTime` and
whose secret is absent from the build offers its other sign-in members only, and logs that once.

**Freshness** (`FreshnessHints` flags plus `Incremental`, per query, defaulting to the descriptor):

| Member | What it sends | What a "nothing changed" looks like | Who uses it |
|---|---|---|---|
| `ETag` | `If-None-Match` with the held `ETag` (GET only) | `304`: the held body is reused; a 304 with nothing held is `BadResponse` | GitHub |
| `None` | nothing | every answer is new; the cadence alone keeps it cheap | Linear |
| `Incremental.SyncToken` | the held sync token (`*` for a full read) | a delta: upserts and removals by id (`is_deleted`), merged onto the held replica; a rejected token or `full_sync: true` replaces it; a full read at least daily | Todoist Sync |
| `Incremental.Probe` | a small rules-built probe (the newest `updatedAt` of the set) before the real query | the probe's value is unchanged: the full query is skipped | Linear, only if the complexity budget bites (off by default) |

`LastModified` and a poll-interval header were members in the first draft for GitHub's
notifications; with no notifications widget (Q5) no service uses them, so they are not built (the
kit adds a member when a service needs it, not before).

An "updated since" delta (fetch only items changed after a high-water mark) is **rejected**: an
item that leaves a filtered set (unassigned, moved to another team) never shows up in the delta,
so the stored copy would keep it. Only a service-side sync token or a full re-read is correct.
Conditional bodies are held in memory per `account + request key` (bounded, oldest out); a 304 is
answered from there and never parsed as an empty list.

**Replicas** (`IServiceReplica<TReplica, TWire>`, for `Incremental.SyncToken`): a sync API answers
"what changed in the account", not "the list this widget shows", so the held thing is a typed
replica of the account's data, not a list of items. The provider writes three pure functions: `Merge(TReplica? held,
TWire delta) -> TReplica` (upserts by id, removals by `is_deleted`, a full answer replaces),
`Validate(TReplica) -> TReplica` (on load: bounds, ids once, links re-checked), and, per widget
query, `View(TReplica, TQuery, DateTimeOffset now, TimeZoneInfo zone) -> KitPage` (the filter, the
sort, the groups). One replica entry per account is shared by every widget of that provider; a
widget's list is a view computed from it, never a request of its own. The replica and its sync
token are stored together in the account's sealed `service` shelf (section 6.5), through the
provider's own JSON context.

**Rate limits** (`RateLimitScheme`, service-level, read by the existing `RateLimitRules`, which
loses its GitHub constants):

```csharp
public sealed record RateLimitScheme(
    IReadOnlyList<RateBudget> Budgets,       // each a (limit, remaining, reset) header triple; any spent budget blocks
    ResetUnit Reset,                         // EpochSeconds | EpochMillis | DeltaSeconds
    string? BucketHeader,                    // the reply names its bucket ("x-ratelimit-resource"); null: the request's
    IReadOnlySet<int> ThrottleStatuses,      // statuses that are a throttle when a budget is spent or a wait is named
    IReadOnlySet<int> RetryAfterIgnoredOn);  // statuses whose Retry-After is not a wait (Todoist sends one on 401)

public sealed record RateBudget(string LimitHeader, string RemainingHeader, string ResetHeader);
```

A throttle is known from the headers (`ThrottleStatuses` with a spent budget or a `Retry-After`),
or from the body through the `ErrorScheme` (a GraphQL `RATELIMITED` on an HTTP 400, a Todoist
`retry_after` in `error_extra`, GitHub's "secondary rate limit" message on a 403 with budget left).
The block is per **account and bucket**: every request declares its bucket (`core`, `search`,
`graphql`, `sync-full`, `sync-partial`), the reply's `BucketHeader` confirms it, and a spent search
budget does not stop the core reads. The wait is `Retry-After`, else the bucket's reset, else
`RateLimitRules.DefaultWait`, never past `MaxWait`; the outcome carries it as `RetryAt`. A success
that spent the last request of a budget blocks until its reset too. Header values that do not
parse are absent, never zero. `MaxWait` stays two hours (Todoist's windows are 15 minutes,
GitHub's and Linear's an hour). The Microsoft and Google schemes are `Retry-After` only, which is
what `AccountHttp` honours today; kit requests ask `AccountHttp` for no retries of their own,
because the bucket block is the one retry rule.

**Errors** (`ErrorScheme`, service-level; `ServiceFailures.Classify` is the one mapping):

```csharp
public sealed record ErrorScheme(
    ErrorBodyKind Body,                                // None | GraphQLErrors | JsonCode
    string? CodeField,                                 // JsonCode: the field holding the code ("error_tag")
    IReadOnlyDictionary<string, FetchStatus> Codes,    // "RATELIMITED" -> RateLimited, "UNAUTHORIZED" -> SignInRequired
    IReadOnlyList<MessageRule> Messages,               // a message substring -> status ("secondary rate limit" -> RateLimited)
    string? RetryAfterField);                          // a body field holding seconds to wait ("error_extra.retry_after")
```

Order: transport failure (`Offline`, `Unreachable`, `TimedOut`) → throttle (rate-limit scheme,
then body codes and messages) → body code → status (`401` → `SignInRequired` after the one
renewal `AccountService` already does, `403` → `Forbidden`, `404`/`410` → `NotFound`, `5xx` →
`BadResponse`, other non-2xx → `BadResponse`) → parse (a body the wire type rejects →
`BadResponse`, logged with the first path that failed, never half-built). A GraphQL `200` with
errors and no data at the list's path is classified by its codes like any failure. A code the table
does not know is `BadResponse` and logged once with the code, so a new code is visible rather than
silently read as "empty". To read error bodies, kit requests take the bounded `AccountReply` (status,
headers, body) from `AccountService.SendAsync` instead of its exception for statuses other than
401; token renewal stays in `AccountService`.

#### Per service: what the service writes

```
src/Providers/Themia.Provider.<Service>/
  Themia.Provider.<Service>.csproj   <Project Sdk="Microsoft.NET.Sdk" /> (the shared props do the rest)
  <Service>Provider.cs     [assembly: ThemiaProvider("<id>", typeof(...))] + IProviderModule: label, features,
                           cadence row, sign-in members, build-secret key, Service = the descriptor
  <Service>Descriptor.cs   the ServiceDescriptor: strategies and their parameters (data)
  <Service>Wire.cs         response (and GraphQL variable) shapes + <Service>WireContext ([JsonSerializable] each closed type)
  <Service>Queries.cs      enum <Service>List { ... } + the query record whose Key names everything that changes the
                           answer and never the token; Identity; GraphQL documents as const strings
  <Service>Rules.cs        Build(query, page) -> ServiceRequest; Map(query, wire, now) -> KitChunk (items, next cursor,
                           summary); Actions(item) -> KitAction list; input validation (a repository, a team key);
                           for a replica: Merge, Validate, View
  Localization/Locales/    its strings (the provider's label, its sign-in hints, its rules' sentences)
  Fixtures/                recorded answers, scrubbed (section 6.7)
  Tests/                   its rule tests, compiled into the module test host (section 4.9)
  SPEC.md                  its section and tag block, with the facts and their source URLs
```

```csharp
public sealed record ServiceRequest(HttpVerb Verb, Uri Address, ServiceBody? Body, string Bucket, string Key);
public sealed record ServiceBody(ReadOnlyMemory<byte> Utf8, string ContentType);   // built by the rules through their context
public sealed record KitChunk(IReadOnlyList<KitItem> Items, string? NextCursor, KitSummary? Summary,
    IReadOnlyList<string>? Removed = null, Str? EmptySentence = null);   // Removed: ids a delta deleted (SyncToken only)
public abstract record PageAt { First; Cursor(string Value); Offset(int Value); Address(Uri Next); }   // closed

/// The kit's whole contract with a service's rules: one per query kind, registered in the descriptor's query table.
public interface IServiceQuery<TWire>
{
    PagingKind Paging { get; }
    FreshnessHints Freshness { get; }
    JsonTypeInfo<TWire> Wire { get; }
    IReadOnlyList<ServiceStep> Steps { get; }                    // usually one; see below
    ServiceRequest Build(PageAt page, IReadOnlyDictionary<string, string> fromSteps);
    KitChunk Map(TWire wire, IReadOnlyDictionary<string, string> fromSteps, DateTimeOffset now);
}
```

A query may need values from an earlier request (GitHub: a repository's default branch before its
workflow runs; Todoist: project names for the tasks' `project_id`). `ServiceStep` is that: an
earlier request of the same service, paged and fetched through the same conditional, rate-limit
and error path and held like any entry, whose map yields a table of named strings handed to the
next `Build` and to `Map` (a default branch is a 304 almost always; projects change rarely). At
most three steps; a query that needs more is two widgets.

`KitMerge` (newest first, the same item seen through two accounts once, cut to the count) and the
item rules of section 5.1 apply to every service's chunks; the descriptor's `WebHosts` and
`ItemBound` are enforced there, not in the rules.

#### The rule for "generic enough"

Adding a service may add only:

its provider project, and nothing outside it:

1. its module entry and descriptor (provider id, feature, cadence row, sign-in members, build
   secret key if its descriptor says `BuildTime`);
2. its wire types and JSON context;
3. its rules (request builders, wire → `KitItem`/`KitAction`/`KitSummary` mapping, a replica's
   merge and views, input validation);
4. its queries enum and GraphQL documents;
5. its strings, fixtures, tests and `SPEC.md`.

The only thing outside the folder is the build environment's secret (`todoist=` in
`THEMIA_CLIENT_SECRETS`), which is not source.

If a service needs anything else (a new branch in `ServiceClient`, a header read by name in shared
code, a sign-in screen of its own, a special case in `RateLimitRules`), the kit is wrong: a
strategy member or a parameter is added to the kit first, in its own commit, with tests, and the
service then uses it. A conformance check holds the line (section 9): no file outside
`src/Providers/` (the SDK, Core, the app, `Themia.Sdk.WinUI`) names a kit service (`GitHub`,
`Linear`, `Todoist`, any registered provider id).

Accounts: each service is a provider id with its own feature (one feature per kit service:
widgets ask for the service's data, never the provider; a task service's feature is not `tasks`,
because the Tasks widget would then try to write to it) and `AccountAuth` gains
`Token` (a token without refresh: pasted, or a non-expiring OAuth grant) beside `OAuthRefresh` and
`Password` (the closed sets of [S-500]/[S-502], now ids validated against the registry, section 4.5).

## 6. WinUI parts and the service host

The UI parts (6.1..6.4, 6.6) are in `src/Themia.Sdk.WinUI/Kit/`, so widget projects use them; the
service host (6.5) is in `src/Themia.App/Services/Kit/`, because only the host talks to services.
Non-generic XAML types: a generic class deriving from a WinRT type is a CsWinRT/AOT risk, so
generics stay in the SDK and the WinUI parts take `KitItem`s.

### 6.1 `KitList` (the list part)

*2026-12-23, WR-174: the row heights 28, 40 and 56 and "whole rows only" below are superseded: an item is 30, 40 or 60 and the
card's foot cuts the last one; see section 20.10.*

A `sealed partial class KitList : Grid` that a kit view puts in its slot and feeds. It owns:

- Rows: full-bleed (`ItemFill.Paint(row, ItemRole.Row)`, the inset as the row's own padding,
  [S-190]), no separators ([S-190b]), group headings as labels with the inset ([S-191]), columns from
  the plan, whole rows only, `ScrollFade` under a scroll, or pages for `Overflow = Page`.
- Fields: lead (icon, initials, site icon through `FaviconCache`, status dot, avatar), title (Body,
  BodyStrong when emphasised, wrapping to the look's lines), subtitle and when (Caption, tertiary),
  preview (Caption, secondary), badges, tooltips (whole title, subtitle and link).
- Focus: one model, `RowFocus` (the cursor is the item id, so it survives a refresh, a resize and
  a language change). A click focuses; a double-click or Enter runs the primary action ([S-1288],
  [S-1306]). The card's [S-1751] guard makes it inert in edit mode; `KitList` adds no check of its own.
- Menus: `ItemMenu.Attach(row, () => KitMenu.Entries(item, spec.Actions(item)))`, so every row's
  menu is read fresh on each right-tap; the Menu key goes through `ItemMenu.Open`.
- Keys: implements the body of `IWidgetKeys.HandleKey`/`HandleText` through `KitKeys`; the view
  forwards to it (one line each).
- Rows (G2, 2026-10-29): every look is the family's Row block (16.2), one row of 28, 40 or 56 for
  one, two or three lines as its config states ([S-2440]), whole rows only (`KitPlanner.Fit`); a row
  has no controls of its own (the hover actions are retired, [S-7033]: the menu and keys carry them).
- Detach: every hook disposed, every handler unsubscribed, safe twice.

### 6.2 `KitStatus`

No card has a header ([S-12480]). A kit view's state is `KitBinding.Status`, laid over the content's
top end at the inset as the view's last child (`Status.Place(this)`, [S-12481]), taking no room: the
problem glyph (`ToolLine.Problem`, tooltip from `KitFreshness`, a click opens Accounts when the screen
offers it) and the busy ring (only while a fetch for one of the widget's own keys is out, [S-2661]);
with neither it is collapsed. A widget's own commands (Mail's compose, the task list picker) are card
menu lines (`ContextActions`), never buttons on the widget; tools that act on what it shows stand in a
`ToolLine`, the content's first row (16.2).

### 6.3 `KitStatePanel`

The list's own rows kept as placeholders from the top of the content (`EmptyRows`, at the list's pitch, as many as
the card reaches), the state inside the first (2026-12-10, WR-41: "Inside first item"; [S-16959], `ItemStateRows`; no
Status block row of its own in a list): the widget's glyph in its lead (in the caution role for a problem:
`Show(..., problem: true)`, or a `KitScreen` of a problem kind), "--" its name, one sentence its detail line (several
sources' failures in one, `KitScreen.Details` in its tooltip) and at its end one button, where an item's action stands:
Accounts when `OffersAccounts`, else the grant page, else the widget's own action; else "--". A kit list on the item base
(`KitBinding.Arranged`) draws the same state in its own first item (`ItemKit.ShowState`, `Stated(KitScreen)`). A face that
is no list (the calendar's month) says the state worked out here in a Status block row of its own
(`StatusBlock.Show(ItemListState)`). The Set up state is not here: the card owns it, with the config's
`ISetupRule.SetupSentence` ([S-1862]), the panel's plain rows under it (`ShowFace`).

### 6.4 `KitBinding` and the view

```csharp
// src/Widgets/Themia.Widget.GitHubReviews/GitHubReviewsModule.cs
[assembly: ThemiaWidget("gitHubReviews", typeof(GitHubReviewsModule))]

public sealed class GitHubReviewsModule : IWidgetModule
{
    public WidgetDescriptor Descriptor { get; } = new(
        WidgetId.Of("gitHubReviews"), typeof(GitHubReviewsConfig), () => new GitHubReviewsConfig(),
        GitHubReviewsJson.Default, GitHubReviewsStr.Label.ToText(), GitHubReviewsStr.Description.ToText(),
        Glyphs.PullRequest, 340, 260, new(AddShelf.Online, "github.1"),
        [GitHubReviewsStr.Keywords.ToText()], [GitHubProvider.Id], WidgetTraits.HasItems, GitHubReviewsStrTables.Table);

    public FrameworkElement CreateView(IWidgetHost host) => new GitHubReviewsView(host);
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
        => GitHubReviewsMenu.Lines(menu, (GitHubReviewsConfig)config);
}

internal sealed partial class GitHubReviewsView : Grid, IWidgetView,
    IWidgetSizeAware, IWidgetContextActions, IWidgetKeys
{
    private readonly IWidgetHost _host;
    private readonly KitList _list = new();
    private KitBinding? _binding;

    public GitHubReviewsView(IWidgetHost host) { _host = host; Children.Add(_list); }
    public void Attach(Ticker ticker, WidgetConfig config) => _binding = KitBinding.Open(this, _host, _list, config, GitHubReviews.Spec); // Status.Place(this) last
    public void ApplyConfig(WidgetConfig config) => _binding?.Apply(config);
    public void ApplySize(WidgetArea area) => _binding?.Size(area);
    public IReadOnlyList<WidgetAction> ContextActions => _binding?.CardActions ?? [];
    public bool HandleKey(WidgetKey key) => _list.HandleKey(key);
    public bool HandleText(char c) => _list.HandleText(c);
    public void Detach() { _binding?.Dispose(); _binding = null; }
}
```

`KitBinding` subscribes to the source in `Attach`, unsubscribes in `Detach`, re-renders on
`Strings.Changed` and on its source's `Updated` for its own keys only, asks the shared ticker for
a one-minute tick only while the list shows ages, shows the sources' state on `KitStatus`
([S-12481]), and builds the card actions (Refresh with its age, plus any spec card actions such as Mail's folder, [S-1758]).

### 6.5 `ServiceSync` and `ServiceClient` (the service source)

Both are generic: they read the descriptor and call the service's rules, and neither has a
subclass or a branch per service.

`ServiceSync` is `AnswerSync<T>` grown the parts `DevFeedHub` had, and it replaces both:

- **One per app** (the host's `IWidgetHost.Services`), the only code that asks a kit service for anything
  ([S-2600]). Entries are keyed by `provider + account id + query key`; a widget reading several
  accounts gets one entry per account and the SDK merge (`KitMerge`).
- **Interests, not subscriptions, drive it** ([S-2608]): `SyncHost.InterestsChanged` reconciles the
  set from `SyncInterests.Kit`; a widget's `Show` only asks for an entry never fetched.
- **Cadence:** the provider's `CadenceRow` from `AppPreferences.Refresh` ([S-3780]), never below
  its `IdleFloor`; stretched by the anonymous floor, through `ServicePolling.NextPoll(fetchedAt,
  cadence, blockedUntil)`; one shared ticker subscription at a minute; `SyncSchedule` backs off with the
  shared `Backoff`, wakes on `SyncHost.NetworkAvailable`, goes now on Refresh unless the entry's
  bucket is blocked.
- **Single-flight:** one fetch per entry at a time (`SyncSchedule.Busy`); a Refresh while one is out
  joins it. A query's earlier steps are entries of their own, shared by every query that needs
  them. Token refresh is already single-flight in `AccountService`.
- **Rate limits:** every reply goes through `RateLimitRules` with the descriptor's scheme; a block
  is per account and bucket; blocked entries do not ask until `RetryAt`, which the outcome carries
  so the header says when it will ask again ([S-518]).
- **Replica entries** (`SyncToken`, section 5.7): one entry per account holds the provider's
  replica and its sync token, stored together in the shelf and sent with the next request; a delta
  goes through the provider's `Merge`; a rejected token, `full_sync: true` or a day without a full
  read starts over with a full read (its own `sync-full` bucket). Widgets of that provider read
  views of the replica (`View`), recomputed on every merge and on the day's rollover tick; they
  never cause a request of their own beyond waking the entry.
- **Stored copies:** the merged items per entry are kept in a sealed shelf of a new kind `service`,
  one per account ([S-2602], [S-2604]); validated on load by the service's rules (ids once, bounds,
  links re-checked against `WebHosts`); purged on sign-out ([S-2607]); swept with the rest ([S-2665]).
  The old `DevFeedHub` wrote plain JSON under `%LOCALAPPDATA%\…\Cache\GitHub`; the kit never does.
- **Logging:** one line per change of state per entry (as `AnswerSync.Note`), never per attempt; no
  token, no private repository, project or task name above Debug ([S-983]). A 401 means renew or
  sign in again, never remove the account.

`ServiceClient` is **one class**, not one per service. For a request it: builds the address and
body through the query's `Build`; attaches the descriptor's pinned headers and, through
`AccountService`, the credential in the auth member's `TokenScheme` (or none for `Anonymous`);
adds conditional headers when the query's freshness allows and a body is held; sends through
`AccountService.SendAsync` (no retries of its own); passes the reply through
`ServiceFailures.Classify`; on success parses with the query's `JsonTypeInfo` (unwrapping the
GraphQL envelope for `GraphQL`), maps through `Map`, and asks `ServicePager.Next` for the next page.
The API root is the descriptor's, or the account's own when `ApiRootRule.PerAccount` (an Enterprise
server, Q6), validated as https on a public host. Anonymous reads (only where the descriptor says
`PublicReads`) use the same client without credentials; a 401 there reads as `Forbidden` (there is
no sign-in to mend).

### 6.6 Standard properties-menu lines (`KitMenuLines`)

User decision 2026-10-19: a widget's options are on its properties menu (section 15), so the kit's
standard settings rows (`KitRows`) became lines, in `src/Themia.Sdk.WinUI/Kit/KitMenuLines.cs`,
built only from the menu's vocabulary (`WidgetMenuLines`):

- `AccountMenuLines.Block(menu, new AccountBlock(feature, accounts, choice, set) { Under, Own })`, or
  `AccountMenuLines.Of(menu, config, accounts)` for a config that is an `IChoosesAccounts` with nothing under an account:
  the one Accounts block ([S-20030], WR-125), first on the page: All accounts, a switch per signed-in account offering the
  feature with `Under`'s lines a step in under it, the widget's own source (`Own`), Manage accounts (`menu.AccountsLine`,
  ⚙ › Accounts, [S-3745]); with no account one row that says so. The calendar widgets go through `OfficeMenuLines`
  (`CalendarAccounts` with each account's calendars and colours, read through `MenuLoads`, [S-3746], `Birthdays`).
  `AccountMenuLines.WriteTarget`: where such a widget writes to, one line under the block.
- Free input (a feed, a repository, a label): the menu's list (`menu.List` with `Add` and the
  validator as its `Refuse`, checked as it is typed, never repaired; [S-1302]'s pattern) or `Ask`.
- `KitMenuLines.Count(...)`: how many items, a number within the service's bound ([S-3726]).
- Optional fields: the config's parts (`IHasParts<TPart>`, section 15's parts), their cards added by `PartLines.Add`;
  its `IKitConfig.Shows` (the planner's `KitShow`) is derived from the parts shown, never stored ([S-19000]).

No refresh row to write ([S-20660]): the host adds the Refresh line of the service's `CadenceRow` to the page, one
value for every widget of the service, because the config's `IInterests` names it. No title, style, header, background, scale or alignment row: those are the
properties panel's ([S-6536]).

### 6.7 Preview states and fixtures

Kit views carry no preview code. `--render widget <id> --state <name>` swaps the widget's source
for a `FixtureSource` (debug builds only, host code in `src/Themia.App/Shell/Gallery/Fixtures/`,
compiled under `#if DEBUG` like the rest of `Gallery/`) that replays the provider's recorded
answers through the real provider rules. Every kit widget gets the same state names for free: `items`, `many` (more than fit),
`loading`, `empty`, `nomatch`, `stale` (items with an offline problem), `signin`, `gone`,
`forbidden`, `ratelimited`, `problem`, `hovered`, `focused`, `accounts` (two accounts merged).
Recorded answers live once, in the provider project's `Fixtures/`, read by its tests and copied
into Debug builds only by the shared provider props (`Condition="'$(Configuration)' == 'Debug'"`),
so Release ships none. They are scrubbed: no tokens, no real e-mail addresses, no private
repository, project or task names (a check scans them, section 9). Every service records the same
set: a first page, a paged answer (Link header or `pageInfo`) or for a replica a full and a
partial sync, an empty answer, a `304` where its freshness allows one, a throttle as that service signals it, a 401, a 403 and an
error body in its own error format (a GraphQL `errors` array, a Todoist `error_tag`).

### 6.8 The sample (the add page's picture)

The add page shows every widget as a picture of itself ([S-11710]) in every build, the Store's included,
so a widget's sample ships and its render-only states do not ([S-11850]). The rule is the folder:

| Folder | Holds | Compiled |
|---|---|---|
| `Samples/<Name>View.Sample.cs` | `IWidgetSample.ShowSampleAsync`: the sample day's data (`Themia.Sdk.Samples`: `SampleDay`, `SampleCast`, `SampleSchedule`, `SampleWeather`, `SamplePictures`, ...) in place of the view's live sources, and the helpers the preview states share with it | every configuration |
| `Preview/<Name>View.Preview.cs` | `IWidgetPreviewState`: errors, loading, empty, hovered, focused, edge cases; its `sample` state (or the first data state: `messages`, `tasks`) calls `ShowSampleAsync` | Debug only (`src/Widgets/Directory.Build.targets`) |

Neither folder has an `#if`; a field the sample writes (a frozen clock, a held snapshot) is an ordinary
field of the view. `scripts/new-module.ps1` writes a sample that draws the view as it is: replace it
with the widget's sample data. Rules for a sample:

- **Hold, never write.** The data lives in the view (a held list, a pinned instant, an in-memory source);
  nothing goes into a store, the clipboard, an account or anything another widget reads. A sample
  that needs files writes them under `%TEMP%\themia-sample` (`SampleFiles`, `SamplePictureFiles`).
- **No sample where the host hands sample data.** The meters, the details and Top processes read the
  sample PC's hub from their host ([S-1931]); they have no sample, and neither has a kind whose states are
  not data (an "are you sure?", a pressed look).
- **The host decides, not a static.** A picture's cards get the sample world (`SampleWorld`: the sample
  PC's hub, a gallery service) through their host (`PreviewCardHost.Samples`, [S-11851]); a desktop card's
  host has none. A preview card reads no account and copies nothing.
- **Drawn at once.** A picture is taken when the view has settled and its rows' icons came in; a sample
  shows its final state (a switch where it is, not animating) and waits for its own asynchronous
  pictures itself (the gallery's decodes).

The widget gallery (Add widget's page, [S-16728]) draws its cards on these samples; `--render gallery` shows them.

## 7. Building a service widget (the recipe)

Example: "Pull requests waiting on my review" for GitHub. The steps are the same for any service;
section 13 walks them for Linear and Todoist.

1. **Read** `SPEC.md` sections *Accounts and sign-in*, *Offline sync*, *Context menus*, *Responsive
   layout*, the kit's own section (S-7000 block) and section 4 of this file. Read the service's own
   developer docs (primary sources only) for: sign-in (device flow? PKCE? is a client secret
   required for the token exchange or the refresh? which loopback redirects are accepted, and is
   the port free?), read-only scopes, the transport, paging, conditional requests or a sync token,
   how a throttle is signalled (status, headers, body code, reset unit), the error format, and the
   web address of each item. Write the facts with their source URLs into the provider's `SPEC.md`.
2. **Provider** (once per service): `scripts/new-module.ps1 -Provider GitHub` creates
   `src/Providers/Themia.Provider.GitHub/` (section 8). Fill in its descriptor by picking a member
   of each strategy set of section 5.7 (sign-in members in the order ⚙ › Accounts should offer
   them; device flow or PKCE without a secret before a build-time secret, a pasted token always
   last). If a fact does not fit any member, stop: the SDK grows the member first (section 5.7's
   rule). Write the wire types, rules and queries (with the identity query) and record the
   fixtures of section 6.7. No App code: sign-in, client, cadence and storage are generic.
3. **Scaffold** the widget: `scripts/new-module.ps1 -Widget GitHubReviews -Provider GitHub -Shape List`
   creates `src/Widgets/Themia.Widget.GitHubReviews/` with every part of a module and failing tests.
4. **Spec the widget** in its project: the `KitSpec` (row looks, optional fields, overflow,
   columns), the item mapping (which wire fields become title, subtitle, lead, badges, when), the
   actions per item (Open; the "<verb> on <Service>" web actions; copy), the empty and no-match
   sentences, the card actions; the descriptor's add-menu shelf, keywords and default size.
5. **Test first** where it is logic, in the module's `Tests/`: the mapping on fixtures, the merge
   across accounts, the query key, the plan at its min, natural and max (`SizeFit.CheckedAt`), the screen
   decisions. Names mirror tags: `S7104_a_draft_pull_request_carries_the_draft_badge`.
6. **View and menu lines**: the generated view is complete for a kit list; its options are
   `KitMenuLines` calls in its `MenuLines` (section 15). Write the strings into the module's `Localization/Locales/en.json` (new keys in
   `$englishOnly` until translated, Q8).
7. **SPEC**: the module's `SPEC.md` with tagged lines for every behaviour (its own block), owning
   files and tests, and what needs a manual pass.
8. **Check**: `dotnet build` (Debug, warnings as errors), `python scripts/test.py`
   (the module's tests and the host tests that name its types; `--all` adds the conformance over the registry, section 9), the render checklist
   (section 10), `publish.ps1` once (AOT, source-generated JSON), and say what still needs a live
   pass (a real account, each sign-in member of the descriptor, rate limits on the wire).

## 8. The scaffolder

`scripts/new-module.ps1 (-Widget <Name> [-Provider <Service>] [-Shape List|Stat|Custom] [-Glyph <name>]
[-Shelf <AddShelf>] | -Provider <Service>)`. PowerShell, idempotent (refuses to run when the
folder or the id exists), and it writes **only inside the new folder**, plus one line in
`Themia.slnx` for IDEs (section 4.12). There are no anchors to edit in shared files any more: the
registration points of today (`WidgetKind`, `CreateDefault`, `JsonDerivedType`,
`AppStateJsonContext`, `WidgetCatalog.All` and `CreateView`, the settings dispatch, `Glyphs`,
`AddTree`, `WidgetKeywords`, the locale area, `WidgetSetup`, `SyncInterests`, `ItemKinds`,
`ContentAlignment`, `CanHaveHeader`, the SPEC section, the tests) are all members of the module.

A widget module:

| File | What it holds |
|---|---|
| `Themia.Widget.<Name>.csproj` | `<Project Sdk="Microsoft.NET.Sdk" />` and, with `-Provider`, the provider's project reference |
| `<Name>Module.cs` | `[assembly: ThemiaWidget("<id>", typeof(<Name>Module))]`, the `WidgetDescriptor` (label, description, glyph, default size, shelf, keywords, providers, traits), `CreateView`, `MenuLines` |
| `<Name>Config.cs` | `sealed class … : WidgetConfig` (+ `IKitConfig` for a kit list, `IStyled` when asked), `Clone`, `Repair`; its JSON context |
| `<Name>Spec.cs` | the `KitSpec`, mapping and actions (a kit list), or the view's Core rules (`Stat`, `Custom`) |
| `<Name>View.cs` | the kit view of section 6.4, or a `Stat`/`Custom` skeleton implementing `IWidgetSizeAware` |
| `<Name>Menu.cs` | `KitMenuLines` calls for `MenuLines` (section 15), or nothing |
| `Localization/Locales/en.json` | label, description, keywords, sentences, `$englishOnly` |
| `Samples/<Name>View.Sample.cs` | the widget's sample, the add page's picture (section 6.8), shipped |
| `Preview/` | render-only preview states when the widget is not a kit list (kit lists get theirs from fixtures), Debug only |
| `Tests/<Name>Tests.cs` | one failing test per skeleton tag |
| `SPEC.md` | the section skeleton, the next free tag block, "Needs a manual pass" |

A provider module: `Themia.Provider.<Service>.csproj`, `<Service>Provider.cs` (module entry), a
`<Service>Descriptor.cs` with every strategy field marked `TODO` so it does not compile until each
is chosen, empty `<Service>Wire.cs`, `<Service>Rules.cs`, `<Service>Queries.cs`, `Fixtures/`,
`Tests/`, `Localization/Locales/en.json` and `SPEC.md`; it stops there with a list of what the
agent must write by hand (the descriptor's choices, wire types, rules, queries). It never writes
App code for a service, because there is none.

## 9. Conformance checks

Two homes: checks over **source** (scans) in `tests/Themia.Core.Tests/KitConformanceTests.cs`, and
checks over the **registry** (every compiled-in module, section 4.9) in
`tests/Themia.Modules.Tests/ModuleConformanceTests.cs`. The scans share one `RepoFiles` helper that replaces the seven copies of
`FindRoot()` (a refactor commit of its own). Comments are not code (lines starting `//` are
skipped, as `ItemKindsTests` does). Each check starts with an explicit allow list of today's
offenders, named with the reason, and the list only shrinks.

| Check | Rule | Offenders today |
|---|---|---|
| Menus | no `new MenuFlyout`, `MenuFlyoutItem` or `CommandBarFlyout` under `App/Widgets/` except `ItemMenu.cs` ([S-1740]) | none in Widgets; Shell drop-downs (`EditBar`, `ViewBar`, `PropertiesStrip`, `AccountsPage`) are not context menus and are out of scope |
| One launcher | no `Process.Start`/`UseShellExecute` outside `Services/ShellLauncher.cs` | `RssView.cs`; allowed with reasons: `DataPurge`, `Files/GitStatus`, `Files/ShellFileOps` |
| Colours | under `App/Widgets/`, a `Colors.X` or `Color.FromArgb` only as the fallback argument of `ThemeBrush.Of(...)`; none at all in `Widgets/Kit/` | to be listed when the test is written (Contacts' initials palette, chart washes) |
| Type | no `FontSize =` literal and no `new FontFamily(` in views; sizes come from `FluentType`/`Fluent.Apply` | `HabitTrackerView.Rows.cs` |
| Text | no user-visible string literal (`Text = "`, `Content = "`, `PlaceholderText = "`, a literal tooltip) in `App/Widgets/` and `App/Shell/Config/` | example URLs in placeholders (allowed by pattern: a literal that parses as an https URL) |
| Kit views stay thin | a view whose config implements `IKitConfig` may not mention `ScrollViewer`, `RowFocus`, `ItemMenu`, `ProgressRing`, `Fluent.EmptyState`, `ItemCursor`, `ListKeys` or `Process` | none (no kit widget yet) |
| Kit actions | no `ItemMenuEntry` constructed in a kit view; every `KitActionKind` and `KitIcon` member has its mapping in `KitMenu`/`KitIcons` | |
| Registration | over the registry: every module has a label and description in English, a glyph, an add-menu shelf that exists, a default config of its `ConfigType` that round-trips through the state options with its id as discriminator, and its declared providers registered; the generator already rejects bad, duplicate and mismatched ids at build time (THEMIAMOD001..004) | none once the built-ins are declared as modules (section 11, step M2) |
| SPEC per module | every module folder has a `SPEC.md`; no tag is used twice across all SPEC files; every non-retired tag of a module's section has a test named `S<tag>_…` or is listed under "Needs a manual pass" | modules only; the root SPEC's host sections keep today's rules |
| Strings | per string table (the host's `Str` and every module's): every key in all 40 languages or `$englishOnly`, placeholders and plurals match ([S-1105], [S-1106], [S-1112]); a kit widget's table holds every key its spec uses | |
| Fixtures | every file under `Fixtures/` parses, and none contains a token shape (`ghp_`, `gho_`, `ghu_`, `ghr_`, `github_pat_`, `lin_api_`, `lin_oauth_`, a 40-hex run as Todoist tokens are), `Bearer `, `Authorization`, an `@` address outside `example.com`/`users.noreply.github.com` | |
| Generic kit | no file outside `src/Providers/` (the SDK, Core, the app, `Themia.Sdk.WinUI`) names a kit service or a registered provider id; no service-specific header name (anything but the standard `ETag`, `Last-Modified`, `Link`, `Retry-After`) and no error code literal outside a provider project | none (nothing built yet); `RateLimitRules`' GitHub header constants move into GitHub's descriptor when the check lands |
| Descriptors | over the registry: every provider with a `Service` has a non-empty `SignIn` list and https `WebHosts`; `BuildTime` implies a `BuildSecret` key `ClientSecretRules` accepts; every query names a bucket the scheme can block; every feature a widget config needs is offered by a registered provider | |
| Module boundaries | every module csproj references only `Themia.Sdk`, `Themia.Sdk.WinUI` and provider projects (never Core, the app or another widget); module JSON contexts use the host's options; no Core or app file names a widget id (allow list ends empty) | the in-app modules during the migration (section 11) |
| Polling | every `ServiceClient` request goes through the conditional helper (when the query's freshness allows), `RateLimitRules` and `ServiceFailures.Classify`; a test per service drives its recorded throttle, 401, 403, a `304` where it has one, and its error body through the Core rules | |

Behaviour the checks cannot see stays in the render checklist and the manual pass.

## 10. Render checklist and review rubric

For every kit widget, before calling it done (outputs outside `artifacts/`, e.g.
`TestResults/render/<kind>/`):

- `--render widget <id> <out.png>` (its min, natural and max on one page) × `--theme light` and `dark` × `--lang en`,
  `de` (longest words), `ar` (right to left, own digits), `ja` (no spaces to wrap at).
- The same at `--state` `items`, `many`, `loading`, `empty`, `stale`, `signin`, `ratelimited`, `hovered`, `focused`.
- Each style (`--style`) when the kind has styles; `--header left` and `--header hidden` once.
- `--render editbar` with the widget selected and its submenus open, in both themes and in `de`.
- `--render menu` showing the item menu (icon row present only with two or more row commands, [S-1741]).
- The showcase views (`--render showcase-views`) on the live desktop: a manual pass, said so.

Look at every PNG against this rubric; a "no" is a defect:

*2026-12-23, WR-170: points 2 and 8 are superseded where they ask for whole rows and a header: the foot cuts a list's last item, and
the title bar is the lists' own; see sections 20.2 and 20.10.*

1. Rows reach both card edges, the text keeps its inset, no separators, no box in a box ([S-190]).
2. Every tier shows whole rows; nothing clipped mid-line; the smallest tier still says what the
   widget is (one row, or the state sentence).
3. A larger tier adds rows, columns or the item's own detail, never a control, pane or footer ([S-666]).
4. Type is on the Fluent ramp, spacing on the 4 px grid, icons 16 px, one busy ring size ([S-210], [S-212]).
5. Light and dark both legible; no colour that does not follow the theme; caution and critical
   only for real problems.
6. German fits (ellipsis on titles is fine, on a state sentence it is not); Arabic mirrors and uses
   its digits; ages and times read as the language writes them.
7. Each state looks like every other kit widget's same state: same glyph place, same sentence
   style, same Accounts link.
8. The header shows the title, the problem glyph only with a problem, the ring only while busy.
9. Hovered and focused rows are visibly different from each other and from rest.
10. The properties menu has only lines that change something in the current style, grouped, with
    short notes; no line the card's Appearance submenu already has.

## 11. Migration plan

Migrated widgets lose their old code in the same commit (one path). Each migration is a refactor
with **zero visible change**: before and after renders of the checklist in section 10 are taken and
compared pixel for pixel (a small `--render widget` diff script under `scripts/`), and the widget's
existing tests stay green without edits. Anything that would change what the user sees is split out
as a behaviour commit with its SPEC edit and test first.

### 11.1 Modules first (M1..M4)

The module architecture comes before the kit, so the kit is built in the SDK and the pilots are
projects from their first commit. The ~80 widgets of today move in two moves: first their
*registration* becomes one path (every widget declared as a module, still compiled inside the
app), then their *code* moves out into projects, one widget project per commit. There is never a second
registration path: when a table becomes a descriptor member, the table is deleted in that commit.

- **M1. The SDK split (refactors, tests unedited).** `Themia.Sdk` gets the shared pure files from
  Core (section 4.2's list) and `Themia.Sdk.WinUI` the view contracts and UI parts from the app
  (`IWidget*`, `Ticker`, `Fluent`, `FluentLayout`, `Glyphs`, `ItemFill`, `ItemMenu`, `RowFocus`,
  `ScrollFade`, `EmptyStatePanel`, a `ShellLauncher` facade). Files move with their namespaces
  unchanged, so each move is a pure move and no test or caller changes; new SDK types use
  `Themia.Sdk.*`. Dependencies that point the wrong way (a UI part reading `AppServices`) are cut
  first, in their own commits, behind `IWidgetHost`. `publish.ps1` after each project is added.
  *M1 as built (2026-10-17).* `Themia.Sdk` holds `Localization/` (the runtime, `RegionFormat`
  and all locale files, so `Str` is still the one generated enum, now generated in the SDK),
  `Diagnostics/` (`Log` and its rules), `Links/ViewLinks`, `Time/TickSchedule`,
  `Office/LenientJson` (the lenient enum converter the persisted enums use), the language and
  region vocabulary (`AppLanguage`, `ClockHours`, `FirstWeekday`, `TemperatureScale`,
  `RegionPreferences`, `TemperatureUnit`, `WeekStartDay`, `ContentAlign`, split out of the Core
  files that declared them) and the shared widget rules `WidgetArea`, `LayoutMath`,
  `ListKeys`, `WidgetKey`, `TypeAhead`, `FetchState`, `LaunchTarget` (with `FolderPath`),
  `FluentType`, `HeaderFit`, `HeroFit`, `ListFade`, `EmptyStateFit`. `CalendarRules.WeekStartOf`
  delegates to `RegionFormat.WeekStartOf`, which the region rules need below Core.
  `Themia.Sdk.WinUI` holds `IWidgetSurface`, `IWidgetSurfaceAware`, `IWidgetHeaderContent`,
  `IWidgetKeys`, `IWidgetSizeAware`, `IWidgetAligned`, `IWidgetContextActions`,
  `IWidgetPreviewState` (Debug), `Ticker`, `Glyphs`, `ScrollFade`, `EmptyStatePanel`. No type was
  made public for the move: the SDK grants `InternalsVisibleTo` to `Themia.Core` and the tests,
  `Themia.Sdk.WinUI` to the app (`LenientJson`, `LocaleTable`, `LocaleData`, `StringTables`,
  `WidgetAction`, `IWidgetContextActions`, `IWidgetPreviewState`, `Aligned` are internal). A module
  project will need these public (M3).

  *Left for M2: what M1 found tangled* (each cut is its own refactor commit before the move):
  - `WidgetConfig`, `IStyled`/`WidgetStyles`: the `[JsonDerivedType]` list names every config and
    `WidgetKind`; they move once the union is built by `StateJson`'s modifier. `IWidgetView`
    (`Attach(Ticker, WidgetConfig)`) waits for `WidgetConfig`.
  - `FluentLayout` and with it `Fluent` and `RowFocus`: `FluentLayout.Themed` reads
    `DesignApplier.Brush` (the design state in `AppState`); its rows also use `ColorChoice`
    (`Notices`, the screen colour picker's interop, `ColorPresets`), `RowReorder` (Win32 input,
    `ReorderKeys`, `BlockGeometry`), `SettingRow`/`SettingsIndex` (settings search), `FontPicker`,
    `DeskListOrder`, and the CommunityToolkit settings controls. Needs a theme-brush seam on
    `IWidgetHost` (or the design brushes as SDK state) first. `UiLanguage` is free to move with it.
  - `ItemFill`/`ItemPalette`, and Core's `ItemLook`, `DesignLook`, `FillChoice`: read
    `DesignState` and `WidgetInstance`.
  - `ItemMenu`: `FileIcons` (shell icons), `FolderEntry` (the Folder widget's rules), `MenuArtIcons`
    (`AppIcons`, the gallery and system-data sources) and Core's `ContextMenus`, which mixes the
    item menu's line layout (`MenuLine`, `MenuSplit`, `QuickCommand`, `ContextMenuLayout`) with the
    shell's own card menus (`ShellCommand`): split it first. `KeyChord` moves with `ItemMenu`.
  - `ShellLauncher`: Win32 interop plus Core's mail, calendar, contact, meeting, disk and
    notification link rules; the facade on `IWidgetHost` comes first.
  - `IWidgetDropTarget`: `WidgetDrag` wraps the OLE drag interop (`Services/Files`) and Core's
    `SurfaceDrops`.
  - `SyncFreshness` (`Sync/SyncSchedule.cs`): `SyncProblem` reads `AccountError`; it moves with the
    one failure vocabulary (section 11.2, step 9) or once account errors are SDK types.
  - The source-scanning tests (`ItemKindsTests`, `ConfirmFlyoutTests`, `ContentAlignmentTests`) scan
    `src/Themia.App/Widgets` only; none of the moved parts matched them, and the shared
    `RepoFiles` locator of section 11.2 step 1 should include `src/Themia.Sdk.WinUI` from then on.
- **M2. Ids and the registry, with every built-in widget declared in place.** The registry
  generator, the attributes and `WidgetDescriptor`; each of today's widgets gets a small module
  class *inside the app* (`[assembly: ThemiaWidget("clock", typeof(ClockModule))]`; the generator
  also reads the compilation's own attributes). During M2 the descriptor carries the old
  `WidgetKind` as its key: a defined interim, not a second path. Then one table per commit becomes
  a descriptor member and the table goes: `WidgetCatalog.All` and `CreateView`, `CreateDefault`,
  the `[JsonDerivedType]` list and the configs in `AppStateJsonContext` (to `StateJson`'s modifier),
  the settings dispatch, `AddTree`, `WidgetKeywords`, `ItemKinds`, `ContentAlignment`,
  `CanHaveHeader`, `WidgetSetup`/`WidgetLiveness` (to `ISetupRule`), `SyncInterests` (to
  `IInterests`). The last commit of M2 replaces `WidgetKind` with `WidgetId` and removes
  `WidgetInstance.Kind` (schema changed in place, no migration: the app is unreleased). The same
  for providers: `AccountProvider`, `AccountFeatures` and `UpdateSource` become ids, with Microsoft
  and Google declared as provider modules inside Core until step 11. Behaviour commit, SPEC line and
  test first: an unknown id is dropped on load with a logged notice (section 4.5, Q15).
  *M2 as built (2026-10-17).* Contracts in the SDK: `WidgetId`, `ProviderId`, `FeatureId`,
  `CadenceId` (camelCase, validated, JSON converters; [S-6900]), `ThemiaWidget`/`ThemiaProvider`,
  `WidgetDescriptor` (init-only members, the required ones enforced by the compiler),
  `ModuleCatalog` (installed once, refuses a duplicate id or config type; `Of`, `TryGet`, `TryFind`,
  `IdOf`), `WidgetTraits`, `AddPlacement` (with `AddFolderId` moved down), and `WidgetConfig` and
  `Glyphs` moved into `Themia.Sdk` (namespaces kept). `IWidgetModule` (`Descriptor`, `CreateView`,
  `SettingsRows`) and `WidgetSettingsRows` in `Themia.Sdk.WinUI`. `Themia.Modules.Generator`
  (THEMIAMOD001..003, reading the compilation's own attributes too; 004, the project-suffix rule,
  comes with the first project in M3) emits `Themia.App.Modules.ModuleRegistry`; `ModuleHost.Install`
  runs first in `App()` and checks each module's descriptor id against its attribute.
  The interim is one level finer than planned: each built-in widget's **descriptor** is declared on
  its config in Core (`ClockConfig.Descriptor`), because Core's rules and Core's tests read it and
  cannot see the app; its **module** (`Widgets/Modules/<Name>Module.cs`: view and settings rows) is
  in the app and returns that descriptor. The tests install the same descriptors (found by reflection
  over Core in a module initializer) and `WidgetRegistryTests` checks that the app declares exactly
  one module per descriptor. When a widget moves to its project (M3/M4) descriptor and module merge.
  Moved onto the descriptor, each table deleted in its commit: the catalogue (`LabelId`,
  `DescriptionId` with `DescriptionFacts`, `Glyph`, `DefaultWidth`/`Height`; `CreateView` on the
  module), `ConfigType` + `Json` (the `[JsonDerivedType]` list and the configs in
  `AppStateJsonContext` replaced by `StateJson`'s modifier; the built-in configs share one interim
  `WidgetConfigJsonContext`), `CreateDefault`, the settings dispatch (`SettingsRows`), `Keywords` and
  `ProviderNames` (`WidgetKeywords` gone), `Traits` (`HasItems` for `ItemKinds`, `CanHaveHeader` and
  `StartsHeaderless` for the header tables) and `Add` (the `AddTree`'s widget lists; its folder
  skeleton stays host data). Onto the config instead (section 5.6's rule): `ISetupRule`
  (`WidgetSetup.Needed`, `WidgetLiveness.SetUpInPlace`), `IInterests` over an `InterestsBuilder`
  (`SyncInterests.From`), `IContentAligned` (`ContentAlignment`). `WidgetKind` is gone: ids
  everywhere (host code that still names a widget does it as `ClockConfig.Descriptor.Id`, greppable
  for M4), `WidgetConfig.Kind` sealed in the base and answered by the catalogue from the config's
  type (no config can repeat the `kind` metadata property), `WidgetInstance.Kind` computed from the
  config and no longer stored (state files keep their shape otherwise; the old per-widget `kind` is
  ignored on read). Behaviour, test first: an unknown or malformed config id, or a widget without a
  config, is dropped element by element before the typed read with a log line naming the widget, the
  id and the view ([S-6908], Q15). Regression net: `Fixtures/state-every-kind.json` (generated at
  the start of M2, one widget of every kind with its default config) loads with no repair and writes
  back unchanged but for the dropped per-widget `kind`.
  *Left for M3* (first steps, in order):
  - Providers: `AccountProvider` → `ProviderId`, `AccountFeatures` → a `FeatureId` set, `UpdateSource`
    → `CadenceRow`s and `AppPreferences.Refresh` keyed by `CadenceId`, Microsoft and Google as
    provider modules inside Core. Not done in M2: it changes `accounts.json` and the preferences
    schema and runs through sign-in code that needs a live-account pass; `ProviderNames` on the
    descriptor are display strings until then.
  - `IWidgetView` (`Attach(Ticker, WidgetConfig)`) can move to `Themia.Sdk.WinUI` now that
    `WidgetConfig` is in the SDK; `LocalText`/`StringTable` replace the descriptor's `Str` members
    when the strings generator gets its module mode.
  - The remaining per-family host tables that name widgets: `QuickToggleRules.KindOf`,
    `PowerActionRules.KindOf`, `AppState.CreateDefault`'s seed widgets, `SyncInterests.For`'s weather
    check, the gallery renders (`EditBarRender`, `SwitchCheck`, `MotionRender`, `MenuRender`,
    `SettingsRender`); the `AddTree` folder titles that are widget names. They move with their
    widgets (M4) or into the SDK.
  - Each descriptor still points at the shared `WidgetConfigJsonContext`; a moved widget takes its
    config's line into its own context.
  - The showcase command lists widgets in registry (id) order now, not the old catalogue order.
- **M3. Module plumbing and the first move.** The glob references, `src/Widgets/Directory.Build.props`
  and `src/Providers/Directory.Build.props`, the strings generator's module mode over a public
  `StringTable`, `LocalText`, the module test host with the registry conformance tests, the SPEC
  fragment test, the notices fragments, `scripts/new-module.ps1`. Then the first move, a small
  widget with no services (Year progress): its files, strings (all 30 languages move into its own
  table), SPEC section (into its `SPEC.md`, tags unchanged), tests and preview move into
  `src/Widgets/Themia.Widget.YearProgress/`; pixel diff zero; `publish.ps1` and `package.ps1`
  (packaged build, a manual pass).
  *M3 as built (2026-10-17).* Providers first: `AccountProvider` became `ProviderId` and
  `AccountFeatures` a `FeatureSet` of `FeatureId`s (`HostFeatures.Mail` and the other three);
  `IProviderModule` (id, `LocalText` label, features, `AccountAuth`, its place in the Add account
  menu, an optional own `CadenceRow`) with the five account providers declared as modules inside
  Core (`HostProviders`, `MicrosoftProvider`..`CardDavProvider`, `[assembly: ThemiaProvider]`) and
  installed into `ProviderCatalog` beside the widgets. The ids are the wire names, so
  `accounts.json` keeps its shape: `AccountsFixtureTests` loads a file of every provider generated
  with the build from before (`f4d892e`) with no repair and writes it back byte for byte, on both
  builds. Sign-in code is unchanged but for the comparisons (`provider == HostProviders.Google`);
  a live pass is still owed. `UpdateSource` became `CadenceRow`s (`HostCadences`; a provider may
  add its own) and `AppPreferences.Refresh` a map keyed by `CadenceId`
  (`"refresh": { "weather": 30, ... }`): schema changed in place, so a profile's old
  `weatherMinutes`-style entries are dropped on load, logged, and those four cadences start at their
  defaults once. Host tables that named widgets went onto the configs and descriptors
  (`QuickToggleConfig.Toggle`, `PowerButtonConfig.Action`, `WeatherConfig.ReadsWeather` and
  `ForecastDays`, family folders titled by their first widget). Strings: one `StringTable` behind
  every table (the host's `Str` included), `LocalText` (a table and an id, or a fixed brand name),
  the generator's module mode (`ThemiaStringsEnum`, THEMIALOC010), descriptor and style labels as
  `LocalText`. `IWidgetView` into `Themia.Sdk.WinUI`. The SDK grew what Year progress needed, each
  move its own commit: `ThemeBrush.Of` (the design engine behind it; `FluentLayout.Themed` is gone,
  325 call sites), the `ItemFill` facade over the host's item-layer engine (`IItemFillHost`),
  `Fluent`, `WidgetLayout`, `RingPart`, `UiLanguage`, `IStyled`/`StyleOption`/the style registry,
  `Formatting`, `RingArc`, `DotGrid`, `CalendarDays` (week start, local midnight, out of
  `CalendarRules`) and the item roles, the WinUI parts made public. Module plumbing:
  `src/Widgets/` and `src/Providers/` `Directory.Build.props`/`.targets`, glob `ProjectReference`s
  in the app and in `tests/Themia.Modules.Tests`, THEMIAMOD004, the test host (installs Core's
  descriptors and the registry; compiles each module's `Tests/`; `ModuleConformanceTests`; the
  every-kind state fixture and the unknown-id tests moved there because only it sees every widget),
  `scripts/new-module.ps1` (dry-run on a throwaway widget and provider: both built, rendered in the
  picker and passed conformance; removed). Year progress moved whole into
  `src/Widgets/Themia.Widget.YearProgress/`: config, descriptor (on the module now), view, preview,
  its rules (`TimeProgress.cs`), its 12 keys in 30 languages as `YearProgressStr`, its glyph, its
  SPEC section ([S-4800]..[S-4805], [S-6040]..[S-6042]) and its tests; the app names it nowhere.
  Pixel diff: the M2 render set and 45 Year progress renders (three styles, every tier, dark, the
  settings page and the picker, in en, de, ar, ja, fa, zh) identical to the build before (one menu
  image differs on some runs, as in M2: a fade caught mid-way, not reproducible). Release AOT
  publish green with 0 warnings (49.3 MB); `package.ps1` builds the unsigned MSIX (59.6 MB).
  *Left for M4:*
  - Settings rows from a module: `FluentLayout` (and with it `ColorChoice`, `RowReorder`,
    `SettingRow`/search, `FontPicker`) is still the host's; the first module with a settings page
    moves it, or a `KitRows` seam, into `Themia.Sdk.WinUI` first. `ItemMenu`, `ShellLauncher`,
    `IWidgetDropTarget` and `IWidgetHost` (views still read `AppServices`) likewise.
  - The first-run seed (`AppState.CreateDefault`) still names the clock, shortcuts, weather, meters,
    toggles, calendar, tasks and notes by their config types: it is the host's product decision, not
    a per-widget table, but when one of those moves Core cannot see its config any more, so the seed
    becomes data (ids plus config fragments read through `StateJson`, an absent id skipped).
  - The Debug gallery scenes (`EditBarRender`, `SwitchCheck`, `MotionRender`, `MenuRender`,
    `SettingsRender`) name widgets the same way; they turn into ids and each module's `Preview/`
    states as their widgets move.
  - `ProviderNames` on descriptors are still display strings ("CalDAV"); they become `ProviderId`s
    with the provider-gone screen. `WeatherConfig`, `QuickToggleConfig`, `PowerButtonConfig` and the
    other shared config bases move into the SDK with the first of their widgets.
  - Notices fragments (`NOTICES.md` per module): no module bundles third-party files yet.
  - Microsoft and Google as their own provider projects come with sign-in by strategy (11.2, step 11).
- **M4. Moves, one widget project per commit** (code two widgets share goes into the SDK first,
  Q16), whenever convenient and always when a widget migrates onto
  the kit (RSS, Mail, Tasks and the agenda move in the same series as their kit migration). Each is
  a refactor with the pixel diff. When the app declares no widget any more, the generator stops
  reading the compilation's own attributes (one path) and a conformance test asserts that the
  app and Core declare no widget modules.
  *M4 part A as built (2026-10-18): the enabling moves, no widget moved.* Each its own commit,
  Debug build green throughout. Into `Themia.Sdk.WinUI` (public, namespaces kept): `ItemMenu` and
  `ItemMenuEntry` with `MenuArtIcons`; `FluentLayout` (every row kind, `ColorPickerRow`, the fill
  rows, `ListEditor`), `ColorChoice`, `RowReorder`, `SettingRow` and the settings-search metadata,
  `PlaceSearch`; `RowFocus`, `WidgetItems.Mark`, `ConfirmFlyout`, `Notices`; `IWidgetDropTarget`
  over a new `IWidgetDrag`; `LaunchOutcome`; and the new `IWidgetHost` and `IShellLauncher`
  ([S-6913]). Into `Themia.Sdk`: the item menu's line layout (`QuickCommand`, `MenuLine`,
  `MenuSplit`, `ContextMenuLayout`; Core's `ContextMenus.cs` keeps the shell's `ShellCommand`
  menus), `KeyChord`, `MenuArt`, `Notice`, `FillChoice` (with `Alpha`, out of `DesignLook`),
  `HexColor`, `ColorPresets`, `ScreenPick` and the pick result, `SettingsSearch`, `ReorderKeys`,
  `DeskListOrder`, `PlaceLookup`, `WebInput`, `DropEffect`/`DropContent`, `ContactLinkKind`, the
  config contracts `ISetupRule`, `IPlaced`, `IContentAligned`, `IShownSettings`, the shared config
  bases `QuickToggleConfig`, `PowerButtonConfig`, `WeatherConfig`, `SkyPlaceConfig`, `DetailConfig`,
  and `UpdateCadence` with `HostCadences` and `RefreshPreferences` (the shared cadence a widget
  asks). What needs Win32 stays host code behind a seam the host installs once in `App()`, as
  `ThemeBrush` and `ItemFill` already were: the eyedropper (`IScreenEyedropper`), a menu line's file
  icon (`ItemMenu.InstallFileIcons`), the geocoder (`PlaceSearch.InstallLookup`), the OLE drag
  (`WidgetDrag : IWidgetDrag`); the press locator stays as the shell's `WidgetPress`. `FontPicker`
  stayed: only the host's design rows use it.
  `IWidgetHost` (one per card, `Shell/CardWidgetHost.cs`, handed to `IWidgetModule.CreateView(host)`):
  `Ticker`, `Dispatcher`, `Launcher` (`IShellLauncher`: `Open`, `OpenContainingFolder`,
  `OpenMailLink`, `OpenCalendarLink`, `OpenMeetingLink`, `OpenContactLink`, `OpenWindowsSettings`,
  `OpenApp`, `Eject`, `OutlookInstalled`, all `ShellLauncher`'s), `IsPreview`, `ShowAccounts()`. The
  12 views that opened things and the three that opened Settings › Accounts (and `OfficeStatePanel`,
  `DiskMeter`) use it now; no view names `ShellLauncher` or `AppServices.ShowAccounts`. Notices stay
  the SDK's static `Notices` and the keyboard lease the card's `IWidgetSurface` (one path each).
  The first-run seed is data (`FirstRunDesktop`: ids, grid rects, bare or not, config fragments
  merged over the default through `StateJson`, then copied so nested ids are fresh); it names no
  config type, a seeded id the build lacks is left out and logged ([S-893], tests unchanged but for
  the places list written out). Descriptors name their providers by `ProviderId` (`Providers`);
  search matches the ids, which normalise to the old display words, so search is unchanged; a
  conformance test checks each is registered. Tests: one `tests/Shared/RepoFiles.cs` replaces the
  seven `FindRoot` copies; the source scans (`ItemKinds`, `ConfirmFlyout`, `ContentAlignment`,
  `WidgetPage`) read `RepoFiles.ViewSources()` (the app's widgets, the SDK's widget parts, every
  module); `KitConformanceTests` add no menu but `ItemMenu`'s ([S-1740]) and colours made from
  numbers only in today's list of 11 files, which may only shrink ([S-822]).
  Evidence: Debug build 0 warnings; Core 7766 and module tests 57 green; the M2 render set
  against a fresh "before" built at `873248d`: 228 images, 0 differ; Release AOT
  publish 0 warnings (49.3 MB); Debug AOT publish 0 warnings and its `--render widget clock`,
  `--settings-png Widget:weatherNow`, `--render picker --search google` finish in 2-3 s, identical to the
  JIT renders.
  *M4 part B, group 1 as built (2026-10-18): the widgets with no host service.* Seventeen widget
  projects, one per commit, each its config, descriptor (on its module now), view, preview, settings
  page (`<Name>Settings.Rows`, the module's `SettingsRows`), rules, strings, glyph where only it drew
  it, SPEC section and tests: Stopwatch, Quote, Moon, Sun, Scratchpad, Countdown, Recycle Bin,
  Bluetooth, Shut down, Restart, Sleep, Hibernate, Lock, Sign out, Turn off display, Pomodoro and
  Clock (its XAML view compiles in the module library, as the spike showed). Namespaces unchanged;
  Core and the app name none of them but in the first-run seed (data, by id) and the Debug gallery
  scenes (by id; the edit bar scene names styles by name). Into the SDK first, each its own commit:
  `FlipCard` with `SystemMotion`; the sky library (`Core/Astronomy`) and `SkyParts`; `RoundButtonPart`
  with `RoundButtonFace`; `ControlKey` (each widget's own key map moved with it: `StopwatchKeys`,
  `QuoteKeys`, `PomodoroKeys`); `Glyphs` public; `SkyPlaceRows` (the Sun's and Moon's place line, on their properties menus since 2026-10-19);
  `ChromeFrame` (the flyout chrome, out of `EditBar`); `ColorPreset` named by `LocalText`;
  `RecycleBinState` with the bin's target and tooltip; the power rules (`PowerButton`,
  `PowerActionRules`, `PowerFace`), `PowerButtonView` and `ButtonInset`; the ringtones
  (`PomodoroSounds`, `SoundPlan`, `AlarmSound`, `PomodoroPhase`); `LocaleFormat.Am`/`.Pm`; the strings
  generator's `Plural(locale, …)`. Contracts added: `IWidgetHost.RecycleBin` (`IRecycleBin`, the
  host's one answer and Windows' own empty) and `IWidgetHost.Power` (`IPowerBackend`: the Win32
  calls on a desktop card, inert on a preview), and the `SoundCue` seam the host installs in `App()`
  (its `winmm` player). `Glides`, `HugRow`, `RotatedBox` and `WidgetParts` stayed: no group-1 widget
  draws with them (the meters, the mixer, the gallery, the online readouts do; they move with those).
  Strings were carried over by a script that copies each value verbatim (plural objects included)
  from every one of the 30 host files into the module's file of the same language and then removes
  it from the host (a key another host part still reads, or two widgets share, was copied instead);
  every move printed the same count for all 30 languages. A behaviour fix the moves surfaced, with
  its regression test: a folder no widget of the build is at home in is left out of the add menu's
  tree (it threw once Core's catalogue held no power button). Tests: a host test that needs a real
  widget (the seed, placement, the add menu, styles, setup, alignment, search, the place rows, the
  power family) moved whole into `tests/Themia.Modules.Tests`, which Core now grants its internals;
  `ConfigJson`, `StateRoundTrip` and `ModuleSources` (which reads module projects' views too) are in
  `tests/Shared`. Tests that carried the original app's tag numbers (the pomodoro's S01..S04, which
  are the root's geometry tags here) or no SPEC line at all (Bluetooth's S240..S244) got their tags
  written down in their module's SPEC.md; each power button got one tag of its own ([S-7400] ..
  [S-8000]) and a test. Evidence: Debug build 0 warnings after every commit (three intermediate SDK
  commits also built in a scratch worktree); Core 6471 and module tests 1309 green; the pixel diff of
  every moved widget against a "before" rendered at `11b9d8c` (every tier per state, light, dark and
  German, each style, the settings page in light, dark and German, the picker, menus, edit bar,
  motion; 342 images) identical but for one motion frame that also differs between two runs of the
  "before" build (`Sides-60ms`, an animation caught mid-way). Release AOT publish 0 warnings
  (49.5 MB); Debug AOT publish 0 warnings and its renders of the clock (XAML, from its module), a
  power button armed, Bluetooth's devices and the pomodoro's settings page finish in 2-4 s,
  identical to the JIT renders.
  *Deferred from group 1:* **AudioVisualizer**: its bars come from the host's WASAPI loopback capture
  (`AudioLoopback`, COM), a host service with no SDK contract yet; it moves with the system group,
  which brings the audio contracts (`AudioFeed`/`CoreAudio`) anyway.
  *M4 part B, group 2 as built (2026-10-18): the thirteen quick-setting toggles.* Thirteen widget
  projects, one per commit (`Themia.Widget.WifiToggle`, `.BluetoothToggle`, `.AirplaneModeToggle`,
  `.EnergySaverToggle`, `.NightLightToggle`, `.RotationLockToggle`, `.DoNotDisturbToggle`,
  `.SoundToggle`, `.MicrophoneToggle`, `.SpatialSoundToggle`, `.MonoAudioToggle`,
  `.ColorFiltersToggle`, `.GameModeToggle`), each its config, descriptor (on its module), its picker
  label and description in 30 languages as `<Name>ToggleStr`, its SPEC tag of its own ([S-8200] ..
  [S-9400], one hundred each, in the order of `QuickToggleRules.All`) and its test; no settings page
  (the style is the only setting, [S-1750]), no preview of its own (the shared view's states), no
  glyph of its own (the shared view draws all thirteen from `Glyphs`). Into the SDK first, each its
  own commit: the shared rules `QuickToggleRules` (with the decoders of what Windows answers, which
  the host's sources call, so their tests stay Core's unchanged), `ToggleGate`, `ToggleFace`,
  `SwitchFace` and `PixelRect` (out of `GridGeometry`; since 2026-11-21 `DipRect` and `DeviceRect`, [S-11894]) into `Themia.Sdk`; `QuickToggleView` with its
  Switch face and preview states into `Themia.Sdk.WinUI`. Contract added: `IWidgetHost.Toggles`
  (`IQuickToggles.Acquire(QuickToggle, changed)` → `IToggleSource`: `Reading`, `SetAsync`, `Refresh`,
  dispose to let go), keyed by the closed `QuickToggle` enum, which names the host's drivers, not
  widgets; the host's `ToggleHub` answers it (`HostToggles`; `ToggleLease` is the source). The
  drivers (`Services/Toggles/*`), `ReadingOrder`/`KeyFollow` ([S-3920], [S-3921]) and
  `NightLightValue` ([S-3919]) stay host code: only the host's sources use them, and the focus
  session holds do not disturb through the hub directly. The name on the tile and the state and
  reason lines stay in the SDK's `toggles` table (the shared view reads them for every kind, as the
  power view reads the actions' names); `QuickToggleRules.PickerLabelId`/`DescriptionId` went, the
  picker label being each descriptor's. Strings were carried over by the group 1 script, 2 keys a
  widget, the same count in all 30 languages each time (26 keys a language in all), none copied.
  Tests: the four toggle tests that ask the catalogue (kinds and back, the round trip, no header,
  names and labels in every language) moved into the module test host, the label read off each
  descriptor; the rest of `QuickToggleTests` (the decoders, the gate, the look, the face) stay
  Core's, unedited; no test was retagged. Core's test count drops by 82 rows: those four, and the
  six registry theories over Core's descriptors (`WidgetRegistryTests`) for each of the thirteen,
  which the module host's conformance theories now run per module.
  Evidence: Debug build 0 warnings after every commit, both test projects built and green at the
  first move, after six and at the end; Core 6376 and module tests 1378 green; the pixel diff against a
  "before" built at `26b35fa` (every toggle at every tier in each of the seven preview states in the
  default, light and dark themes and German; each style, Switch included, on, off, unavailable and
  under the pointer in both themes and on in German; the settings page in light, dark and German; the
  picker plain, German and searched, menus, edit bar in both themes, motion, Settings › Widgets and a
  settings search: 834 images) identical but for two images that also differ between runs of the
  "before" build: `Sides-60ms` (an animation caught mid-way, as in group 1) and the menu scene's
  `card-desktop-no-settings` (its first icon caught fading in; two "before" runs and two "after" runs
  each gave both variants). Release AOT publish 0 warnings (49.6 MB); Debug AOT publish 0 warnings and
  its renders of the night light toggle's Switch style, the microphone toggle off and the picker
  searched for "toggle" finish in 2 s, identical to the JIT renders. Manual passes owed: each toggle
  switching on a real desktop (never in a render or a test), as before.
  *M4 part B, group 3 as built (2026-10-18): the online widgets but RSS.* Six widget projects, one per
  commit (`Themia.Widget.RainNextHour`, `.AirQuality`, `.ExchangeRates`, `.WeatherNow`,
  `.WeatherForecast`, `.Stocks`), each its config (styles and enums with it), descriptor (on its
  module), view, preview, settings page (`<Name>Settings.Rows`; the weather family's place row with its
  clear button, [S-2848], through the SDK's `WeatherPlaceRows`), its own ladder, words and rules, its
  strings as `<Name>Str`, its glyph where only it drew one (air quality, exchange rates, the forecast),
  its SPEC section and its tests. Into the SDK first, each its own commit: the answers and their
  parsers the host's services produce and the views draw (`WeatherData`, `WeatherReport`, the air
  reading and wire, `RainNowcast` with its rules, which the host's request reads, `ExchangeRates` with
  `ExchangeRules`, which the ECB parser checks codes by, `TickerQuote`, `MarketQuote`, `ExchangeTime`,
  `QuoteMarket`/`QuoteRange`) and the parts they draw with (`HeroLayout`, `PartMetrics`, `Sparkline`,
  `GaugeLayout`); `IInterests` and `InterestsBuilder` with the online interests (`WeatherInterest`,
  `QuoteInterest`, `AirInterest`, `RainInterest`, `RatesInterest`, `OnlineCadence`; the builder keeps one
  typed list per interest kind, `Of<T>()`, so it names no source and Core's `SyncInterests.From` reads
  back the kinds the host serves; the weather rule is `WeatherInterests.For`, the stock, air and rain
  rules their configs' `Interest()`); the view parts (`HeroReadout`/`StatPart`/`WidgetParts`,
  `OnlineParts` with `InlineAge`, `GaugeDial` with `MeterBrushes` and the glides: `Glides` into
  `Themia.Sdk.WinUI`, `Glide`, `OkLab`, `SystemCadence`, `MeterPressure`, `FactStyle` into `Themia.Sdk`,
  the user's Smooth switch staying the host's `GlideSwitch` behind `GlideMotion.InstallSmooth`),
  `WeatherPlaceRows`, `WeatherSample` (the weather previews' one fixture), and later `WeatherGlyph`
  (the condition's glyph both weather widgets draw), `ReadoutLayout` and `LocaleFormat.GroupSeparator`
  (public, for the holding's parser). The shared online files were split per widget first
  (`AirLayout`/`AirText`, `RainLayout`/`RainText`, `RatesLayout`/`RatesText`; the measures the three
  share stay `OnlineLayouts` in the SDK). Contracts added: `IWidgetHost.Weather` (`IWeatherAnswers`:
  the conditions, forecast, air and rain), `.Quotes` (`IQuoteAnswers`), `.Rates` (`IRateAnswers`),
  each a `Fetched<T>` (now the SDK's) per want, the key it is synced under, `Show`/Refresh and
  `Updated(key)`, shaped on what the views called on `WebSync`; the host's `HostWeatherAnswers`,
  `HostQuoteAnswers`, `HostRateAnswers` delegate to `AppServices.WebSync`, or where it is not running
  (a debug render) to the services' caches, as the views did; and the `SymbolLookup` seam (the Stocks
  settings' search, the host's `MarketService.SearchAsync` installed in `App()`). `WebSync`,
  `AnswerSync`, the services, their caches and the vault shelves stay host code. Strings were carried
  by the group 1 script, the same count in all 30 languages each time: rain 13, air quality 43 (39 and
  the four `$englishOnly` units), exchange rates 14, weather now 17, the forecast 13, stocks 35 (each
  style area emptied went: `styles-air`, `-rates`, `-weathernow`, `-forecast`, `-stocks`); the source
  line, the weather tooltips, the place header, the WMO conditions and the quote's phase, zone and
  asset words stay the SDK's (shared, or read by SDK code). Tests: each widget's own into its
  `Tests/`; the SDK rules' (wires, nowcast, cross rates, quotes) stay Core's under their root tags; the
  side-by-side ones and the host rules a weather widget is the example of into the module test host
  (`OnlineFamilyTests`, `OnlineStylesTests`, `OnlineHostTests`, `SyncHousekeepingTests`,
  `ConfigSnapshotTests` whole); shared fixtures `OnlineReplies` and `StyleTiers` in `tests/Shared`; a new
  fixture test (`OnlineStateFixtureTests`) reads a state of the six widgets configured (places, styles,
  the index, the pair, the instrument with holding and colours, Fahrenheit), generated with the build
  from before at `011bda01`, with no repair, the same values, and writes it back unchanged. One retag:
  `S1100_the_readings_are_labelled_in_the_language_asked_for` is the weather module's `S722_` (a module
  test may only name its own tags); other tests changed only the call shape (`WeatherInterests.For`,
  `config.Interest()`, `new WidgetId("…")` for the descriptors that left Core, `AirLayout.Air` and the
  like). The [S-1116] allow list lost `stocks.extendedHoursDesc` (no longer the host's): the module host
  does not run that rule over module tables yet (left open). Core's test count 6043 (from 6376), the
  module host's 1732 (from 1378).
  Evidence: Debug build 0 warnings after every commit, both test projects built and green at the
  interests commit, after the view parts and after every move, and at the end; each move's render set
  compared at once against a "before" rendered at `011bda01` (0 differ each); the final pixel diff of
  306 images (every tier in each preview state and the empty one, light, dark and German, the fill
  sizes 120x80..1400x360, each style in each state in both themes and German, `--align`
  left/center/right where offered, `--place-cleared` tiers, the settings page plain, `--place-chosen`
  and `--place-cleared` in light, dark and German; picker plain, German and searched, menus, edit bar
  in both themes, motion, Settings › Widgets and searches) against the "before" build, rendered back to
  back, identical but for `Sides-60ms` and `card-desktop-no-settings`, which also differ between the
  "before" build's own runs (as in groups 1 and 2). Release AOT publish 0 warnings (49.6 MB); Debug AOT
  publish 0 warnings and its renders of weather now's tiers, a stock quote and the air quality page
  with a place finish in 4 s, identical to the JIT renders. Manual passes owed: each widget against its
  live service (a fetch, Refresh, offline with a restored shelf, a place in and outside Europe for the
  air index, a rainy hour, an ECB publication day and a weekend, a listed symbol through a session and
  its extended hours, a coin, the symbol search), and the region read in the packaged build.
  *M4 part B, group 4 as built (2026-10-18): the system widgets.* Twenty-one widget projects, one per
  commit: the seven meters (`Themia.Widget.Cpu`, `.Memory`, `.Battery`, `.Network`, `.Disk`, `.Ping`,
  `.Gpu`), the seven detail widgets (`.CpuDetails`, `.MemoryDetails`, `.TopProcesses`, `.NetworkDetails`,
  `.BatteryDetails`, `.PingDetails`, `.GpuDetails`), `.Drive`, `.RemovableDrives`, `.Brightness`, `.Mixer`,
  `.Volume`, `.Music` and `.AudioVisualizer` (deferred from group 1), each its config (styles and enums
  with it), descriptor (on its module), its part of the shared view or its own view, preview where it
  has one, settings page (`<Name>Settings.Rows`; none for the CPU, memory and battery details, Removable
  drives and the visualizer, as before, [S-1750]), strings as `<Name>Str`, its SPEC section and tests.
  First, each its own commit: a fix the user asked for, test first (the module test host runs the
  [S-1116] native-digits rule over every module's table, with the modules' allow list by widget and key;
  `stocks.extendedHoursDesc` is back on it). Then the SDK contracts, each an `IWidgetHost` member shaped
  on what the views called, the COM, WASAPI, WinRT and Win32 staying host code behind them:
  `System` (`ISystemFeeds`: `Watch(SourceId<T>, onSample, target)` → `IFeedWatch<T>`, `WatchSeries` →
  `ISeriesWatch`; the host's `SystemHub` implements it; null only before the host has started it, as
  `AppServices.System` was), with the hub's data into `Themia.Sdk` first (`FeedKey`, `SeriesPoint` and the
  history, `CoreHistory`, `MeterReading`, `SourceId` with the `Sources` table and its snapshots, the
  rules those snapshots carry, `SystemInterests` with `IReadsSystem` on each system config, so the
  host's switch over config types went and Core keeps `SystemInterests.From(state)` as a C# 14 static
  extension, its callers unchanged), `WatchSlot` and `SystemDrive.Root`; `Drives` (`IDrives`, the one
  `DriveService`); `Audio` (`IAudioOutputs`: subscribe, level, mute, the default-output switch; the
  shared `AudioFeed` over it); `Brightness` (`IBrightness`; `DeviceOf` added with the brightness move);
  `Media` (`IMediaSessions.Open` → `IMediaSession`); `Loopback` (`IAudioCapture`, the visualizer's
  capture). What a settings page lists from the host is a seam installed in `App()`, as `SymbolLookup`
  is: `DriveList`, `AudioDevices`, `GpuAdapters`; so are a process's executable (`ProcessPaths`) and a
  row's shell icon (`AppIconSource`, `ThemeOf` with it). The shared parts into the SDK, public,
  namespaces kept: the meters' `MeterSource` and `MeterFeed` (their views are each widget's own, [S-17862]),
  `BarList`/`TileGrid`, `CoreGraphGrid`, `SparkBand` (`SparkScroll` with the data), `MeterMenuLines` (was `MeterSettingsRows`),
  `GaugeConfig`/`MeterTiming`; `DetailView` and `DetailPart` (the unavailable state asks the part for its
  absent sheet, `DetailPart.AbsentSheet`, instead of naming the battery details), `DetailFace`,
  `FolderRealize`; the pairs' parts: `DriveIcon`/`DriveBar`, `AudioLook`, `AudioDeviceLine`,
  `GpuAdapterLine`, `PingHostLine` (were the page rows) with `HostAddress.DefaultPingHost`. Widget-only rules went with their
  widget (`PingWindow` to the ping details, `VisualizerLayout` and `SpectrumCanvas` to the visualizer,
  `HugRow` to the mixer); Core's `DetailConfigs.cs`, `DriveConfigs.cs`, `WidgetSettings.Details.cs` and
  the app's `Widgets/Meters`, `Widgets/Details` went with the last of their widgets. The recent
  behaviours are as they were (the renders below): the graphs' scroll one sample behind with the new
  point off-screen, the CPU's core graphs, the glides and the Smooth switch, the virtualized process
  list, the history caps, the mixer without a level meter, the disk with its header and no drive in
  its body. Strings were carried by the group 1 script, the same count in all 30 languages each time,
  163 keys a language in all: CPU 7, memory 7, battery 3, network 3, disk 8, ping 3, GPU 11, CPU
  details 2, memory details 2, top processes 11, network details 4, battery details 2, ping details
  12, GPU details 3, Drive 10, Removable drives 4, Brightness 9, Mixer 22, Volume 11, Music 20, the
  visualizer 9 (style areas emptied went: `styles-cpu`, `-memory`, `-gpu`); what two of them read (the
  meters' and details' shared words, the drive and device rows' words)
  stays the SDK's table. Tags: a tag whose tests test SDK rules stayed in the root under its tests,
  the config's tests under it moved into the module test host (`MeterHostTests`, `IoStylesHostTests`,
  `DiskHostTests`, `PingHostTests`, `DetailHostTests`, `DriveHostTests`, `WindowsPanelsHostTests`,
  `AudioHostTests`, `MusicHostTests`, `ItemKindsHostTests`), and the widget's own tags moved into its
  `SPEC.md`; a widget left with none of its own got one with a test ([S-9500] CPU details, [S-9600]
  memory details, [S-9700] top processes, [S-9800] battery details). No test was retagged; one changed
  its body: the GPU meter's `S433_a_new_meter_shows_the_first_adapter…` kept the meter's default, the
  details' default it also asserted moved to the GPU details' `S2431_` (a module test may not name
  another widget's config). Other tests changed only the call shape (`new WidgetId("…")` for the
  descriptors that left Core, `WidgetRegistryTests` over two descriptors still in Core). Found on the
  way and fixed in the moves' commits: the module host's items rule ([S-6570]) now follows SDK parts
  built of painting parts (the meters' shared view lays out the bars and tiles that paint); three Core
  tests that read two real widgets of the first-run desktop moved into the module host
  (`SettingsPageSyncHostTests`, `ItemTextHostTests`), the seed's meters being projects. A new fixture
  test (`SystemStateFixtureTests`) reads a state of all twenty-one configured, generated with the
  build from before at `d7dd3ae7`, with no repair, the same values, and writes it back unchanged.
  Core's test count 5780 (from 6043), the module host's 2024 (from 1770).
  Evidence: Debug build 0 warnings after every commit; both test projects
  built and green after every move and at the end; each move's render set compared at once against
  a "before" rendered at `d7dd3ae7`, and the final pixel diff of 698 images (every tier in each preview
  state, light, dark and German, the fill sizes 120x80..1400x360, each style in each state in both
  themes and German, the meters' `--tween 0.4`, `--progress 0.5` and `--span 30|300|3600` stills and a
  header-less tier, the settings page plain, dark, German and per style; picker plain, German and
  searched 17 ways, menus, edit bar in both themes, motion, Settings › Widgets and five searches)
  against the "before" build: 0 differ (the "before" rendered twice differed only in `Sides-60ms`, an
  animation caught mid-way, as in groups 1-3; it matched this time). Release AOT publish 0 warnings
  (49.9 MB); Debug AOT publish 0 warnings (82.8 MB, before 82.3 MB) and its renders of the CPU meter
  (sample, core graphs), the disk meter, the visualizer and the mixer's page finish in about 2 s,
  identical to the JIT renders. Memory: the Debug AOT `--check switch --busy` desktop (the system
  widgets, galleries and visualizer on two stand-in displays) sampled at 30, 60 and 90 s, twice each:
  153/153/153 and 154/154/154 MB private before, 153/153/153 MB twice after. Manual passes owed: each
  module's own `SPEC.md` names it (the meters and details on a live desktop, a laptop's battery, two
  GPUs, USB drives and shares, a DDC/CI monitor and a laptop panel, the mixer and volume moving real
  levels, a media player, the visualizer with music), never in a render or a test, which are inert.

  *M4 part B, group 6 as built (2026-10-18): the local-store widgets.* Ten widget projects, one per
  commit: `Themia.Widget.Clipboard`, `.Alarm`, `.FocusSession`, `.Notifications` (Windows' list behind a
  host service no other group claimed), `.Notes`, `.HabitTracker`, the three screen-time widgets
  (`.ScreenTimeApps`, `.ScreenTimeDonut`, `.ScreenTimeChart`) and `.Gallery`, each its config (styles and
  enums with it), descriptor (on its module), view, preview, settings page (`<Name>Settings.Rows`; none
  for Notifications, as before, [S-1750]), its own ladder where it had one in a shared rules file
  (`FocusSessionLayout`, `NotificationsLayout`, `ScreenTimeAppsLayout`, `ScreenTimeDonutLayout`,
  `ScreenTimeChartLayout`; Notes, the habit tracker and the gallery took theirs whole: `NotesLayout`
  with the markdown editor and its rules, `HabitDrag`,
  `GalleryArrangement`/`GalleryPlan`/`StickerOutline`), its strings as `<Name>Str`, its glyph where only
  it drew it (clipboard, alarm, focus, notifications, habit tracker, gallery), its SPEC section and its
  tests. Contracts first, each its own commit, an `IWidgetHost` member shaped on what the view called,
  the store and its persistence staying host code behind it: `ClipboardHistory` (`IClipboardHistory`,
  with `CopyText` for putting a row back), `Alarms` (`IAlarms`; `IAlarm` on the config, so the host's
  book and slots name no widget, the slots' collection Core's as an extension), `Focus` (`IFocusSession`;
  do not disturb stays held host-side through the quick-setting hub), `Notifications` (`INotifications`),
  `Notes` (`INotes`), `Habits` (`IHabitLists`; the host pool lost its in-memory mode, the preview holds
  its own lists), `ScreenTime` (`IScreenTimeSource`, public) and `Gallery` (`IGalleries` with
  `IGalleryWatch` and `IGalleryPicture`). A settings page has no card, so what it reads of the host is
  `SettingsHost`, installed at start (the notes, the habit lists, the screen-time history, the launcher a
  page opens a folder through, and `OwnPicker`, the settings window a page's file picker belongs to), as
  `DriveList` is; `ProcessPaths` gained an executable's display name (the screen-time sample's packaged
  apps). Into the SDK, the data the host's stores and the views share and the parts two widgets share,
  each its own commit: `ClipboardHistory` (with its entry and formatting), `ColorFormats`, `AlarmRules`,
  `FocusSessionRules`, `NotificationRules`, `NoteMeta`/`NoteRead`, `HabitLists` with `HabitRules`,
  `HabitPeriods` and `LocalDay`, `AddFooterRow` (the habit tracker and the task list),
  `ScreenTimeDay`/`ScreenTimePreferences`/`ScreenTimeRules`/`ScreenTimeLayout` (the measures the three
  share) and the configs' shared settings, the three screen-time widgets' shared view parts
  (`ScreenTimeShared`), their preview fixture (`SampleScreenTime`) and menu lines
  (`ScreenTimeMenuLines`, the settings rows until 2026-10-19), `PackagedApps`, `StickerRules`, `RotatedBox` with `StreamRotation` (the
  gallery and the video stream), `ControlKeys`, `ImageFiles`, `FolderFormatting` with `FolderEntry`,
  `FolderBrowse` (the properties menu's folder lines), `GallerySource`, `GalleryMemory` (the source key
  with the rescan interval), `GalleryStates`, `BingPhoto`; and `StateJson.Merged` (a config fragment over
  a default, out of the first-run desktop, so a debug scene names the gallery by id). The stores and
  files stay Core's and the host's, with their validation and tests: `NoteStore` (`notes/*.md`,
  `index.json`, the rename retry of [S-49]), `HabitListStore` (`habits.json`), `ScreenTimeStore`
  (`usage_stats.json`), the clipboard history in memory only, the alarms in the state. Recent behaviours
  are as they were (the renders below): the notes' focused text box with no fill or accent line, the
  habit tracker's rows, the clipboard history's caps. Strings were carried by the group 1 script, the
  same count in all 30 languages each time, 232 keys a language in all: clipboard 15, alarm 18, focus 15,
  notifications 14, notes 41, habit tracker 56, screen-time apps 11, donut 3, chart 8, gallery 51 (the
  style area `styles-habits` emptied went); what two of them read (the screen-time widgets' shared
  words, the alarm's snooze and dismiss the host's notice reads) stays the SDK's table. Tags: a tag
  whose tests test SDK or host rules stayed in the root under its tests, the config's tests under it
  moved into the module test host (`ClipboardHostTests`, `AlarmTests`, `WindowsPanelsHostTests`,
  `HabitHostTests`, `GalleryHostTests`, `GalleryPersistenceTests`,
  `ItemKindsHostTests`), the widget's own tags into its `SPEC.md`. No test was retagged; tests changed
  only their call shape (a ladder's new class, `GallerySourceKey.RescanInterval`, `new WidgetId("…")`,
  the registry test over two descriptors still in Core, RSS and Tasks). Found on the way and fixed in
  the moves' commits: the [S-1500] dialog scan read module settings pages as views (a page may ask in a
  dialog; `RepoFiles.IsSettingsPage`), and the notes editor's Latin-digit allowance moved to the module
  host's list. New fixture tests of the users' data, generated with the build from before at `d02d36bf`
  (made-up content): `LocalStoreFixtureTests` (a notes folder with mixed line endings and an empty note,
  `habits.json`, `usage_stats.json`: each loads with no repair and writes back byte for byte) and
  `LocalStateFixtureTests` (every local-store widget configured: no repair, the same values, written back
  unchanged).
  Core's test count 5377 (from 5780), the module host's 2423 (from 2024).
  Evidence: Debug build 0 warnings after every commit (the one SDK commit committed apart from its move,
  `71dde8c2`, also built alone in a scratch worktree); both test projects built and green after every
  move (scoped) and in full at the notifications move and at the end; each move's render set compared at
  once against a "before" rendered at `d02d36bf` (0 differ each but one clipboard popup, below), and the
  final pixel diff of 482 images (every tier in each preview state, light, dark and German, the fill
  sizes 120x80..1400x360, each style in each state in both themes and German, the `--keys` renders of
  the nine widgets that take keys, the settings page plain, dark and German; picker plain, German and
  searched nine ways, menus, edit bar in both themes, motion, Settings › Widgets and six searches)
  against the "before" build: 479 identical, 3 differ and each was proved flaky by rendering alone:
  the clipboard's `tiers-confirm-light-popup0` and the menu scene's `card-desktop-no-settings` (the
  "before" was rendered four at a time and caught a fade; three runs of the "before" build alone and the
  final renders are identical) and `Sides-60ms` (the "before" build's own runs give different frames,
  as in groups 1-4). Release AOT publish 0 warnings (50.0 MB, before 49.9 MB); Debug AOT publish 0
  warnings (83.0 MB, before 82.8 MB) and its renders of the habit tracker, notes being edited, the donut
  hovered, the alarm's page, the clipboard's question, a gallery grid, the notification list and the
  focus session holding do not disturb finish in 1-14 s, identical to the JIT renders. Found and left as
  it was: under Debug AOT only, a render of the gallery's `--state sticker` and the drawing of the
  clipboard's `--state confirm` popup never finish, in the build from before as in this one (JIT draws
  both); not a module question. Manual passes owed: each module's own `SPEC.md` names it (typing in two
  notes widgets, habits ticked in two trackers and the data folder, real clipboard traffic, an alarm
  ringing with its notification, a focus session with do not disturb, real toasts, a tracked week of
  screen time, a folder of photos and Bing's photo, the settings pages' pickers), never in a render or a
  test, which touch none of the user's stores.

  *M4 part B, group 7 as built (2026-10-18): files and launchers.* Four widget projects, one per commit:
  `Themia.Widget.RecentFiles`, `.VideoStream`, `.Shortcuts` and `.Folder`, each its config (styles and
  enums with it), descriptor (on its module), view, preview, settings page (`<Name>Settings.Rows`; none
  for Recent files, as before, [S-1750]), its own rules (`RecentFilesLayout`; `StreamArrangement`,
  `StreamWords` and `ShownWatch`; `ShortcutRules`, `ShortcutDrop`, `ShortcutLayout`,
  `ShortcutSelection`; `FolderColumns`, `FolderFilter`, `FolderGesture`, `FolderHistory`, `FolderLasso`,
  `FolderLayout`, `FolderMenu`, `FolderRules`, `FolderSelection`), its strings as `<Name>Str`, its glyph
  where only it drew it (Recent files, the camera, Shortcuts), its SPEC section and its tests. The
  widget ids left in Core and the app are RSS and the account widgets (Email, Calendar, Contacts,
  NextMeeting, WeekPlanner, Tasks). First, its own commit and Debug tooling only: the Debug Native AOT
  build preinitialises static constructors as Release does (`--preinitstatics` in the app's csproj);
  without it the runtime's reference-tracking callback (`TrackerObjectManager.WalkExternalTrackerObjects`
  → `FindReferenceTargetsCallback`) ran its class constructor inside the first garbage collection that
  found a XAML object, the constructor runner allocated, the allocation waited for the collection in
  progress, and the process hung for good with every thread waiting (found with a native stack dump of
  the hung process; seen as the gallery's `--state sticker` and the clipboard question's popup never
  finishing, both allocating enough to collect while the page is alive). Then the SDK, each its own
  commit: the parts the widgets share with the host (`FolderBadges`, `FileNames`, `FileDrops`,
  `SurfaceDrops`, `ItemClickMode`, `InstalledApp`, `RecentFile` with `RecentFileRules`, `VideoStreamRules`
  with `StreamTransport`, `StreamFit`, `HlsVariants`, the app layouts `AppLayoutModel`, `LayoutTree` and
  `LayoutPlan`, `SiteIcons.FaviconOf`; the shared files split per widget first: `RecentFilesLayout`,
  the stream's own rules, `LayoutWindows` and Core's `DropUrls` stayed apart), and the contracts, each an
  `IWidgetHost` member over the host's one service, the Win32, COM, OLE and sockets staying host code:
  `FileIcons` (`IFileIcons`), `FileClipboard` (`IFileClipboard`), `Folders` (`IFolders`: the listing, the
  watch, the repository's status, Explorer's New file types, a ZIP; `FolderWatch` is the `IFolderWatch`),
  `FileOps` (`IShellFileOps`: copy, move, recycle and rename with the shell's dialogs and undo, open, Open
  with, Properties, Show in Explorer, new folder and file, cloud pins, a shortcut's target; a drag out is the SDK's `ItemDrag`),
  `ExplorerMenus` (`IExplorerMenus`: the full shell menu, a verb, a file's Open with apps), `RecentFiles`
  (`IRecentItems`), `AppLayouts` (`IAppLayouts`, and `SettingsHost.AppLayouts`; the host's editor finds
  a layout item through `IHoldsAppLayouts` on the config, so it names no widget), `Streams`
  (`IVideoStreams` with `IStreamSink`), `InstalledApps`, `Favicons`, and `IWidgetDrag.ReadShellItems`;
  the records they carry went into the SDK with them. The Debug scenes name the four by id
  (`StateJson.Merged` fragments for the switch check's camera and the layout editor's demo layout), and
  `--render menu` draws the folder's menus through the module's preview (`IWidgetPreviewMenus`, new).
  Recent behaviours are as they were (the renders below): the folder's lasso, Explorer's menu with its
  two-tone icons, light dismiss, the right column visible, edit mode inert, double-click and Enter
  opening. Strings were carried by the group 1 script, the same count in all 30 languages each time,
  184 keys a language in all: Recent files 5, the camera 45, Shortcuts 56, Folder 78 (the `folder-menu`
  and `styles-folder` areas emptied went); what two of them, the host's layout editor or its file
  services read (the folder's sizes and Select all, the shortcut kinds, Open file location) stays the
  SDK's table; the native-digit allow list's two MP4 keys are the camera module's now. Tags: a tag
  whose tests test SDK or host rules stayed in the root under its tests (the Recent Items source, the
  camera's title, backoff, rotation, refresh, transports and HLS cap, the app layouts, the folder's
  search, columns, icons, git, selection keys, clipboard, operations, drops and watch), the module
  code's tests under it moved into the module test host (`DeskInfoHostTests`, `VideoStreamHostTests`,
  `ShortcutsHostTests`, `FolderHostTests`, and whole `FolderKindsTests`, `LauncherPersistenceTests`,
  `FillChoiceTests`, `ItemTextTests`, two `SettingsPageSync` tests that read real widgets of the
  first-run desktop); the Recycle Bin item's Empty ([S-4864]) moved with Shortcuts. No test was
  retagged or renamed; the bin's own rule test left `ShortcutsTests` for a new Core
  `RecycleBinStateTests`; tests changed only their call shape (`DropUrls.InText`,
  `SiteIcons.FaviconOf`, `new WidgetId("…")`). Found on the way and fixed in the moves' commits: the
  module host's round-trip conformance now lets a clone mint fresh nested ids (a Shortcuts clone gives
  its items new ids, [S-893]); the Recent files view still opened its folder through the shell directly
  (now `IWidgetHost.FileOps`). A new fixture test (`FilesStateFixtureTests`) reads a state of the four
  configured (three folders in their styles with their columns, a Shortcuts list with every kind of item
  and an app layout, a table, a camera with every setting changed and a fresh one), generated with the
  build from before at `c11f637e` in a worktree, with no repair, the same values, and writes it back
  unchanged. Core's test count 5026 (from 5377), the module host's 2772 (from 2423).
  Evidence: Debug build 0 warnings after every commit; both test projects built and green after every
  move and at the end; each move's render set compared at once against a "before" rendered at
  `c11f637e` (0 differ each), and the final pixel diff of 273 images (every tier in each preview state,
  light, dark and German, the fill sizes 120x80..1400x360, each style in each state in both themes and
  German, the `--keys` renders of the four, the settings page plain, dark, German and per style; picker
  plain, German and searched eight ways, menus in both themes with the folder's file, Open with, folder
  and background menus, the layout editor plain and empty, edit bar in both themes, motion, Settings ›
  Widgets and four searches) against the "before" build: 271 identical, 2 differ
  (`menu-dark/card-desktop-no-settings`, `motion/Sides-60ms`), both proved flaky by rendering alone:
  two runs each of the "before" and the final build alone are identical to each other and across.
  Release AOT publish 0 warnings (50.1 MB, before 50.0 MB); Debug AOT publish 0 warnings (82.3 MB,
  before 83.0 MB: the preinitialised statics) and its renders of the folder (web and the lasso), its
  page, the menus, Recent files, Shortcuts and its page, the camera and its page, the layout editor,
  the gallery's sticker and the clipboard's question with its popup finish in 2-26 s, identical to the
  JIT renders. Manual passes owed: each module's own `SPEC.md` names it (a real folder with the lasso,
  Explorer's menu, rename, delete, drag in and out, the clipboard with Explorer, a ZIP, OneDrive pins;
  opening files to fill Recent files and Remove from list; Shortcuts' drops from Explorer, browsers and
  the Start menu, reorder, drag out, a layout launched and edited; a real MJPEG, snapshot, MP4 and HLS
  camera), never in a render or a test, which touch no real file.

  *M4 part B, group 8 as built (2026-10-18): the account widgets.* Six widget projects, one per
  commit: `Themia.Widget.NextMeeting`, `.Contacts`, `.Calendar`, `.WeekPlanner`, `.Email` and `.Tasks`,
  each its config, descriptor, view, preview, page, its strings as `<Name>Str` (the same count in all 30
  languages: Next meeting 5, Contacts 22, Calendar 30, Week planner 8, Email 36 after the accounts row
  below, Tasks 85; the `styles-calendar` and `styles-email` areas emptied went), its SPEC section and
  its tests. Before them, each its own refactor commit: the shared data into the SDK (the office model
  and rules, the mail model and links, the task model, due dates and rules, `SyncProblem`,
  `SyncFreshness`, the account interests, `HostProviders`' ids, `AccountError`, `AccountInfo`,
  `CalendarConfig` with its enums, later `TaskEdits`, `LocalTaskLists`, `AccountException`,
  `TaskLayout` and `TasksStyle`), and the contracts, each an `IWidgetHost` member over the host's one
  service, the sync services, IMAP, MIME, Graph and Google staying host code: `Office` (`IOfficeSource`:
  calendars, contacts, meetings, `Synced`), `Mail` (`IMailSource` with its feed, `MailScreens`, the
  snapshot; `MailLimits.PerFolder`), `Tasks` (`ITaskSource`, `ITaskFeed`, `ILocalTaskLists`), and on the
  settings side `SettingsHost.Office`, `SettingsHost.Tasks`, `SettingsHost.AccountsWith(feature)` and
  the SDK's `OfficeSettingsRows` (the accounts, each account's calendars and colours, birthdays). A
  fixture test (`AccountStateFixtureTests`) reads a state of every account widget configured,
  generated with the build from before (`e0d31a3f`), with no repair, and writes it back unchanged.
  With Tasks the last widget left the app and Core: `WidgetConfigJsonContext`, the app's
  `WidgetSettings` and `Widgets/Modules` went, Core's tests run over a registry of none (a host with
  no widget reads and writes its state, [S-6903]; Core's registry checks over every widget moved to
  the module host's `WidgetRegistryHostTests`), and the registry generator reads only the referenced
  assemblies (THEMIAMOD005 for a module the host declares itself, [S-6901]). One kit decision applied
  as a behaviour commit, test first: the mail page chooses its accounts with `KitRows.Accounts`
  ([S-7063]), which changed four translated sentences in es, ja, pl and zh to the calendar pages'
  words. Evidence: Debug build 0 warnings after every commit; both test projects green at each move
  (Core 5161, module host 3361 at the end); each move's renders interleaved before / after / before
  again against `e0d31a3f` (`pngdiff --noise`): Next meeting 0 of 18, Contacts 0 of 8, Calendar 17 of 78
  and Email 20 of 69 by text antialias only, Week planner 1 of 13 by antialias, Tasks 2 of 47 by a
  scroll fade that came and went under three parallel renders (both builds rendered alone twice:
  identical); Release AOT publish 0 warnings (50.8 MB), Debug AOT publish (83.7 MB) and its renders of
  the six widgets, the agenda style and the six pages finish.

  *Kit migration of the account widgets: Email, the agenda and Tasks done (see "account widgets on
  the kit" in 11.2).* They moved with their views as they were. What each needs, as found: Email the kit's row looks beyond `Rich` (a
  compact two-line row and the Table look with its column header and user-ordered columns), inline
  hover actions (mark read, delete) on a row, the compose button in `KitHeader`, and `MailScreens`
  folded into `KitScreens` (its sentences are mail's own: a behaviour commit, test first); the
  calendar's agenda `KitOverflow.Page` with day groups and two columns (`CalendarFit`'s agenda rules
  into a `KitSpec`), `KitStatePanel` for the office states; Tasks a toggle lead, the inline rename
  editor, drag reorder and the add footer in `KitList`, and `RowFocus` in place of XAML focus (likely
  visible: the focus rectangle). Contacts, Next meeting and Week planner stay off the kit (not lists of
  a source's items in the kit's sense). Each is a refactor with a zero pixel diff or a split behaviour
  commit, as RSS was.

  - **Online, left:** none (RSS moved with its kit migration, 11.2).
  - **Account widgets:** done (group 8, above); their kit migration is open.
  - **Local stores:** done (group 6, above); each became a typed `IWidgetHost` member, no
    `IModuleService` was needed (every store is the host's one already, created at start).
  - **Files and launchers:** done (group 7, above); every host service they used is a typed
    `IWidgetHost` member, and the app-layout editor finds its item through `IHoldsAppLayouts`.
  - **What remains:** no widget is left in the app or Core; the account widgets' kit migration.
  - **Everywhere:** the Debug gallery scenes that name widgets (`EditBarRender`, `SwitchCheck`,
    `MotionRender`, `MenuRender`, `SettingsRender`) turn into ids and module `Preview/` states; the
    descriptor/config interim ends per widget; `ItemPalette` (the host's item engine) is reached only
    through `ItemFill`; the generator reads no attributes of the app's own (done, group 8).

### 11.2 The kit

Order, smallest risk first (after M1..M3; M4 moves interleave):

1. **Groundwork (refactors).** `RepoFiles` test helper; `KitConformanceTests` with today's allow
   lists. The key maps are not merged here: they differ at one edge (section 5.3), so the merge
   rides with the kit's key map and RSS's migration, as its own behaviour commit.
2. **SDK kit.** `KitItem`, `KitAction`, `KitMenu.Lines`, `KitKeys`, `KitLadder`, `KitScreens`,
   `KitFreshness`, `IKitConfig` with the `WidgetSetup`/`SyncInterests` arms; tested; no consumer yet
   beyond tests (new code, not a second path).
3. **WinUI kit with its first consumer: RSS.** `KitList`, `KitHeader`, `KitStatePanel`, `KitMenu`,
   `KitBinding` land in `Themia.Sdk.WinUI` together with RSS on them (and RSS moves into
   `src/Widgets/Themia.Widget.Rss/`, M4); `FeedLayout` becomes RSS's `KitSpec`; `RssView.Rows`
   and the view's own `RefreshSchedule` and `Process.Start` go. RSS is web-only, read-only, already
   double-click/Enter, and its rows are the richest simple case (columns, site icons, wrapping).
   The header age stays as it is in this step (it is RSS's look until step 7).
4. **Mail.** Needs the `Table` look with its column header, inline hover actions and the compose
   header button; `MailScreens` becomes a `KitScreens` caller and then goes; Mail's own accounts
   link and `FitEmptyState` go. The service (`MailService`, shelves, pending writes) is untouched:
   only the view moves.
5. **Calendar agenda.** `Overflow = Page`, day groups, two columns; only the Agenda style moves, the
   other four styles keep their views but share `KitHeader` and `KitStatePanel` (replacing
   `OfficeStatePanel`).
6. **Tasks.** The largest: the tick as a `Toggle` lead, rename and delete as typed actions, the
   inline editor and drag reorder as `KitList` extension points, the add footer ([S-3850]), and its
   focus moving from XAML focus to `RowFocus`. Settings' account rows become `KitRows.Accounts`
   (with Mail's and the Office pages' in the same commit series).
7. **Behaviour: the one stale rule** ([S-2612] rewritten, tests first): every kit widget and
   Weather/Stocks say staleness the same way: the problem glyph with one tooltip line per owner,
   the age on the Refresh menu line, no caution-coloured age in headers (section 5.5; decided, Q3).
8. **Behaviour: one open gesture** (decided, Q1/Q2): a click focuses, a double-click or Enter
   opens; Recent files and Notifications follow (and Recent files drops its own `EditMode` check,
   [S-1751] already covers it).
9. **Behaviour: the one failure vocabulary** (tests first): `FetchStatus` gains `SignInRequired`,
   `Forbidden`, `NotFound`; `AccountException.ToFetchStatus` stops folding them; their sentences.
   Mail, Tasks and the Office widgets say "sign in again" or "not allowed" where they said a generic
   problem: a visible change, with its SPEC lines.
10. **Service core, no service yet.** The strategy sets and the descriptor record, `ServicePager`
    (with `LinkPaging`), `ServicePolling`, `RateLimitScheme` with `RateLimitRules` reading it (its
    GitHub constants become the first scheme in a test; the existing rate-limit tests move to that
    scheme unchanged in what they assert), `ErrorScheme` with `ServiceFailures.Classify`, the
    GraphQL envelope, the `FormPost` transport, the replica contract (`IServiceReplica`), `KitMerge`.
    Tested on synthetic descriptors that mimic each of the three
    pilots' recorded replies, so a GitHub-shaped assumption fails a Linear-shaped test here, before
    any service exists.
11. **Sign-in by strategy (refactor for Microsoft and Google).** `ServiceSignIn` and a generic
    Accounts page add flow; Microsoft and Google get descriptors with `OAuthPkceLoopback`
    (`Localhost`/`Any`, no secret; `Loopback4`/`Any`, `BuildTime`); the ternaries go; the loopback
    listener takes a port list; `THEMIA_CLIENT_SECRETS` replaces `THEMIA_GOOGLE_CLIENT_SECRET`
    (`CLAUDE.md`, `docs/STORE.md`); `OAuthDeviceCode` (`DeviceCodeSession` restored from `e09beef^`
    with its tests), `PastedToken` and `AccountAuth.Token` land with tests and no provider yet. Zero
    visible change for the two existing providers; a live sign-in pass for both.
12. **`ServiceSync` and `ServiceClient`** with the `service` shelf kind (validation, purge, sweep)
    and replica entries.
13. **GitHub**, the first pilot (section 13), behind the user's answers to Q4, Q6 and Q7 (Q5 is
    decided): `src/Providers/Themia.Provider.GitHub/` (descriptor, wire, rules, queries, fixtures),
    then one widget project per commit. The GitHub App registration (Lometics) happens here.
14. **Linear**, the second pilot: its provider project, then its widget projects. Any line it needs
    outside its own folders is an SDK defect: fixed in the SDK first, in its own commit.
15. **Todoist**, the third pilot (Q11, Q12 decided): its provider project on the Sync API (replica,
    `FormPost`, sync token, local Today/Upcoming views), the console app registration with its
    build-time secret; the same rule.

Contacts (cards and search), Folder (Explorer semantics), the calendar grids and the meters stay
off the kit; they already have their own frameworks or needs no shared list serves.

*Kit as built (2026-10-18): steps 1..3, 7 and 8, with RSS.* Tags `[S-7000]..[S-7071]` in the root
`SPEC.md`, section "The widget kit (KIT)"; tests `tests/Themia.Core.Tests/KitTests.cs` and
`KitConformanceTests*.cs`.

- **Pure parts, `src/Themia.Sdk/Kit/` (`Themia.Sdk.Kit`).** `KitItem` (id, title, subtitle, preview,
  `KitLead`, `KitWhen`, `KitTone`, emphasis, `KitBadge`s, a `Uri` link, `KitGroup`), `KitSummary`,
  `KitIcon`; `KitItems.Clean` (no id or a repeated one dropped, `KitBounds`, links: http(s) for
  `webHosts: null`, https on the named hosts otherwise, never with user info; a summary's fraction
  clamped or dropped) and `KitText` (`Count` 999/1.2k/12k/3.4M never rounded up, `Age`, `When`).
  `KitAction` (`KitActionKind`: Open, OpenTo, CopyLink, CopyText, Toggle, Rename, Delete, Refresh;
  `Runnable`) and `KitMenu.Lines` to `KitMenuLine` (action, `QuickCommand`, `KeyChord`),
  `KitMenu.Primary`; `KitIcons` (every icon and kind to a `Glyphs` code point).
  `KitKeys.Decide(key, index, count)` to `KitKeyResult(KitKeyCommand, index)`. `KitSpec(Look,
  Optional, Untitled, Empty, Time, Overflow, MaxColumns)`, `KitShow`, `KitRowLook`, `KitOverflow`,
  `KitPlan`, `KitLadder.Plan(area, spec, shows)` with `RowEstimate` and `WholeRows`.
  `KitScreens.Decide(locale, accounts, chosen, outcomes, itemCount, empty, noMatch)` to
  `KitScreen(Kind, Sentence, OffersAccounts, HeaderProblems)`, `KitOutcome(Owner, Status, Detail,
  HeldAt, RetryAt)`, `KitAccount`, `KitAccountState`, `Targets`; `KitFreshness.Lines`,
  `RefreshLabel`, `When` (`SyncFreshness.When` delegates to it). `IKitConfig : ISetupRule` (Needs,
  Configured, AccountIds, Shows; its `NeedsSetup` is `KitSetup.Needed`). `IKitSource` (`Changed`,
  `Read()` to `KitRead`, `Busy`, `Show(refresh)`) and `KitRead` (items, outcomes, title, a refusal,
  web hosts, accounts, chosen): the seam the service layer's `ServiceSync` will implement.
- **WinUI parts, `src/Themia.Sdk.WinUI/Kit/` (`Themia.Sdk.WinUI.Kit`).** `KitList` (rich rows in
  columns, measured and shown whole under `ScrollFade`; `ItemFill`, `RowFocus` with the cursor kept by
  item id, `Fluent.Hover`; `ItemMenu.Attach` over `KitMenu`; a click focuses, a double-click or Enter
  runs the primary action; `KitKeys`; site icons through `IWidgetHost.Favicons`), `KitHeader`
  (problem glyph, ring, badge, one icon size), `KitStatePanel` (was `OfficeStatePanel`; Calendar,
  Contacts, Next meeting and Week planner use it), `KitBinding` (owns list, header and state panel;
  reads the source on attach and on `Changed`; decides, plans, draws; the language and age tick; the
  header title; the card's Refresh with its age; the action runner: opens through
  `IWidgetHost.Launcher`, copies through `IWidgetHost.CopyText`, Refresh through the source, the rest
  through the view's handler) and `KitRows` (`Accounts` over `KitAccountRow`/`KitAccountTexts`, which
  the Office pages' account rows now are; `InputBox`; `Count`; `Shows`).
- **RSS** is `src/Widgets/Themia.Widget.Rss/`: `RssSpec` (its `KitSpec`: rich, all four fields, three
  columns, ages; a feed entry as a `KitItem`; Open, Copy link, Refresh), `RssView` (a short kit view
  whose `FeedSource : IKitSource` reads `IWidgetHost.Feeds`), `RssSettings` (from `KitRows`),
  `FeedAggregate` (merge, outcomes, title). `FeedLayout` is gone (proved rung for rung equal to
  `KitLadder` before it went), so are `RssView.Rows`, the view's dead `RefreshSchedule` and its
  `Process.Start`. The SDK took `FeedParser`, `FeedInterest` and `SiteIcons.LooksLikeIcon`;
  `IWidgetHost.Feeds` (`IFeedAnswers`) is new.
- **Behaviour commits, each test first:** RSS opens through the launcher ([S-7062]); Open draws
  `Glyphs.Open`, not U+E8A7 whose Explorer art is "Show more options" ([S-7012]); Up and Left with
  nothing focused land on the first headline ([S-7020]); kit menus show Enter, Ctrl+C, F2 and Delete
  and the list takes Ctrl+C ([S-7011]); the one stale rule for RSS and the six online widgets
  ([S-7042], [S-7064]: no age in any header, the age on the Refresh line); one open gesture for
  Recent files and Notifications ([S-7065]). Two RSS fixes found on the way: the widget takes what the
  sync holds when it is shown (it said Loading until the next fetch, [S-1300]), and every feed
  answering with nothing is one "no articles" sentence.
- **Where it differs from the design above, and why.** One row look is built (`Rich`, the feed's):
  Line, TwoLine and Table come with their first widgets (Mail, the agenda, Tasks), so none is unused
  code. `KitPlan` carries no `Rows`: rich rows are measured, so the list fits whole rows itself.
  `KitKeys` reads the list in reading order (Left and Right step like Up and Down, as `ItemCursor` did
  for RSS) and has no `Page` overflow yet (the agenda brings it). `KitMenu` puts the web pages and the
  copies in the item's own group with Open (one separator less than the table in 5.2, so RSS's menu
  kept its shape); a line without what its kind needs is shown disabled rather than left out (RSS's
  Open and Copy link on an entry without a link were disabled before). `KitScreen` has a `NoAccounts`
  kind (the card's Set up) and a `Refused` screen (input the widget's own rules refuse); Loading keeps
  its sentence (RSS showed one); `OffersGrant` and a sentence for `RetryAt` wait for the service
  layer. `FetchStatus` did not gain `SignInRequired`, `Forbidden` or `NotFound` (step 9):
  `KitAccountState` carries the account's state until the service layer classifies replies.
  `IKitConfig` has no `Interest`: the config's `IInterests` already says what is synced. RSS's item ids
  are positions in the merged list, so its cursor stays on the place it was, as before. `KitBinding`
  takes the tick interval from the view (RSS redraws its ages on the feeds' cadence, as it did).
  The online widgets' header tooltip no longer names the data's source; their settings pages do.
- **Evidence.** Debug build 0 warnings after every commit; Core 5095 and module tests 2807 green at the
  end; the RSS pixel diff of 43 renders (six preview states added first, Debug only, on `.example`
  sites so no icon is ever fetched: tiers in default, light, dark and German, fill sizes, `--keys`,
  the settings page in both themes and German, Arabic and Japanese tiers, picker and settings
  searches) 0 differ after the refactor and after the move, against a "before" at `9b5098e9`. The
  M4 groups' `compare.py` checked only the alpha channel (`Image.getbbox` of an RGBA difference looks
  at alpha alone); `TestResults/kit1/compare.py` compares colour and alpha, and every diff here was
  run again with it. Behaviour renders before and after: `TestResults/kit1/behaviour/` (`stale/`,
  `stale2/`, `keys/`, `open/`). Release AOT publish 0 warnings (50.2 MB, before 50.1 MB);
  Debug AOT publish 0 warnings and its renders of RSS (sample and stale tiers, its page) and weather
  now stale finish in about 4 s, identical to the JIT renders.
- **Left then for the service-layer agent:** steps 9..12 and the account widgets (see below).

*Account widgets on the kit (2026-10-19): Email (all three styles) and the calendar's agenda.* Tags
`[S-7013]`, `[S-7032]..[S-7036]` (root `SPEC.md`, KIT), Email's `[S-6420]`, `[S-6421]`, Calendar's
`[S-3650]..[S-3652]`; tests `KitLinedTests`, `KitPagesTests`, `KitAccountWidgetTests` (Core),
`MailSpecTests`, `AgendaSpecTests`, `CalendarFreshnessTests` (module host).

- **Kit gaps built first, each its own commit with tests.** The lined looks: `KitRowLook.TwoLine`
  (stacked rows going one `Line` on a strip, with inline actions that swap in for the time on the
  hovered and focused row at the slot's one width, `KitLadder.LineBoxes`) and `Table` (the user's
  columns, `KitColumn`, column titles from the spec, `KitLadder.TableColumns`); `KitTime.Compact`
  and `Stamp` (Mail's times, `MailTime` delegates); `KitItem.Tooltip`; `KitShow.Badges`;
  `KitChoices` (fields, preview lines, columns) and `IKitConfig.Choices`; `KitActionKind.Change`
  and an Open/OpenTo the view carries out by id ([S-7013]: the account widgets keep their writes;
  kit services stay read-only); `KitHeaderButton` (a header view button with a choice menu: Mail's
  compose and sort), `KitRead.Count` and `Notes` (a change waiting or refused); the paged look
  (`KitOverflow.Page`, `KitPages`, `KitDays`, `KitGroup.Selected`) with the `Schedule` row
  (`KitSchedule`, the time column measured from `KitSpec.TimeLabels`, the stripe through
  `HexBrush`), `KitList.Decorate` (a view's own per-row hook), `Disclosure.SecondLines`,
  `SyncProblems.ToFetchStatus`. Mail's ladder (`MailLayout`) and the agenda's (`CalendarFit`'s
  agenda rules) were proved equal to the kit's, rung for rung, then went.
- **Refactors, zero pixel differences** against `c513c56b` (the start plus Debug preview states:
  Email `stale`/`offline`, Calendar `stale`/`empty`, Tasks `stale`), `pngdiff --noise`, before /
  after / before interleaved per render: Email onto `KitList` (94 renders: tiers, three styles,
  seven states, dark, light, German, fill sizes, keys, settings pages; 0 differ, 3 noise); the
  agenda onto the paged `KitList` (63 renders of the agenda and month; 0 differ). Its rows keep their
  layout with a focus ring laid over them (no border in the layout: a 1.5px ring and fractional
  padding rounded the stripe a pixel off). Renders under six parallel jobs showed sub-pixel
  differences that serial renders of both builds did not: four jobs is the safe load.
- **Behaviour commits.** Email's menu and keys are the kit's (KitMenu's order with Copy subject and
  Delete in the icon row, the keys shown; Left/Right step, Ctrl+C copies the subject; tested in
  `MailSpecTests`). Email is a kit view (`KitBinding` over `MailKitSource`): the kit's screens and
  state panel, the one stale rule, `MailScreens.Decide` and mail's own 24 failure sentences gone in
  30 languages; renders change only in the stale and offline states
  (`TestResults/kitacc/cmp-em4`). Calendar: `KitHeader` for the problem glyph and ring in every
  style, the kit's words and the age on Refresh (renders unchanged); the agenda's one open gesture
  and the kit's cursor keys (`TestResults/kitacc/cmp-cal7`, `style-agenda-keys`). The Up-with-no-
  cursor rule: Email and the agenda land on the first row (the agenda's on the page on screen).
- **Where it differs, and why.** The calendar is not an `IKitConfig` (its other four styles keep
  their own views, so its view is not a thin kit view, [S-7069]); only the agenda's rows are the
  kit's, and the header's glyph and ring. Mail's ring shows only for a refresh the user asked for
  (its source's `Busy`), as before. Header view buttons are subtle buttons, not items (the item
  layer is for items, [S-6570]). The problem glyph keeps no width gate of Mail's own (the kit's one
  header): at 120px it takes the folder name's room. Mail's lists still scroll under the fade over
  the whole slot (its look), the rich look still fits whole rows.
- **Tasks (2026-10-19), after the above.** Kit gaps first: `KitKeys` MoveUp/MoveDown; the primary
  action of an item with no Open is its Rename (a task opens for editing); a toggle without a state is
  a plain line (`KitAction.Checked` nullable); `RowFocus.Overlay` (the ring laid over a row, so it
  takes no room: the agenda's and Tasks' rows); the `Check` look (`KitChecks`: Tasks' ladder proved
  equal to `TaskLayout.Plan` rung for rung, then gone; `KitLead.Check`, `KitDue`, `KitRowsPanel`
  and `KitListHost` (Tasks' panel and whole-line host, now the kit's), the optimistic toggle, rename
  in place with Tab, the add row, drag reorder within a group, `KitList.Overlay`); `KitStatePanel`'s
  own way out (`[S-7039]`). Drag reorder is the kit's: it is a slot order of the rows panel the kit
  already draws, with nothing Tasks-specific in it. Behaviour commits, each with renders: the one
  stale rule (`KitHeader`, `TaskFreshness`; renders unchanged; the S-7042 allow list is now empty);
  the ring instead of XAML focus and the system focus rect (only the keys renders change:
  `TestResults/kitacc/cmp-t2`); the kit's menu and keys (Enter renames rather than ticks, Space
  ticks; `TaskLayout.Decide` gone); the kit's state panel (`TestResults/kitacc/cmp-t6`: the
  failed and nolocal states keep their link at every size). Refactor: the rows onto `KitList`
  (58 renders against `675ebdcd`, 0 differ in serial renders; the done fade differs between two
  runs of the before build itself under load). Tags `[S-7037]`..`[S-7039]`, Tasks' `[S-615]`..`[S-617]`
  (606..609 are retired). Where it differs: Tasks is not an `IKitConfig` and not a `KitBinding`
  view (its source resolves the default list asynchronously, has a list on this PC, and screens the
  kit's screens do not have: no lists, start a list, try again), so [S-7069]'s thin-view check does
  not cover it; its rows, header and state panel are the kit's.
- **Owed, live:** a signed-in Microsoft, Google and IMAP account for Mail (the three styles, quick
  actions landing on the server, compose from several accounts, a refusal as a header note); a
  signed-in calendar for the agenda (double-click opening Outlook or the provider's page, the links
  across widgets, paging by keys); a signed-in To Do and Google Tasks account and a list on this PC
  (ticking, renaming with Tab, adding several in a row, dragging in one and two columns, Alt+Shift
  moves, Today's list names), and the showcase views on the live desktop for all three.

*Service layer as built (2026-10-18): steps 9..12.* Tags `[S-9900]..[S-9931]`, root `SPEC.md`
section "The service layer (SERVICES)"; tests `ServiceLayerTests`, `ServiceSignInTests`,
`ServiceSyncTests`, `RateLimitRulesTests`, `AccountOAuthTests` (Core) and
`DescriptorConformanceTests` (module host). A fresh tag block (`9900`..) because the kit's own
(`7000`..`7099`) had 28 numbers left and `7400`..`9800` were the power buttons' and toggles'.

- **Step 9, the one failure vocabulary.** `FetchStatus` gained `SignInRequired`, `Forbidden`,
  `NotFound` (each a sentence in 30 languages, none retried on the cadence); `ToFetchStatus` folds
  only server failures and bad bodies into "unexpected", a gone account into "not set up". A
  throttle's `RetryAt` is used at last: `SyncSchedule.Failed(…, retryAt)` and
  `AccountFailures.Failed(schedule, ex, now)` in mail, office and tasks. Mail says its own "sign in
  again" for the new status (its sentence for the old folded one).
- **Step 10, the core, no service** (`src/Themia.Sdk/Services/`, namespace `Themia.Sdk.Services`):
  `ServiceDescriptor` (init-only data: provider, feature, cadence row, `TransportKind`,
  `ApiRoot`/`ApiRootRule`, `ProviderSignIn`, `Identity` (an `IServiceIdentity` query), pinned
  headers, `RateLimitScheme`, `ErrorScheme`, `FreshnessHints`, `AnonymousRule`, bounds, `WebHosts`,
  `IdleFloor`); the auth set (`OAuthPkceLoopback` with `LoopbackRule`, `ClientSecretRule`,
  `RefreshRule`, `AuthorizeExtras`, `ScopeOnToken`, `IdentityEndpoint`; `OAuthDeviceCode` with
  `GrantPage`; `PastedToken` with `TokenShape`; `AnonymousAuth`; `TokenScheme`, `ScopeSeparator`);
  `ServiceRequest`/`ServiceBody`/`ServiceReply`, `PageAt`, `KitChunk`, `KitPage`, `IServiceQuery`
  (+ `IServiceQuery<TWire>` parsing through the service's context, naming the first path that
  broke), `IServiceStep`; `PagingKind`, `LinkPaging`, `ServicePager` (count, bounds, empty page, end,
  loop), `ServicePolling.NextPoll`; `ServiceFailures.Classify` to `ServiceVerdict`; `GraphQLEnvelope`
  (request and answer, partial data by the list's path), `FormBody`; `ServiceInterest`;
  `IServiceReplicaQuery`/`ReplicaMerge`/`IReplicaView` with the typed base
  `ServiceReplica<TReplica, TWire>` (where it differs: the host holds a replica as the provider's own
  JSON, so the host's sync never needs the provider's types); `KitMerge`; `ClientSecretRules`;
  `OAuthRequests` (the members' requests from their data), `IdentityAnswers`, `DeviceGrant`,
  `SignInKinds`, `ServiceRoots`. `RateLimitRules` moved into the SDK (namespace kept) and reads a
  scheme: its GitHub constants became the test's GitHub-shaped scheme, its tests asserting what they
  did; the host's providers read `RateLimitScheme.RetryAfterOnly` (a 429, or a 403 with
  `Retry-After`: what they honoured, minus GitHub's budget headers). Tested on GitHub-, Linear- and
  Todoist-shaped descriptors and replies.
- **Step 11, sign-in by strategy.** Microsoft and Google are their browser members (data in
  `OAuthClients`); `SignInWithBrowserAsync` is one path with no provider named (no ternaries), the
  refresh request is built from the member that signed the account in, who signed in is the member's
  `IdentityEndpoint` (the Graph and userinfo wire types went), the loopback takes a port list, and
  `THEMIA_CLIENT_SECRETS` (`google=…;todoist=…`, validated whole by the build and parsed by
  `ClientSecretRules` in the app) replaced `THEMIA_GOOGLE_CLIENT_SECRET` (CLAUDE.md, README,
  docs/STORE.md; a build with a dummy value proved the semicolon reaches the constant verbatim). The
  device code (`DeviceCodeSession`, `DevicePoll`, `DeviceStep` restored from `e09beef^` with their
  tests and strings, 21 languages added) and the pasted token run in `AccountService`
  (`SignInWithDeviceCodeAsync`, `AddPastedTokenAsync`) with the descriptor's identity request; an
  account records the member kind that signed it in (`signIn` in `accounts.json`, absent for a
  provider's only flow, so the accounts fixture writes back byte for byte), a pasted token is
  `AccountAuth.Token` (never renewed), and its scheme (`Bearer` or `Raw`) comes from its member. The
  Accounts page's Add menu lists every provider with sign-in members, a provider's first member's
  panel shows with links to the others (the device code large with Copy and its page; the paste box
  with its token page), and an account whose service grants per resource has a grant-page row.
  Where it differs: there is no `ServiceSignIn` class of its own; its methods are the account
  service's, which owns the store, the secrets and the single-flight refresh. A rotating refresh
  token whose write fails is kept in memory and is what the next refresh sends (the store already did
  this; now stated, [S-9914]). Microsoft and Google stay declared in Core (`HostProviders`): their
  mail, calendar, contacts and tasks sources are host code that names them.
- **Step 12, `ServiceSync` and `ServiceClient`.** The engine is in Core
  (`src/Themia.Core/Services/`): `ServiceClient` (steps, conditional bodies, bucket blocks, the one
  classifier, a 304 from the held body, GraphQL unwrapped, the one paging loop, replica syncs with a
  refused token answered by a full read), `ServiceMemory` (bodies, blocks, steps; in memory only),
  `ServiceEntries` (the pure sync state: entries per provider, account and query from the
  interests, cadence and floors, Due/Complete/Force/Wake, `Read` to a `KitRead` with the accounts'
  states and the grant page, the shelf) and `FixtureReplay` (recorded answers as a transport). The
  app's `ServiceSync` (`src/Themia.App/Services/Kit/`) is the glue: interests, accounts, the ticker
  at a minute, network wake, the sealed `service` shelf per account (`SyncKind.Service`, purged and
  swept with the rest) and one `IServiceSource` per widget (`IWidgetHost.Services`); the transport is
  `AccountService.SendServiceAsync` (pinned headers, the member's token scheme, an account's own
  root, no throttle retries: `AccountHttp` gained `retryThrottles: false`, the typed `If-None-Match`).
  Where it differs: the client and the entries are Core, not App, so the "Polling" rules are unit
  tests over recorded replies rather than a manual pass; the network itself stays App code. A preview
  card's sources replay the provider's `Fixtures/<state>.json` (`FixtureServices`, Debug only; the
  provider props copy fixtures under `Fixtures/<Provider>/`), giving every kit widget the standard
  state names. `KitScreen` gained `Grant` (`OffersGrant`) and a throttle's line says when it asks
  again; `KitRead` gained the rules' empty sentence and the grant page; `KitStatePanel` draws the
  grant link beside the Accounts link.
- **Conformance added.** Descriptors over the registry ([S-9930]); Polling over source ([S-9931]:
  the service path, the transport and the classifier each named only where they may be); the
  generic-kit rule ([S-7071]) now covers the service layer in the SDK, Core and the app, and its
  allow list of service headers outside providers lost `RateLimitRules.cs`.
- **Evidence.** Debug build 0 warnings after every commit; Core 5227 and module tests 2823 green at
  the end; the Accounts page rendered with the browser card (Google) and the two new panels in both
  themes (`THEMIA_DEBUG_ACCOUNTS_FLOW=device|paste`); Release AOT publish 0 warnings (50.8 MB, before
  50.2 MB). No sign-in, request or account was used: a live pass is owed (below).
- **Owed, live:** Microsoft and Google sign-in and token renewal after the refactor (the requests
  are proved equal field for field, the flow is not run); an official build with
  `THEMIA_CLIENT_SECRETS` signing in to Google; each pilot's members once it exists (device flow
  and grant page, PKCE loopback, pasted keys), rate limits on the wire.


## 12. Design decisions and open questions

### Decisions

- **Shapes.** One shape is built now: **List** (`KitList`), with an optional summary line, groups,
  columns, scroll or page overflow, and four row looks (line, two-line, rich, table). It covers
  Mail, Tasks, the agenda, RSS, notifications, recent files and every list of section 13. **Stat** (one
  figure with a caption and a band, for a repository's stars or a service quota) is designed (it is
  `HeroFit` plus `KitHeader` and `KitStatePanel`) and built when the second widget needs it, not
  before. **Rejected:** a separate Grid shape (a grid of the same items is the List with columns;
  the photo, shortcut and folder grids have gestures no shared part should guess), a Tabbed shape
  (two lists are two widgets), a master-detail shape (a detail pane is the service's own job,
  [S-666]), and putting the calendar grids or meters on the kit (they have their own rules already).
- **Composition, not inheritance.** Views own a `KitList` and a `KitBinding`; no generic XAML base
  class (CsWinRT and AOT), no virtual hooks to override and get wrong.
- **Read-only services, web actions for writes.** A kit service never sends a write; the item
  offers "<verb> on <Service>" opening the right web page through `ShellLauncher`. Tasks and Mail
  keep their own writes (they are the user's own data), through their existing pending-write queues.
- **The offline store, not a cache folder.** Service items live in sealed shelves per account
  ([S-2602]); conditional-request bodies live in memory only.
- **Cadence is global per service** ([S-3780]): one value, set on any of its widgets' pages; conditional requests
  make a short cadence cheap where the service answers 304 for free.
- **Tags.** The kit takes `[S-7000]..[S-7099]`; GitHub `[S-7100]..[S-7199]`, Linear
  `[S-7200]..[S-7299]`, Todoist `[S-7300]..[S-7399]`; each later service the next hundred. The
  retired GitHub tags (including the unlisted [S-615]..[S-629] and
  [S-745]..[S-749], to be added to [S-1902]'s retirement line) are not reused.
- **Services are data plus rules.** The service layer is closed strategy sets chosen by a
  descriptor (section 5.7); a service writes no App code and no branch in shared code. Proven on
  paper against GitHub, Linear and Todoist (section 13) before anything is built.
- **No "updated since" deltas.** Incremental reads only through a service's own sync token; a
  high-water filter misses items that leave a filtered set.
- **Web links only.** Item links and web actions open https pages on the descriptor's `WebHosts`;
  app URL schemes are not offered.
- **Fixtures out of views.** Preview states come from recorded answers replayed through the real
  rules; `*.Preview.cs` partials disappear from widgets as they migrate.
- **Widgets and providers are projects** (section 4): glob project references plus a generated
  static registry; ids instead of closed enums, validated at build time and on every load; one JSON
  union built from every module's own context; strings, tests, fixtures and SPEC per module.
  Proven by the spike under Native AOT (section 4.11). Rejected: `[ModuleInitializer]`
  registration (runs lazily under CoreCLR, eagerly under AOT), runtime plugin loading, reflection.
- **Row click (Q1, Q2).** A click focuses; a double-click or Enter opens the item. Every kit
  widget, and Recent files and Notifications follow (section 11.2, step 8).
- **One stale rule (Q3).** The problem glyph, its tooltip one line per owner ("Work: No network ·
  updated 10:42"), the age on the Refresh menu line; no caution-coloured age text in headers.
- **GitHub (Q5).** A GitHub App with device flow: read-only repository permissions, expiring user
  tokens refreshed without a client secret, installed per organisation or repository; a pasted
  fine-grained token as the fallback. No notifications widget, so no OAuth app.
- **Unknown widget id (Q15).** Dropped on load with a logged notice; no placeholder card. Not a
  recoverable error in the sense of `CLAUDE.md`, so dropping it is not "deleting user data on a
  recoverable error" (section 4.5).
- **Project granularity (Q16).** One project per widget. Shared UI elements and any code several
  widgets share live in Themia's core (`Themia.Sdk` / `Themia.Sdk.WinUI`), never duplicated into
  widget projects and never in family projects (section 4.2).
- **Namespaces (Q17).** Files keep their `Themia.Core.*` / `Themia.App.*` namespaces when they move
  into the SDKs (pure moves, callers and tests unedited); only new types use `Themia.Sdk.*`.
  Renaming happens incrementally later, if at all.
- **Todoist's day (Q18).** "Today" is the day in the time zone set in the Todoist account
  (`user.tz_info`), as Todoist's own app shows it (section 13.3).
- **Todoist (Q11, Q12).** A console-registered app with a build-time client secret
  (`todoist=` in `THEMIA_CLIENT_SECRETS`), scope `data:read`; a pasted personal token last. Data
  through the **Sync API**: one replica per account, kept fresh by sync tokens, and Today and
  Upcoming computed from it by Todoist's own rules in its provider project (section 13.3).

### Open questions for the user

Resolved and folded in above: Q1, Q2, Q3, Q5, Q9, Q11, Q12, Q15, Q16, Q17, Q18.

- **Q4. Which GitHub widgets first?** Candidates (no notifications, Q5): review requests, assigned
  issues and pull requests, a repository's open pull requests, a repository's issues, releases,
  CI status (workflow runs). The paper test uses review requests and CI status.
- **Q6. GitHub Enterprise.** Support an Enterprise server address per account (the old widgets did,
  through `ApiBaseUrl`; the descriptor has `ApiRootRule.PerAccount` for it), or github.com only for
  now? With a GitHub App, an Enterprise server needs its own app registration on that server.
- **Q7. Without an account.** The old repository widget read public repositories anonymously (60
  requests an hour per IP, 15-minute floor). Keep anonymous public reads for repository widgets
  (`AnonymousRule.PublicReads`), or always require an account?
- **Q8. Languages.** Ship a new widget with all 30 languages translated in the same change, or
  English first (keys in `$englishOnly`) and translations in a follow-up?
- **Q10. Migration appetite.** Order: modules M1..M3 (section 11.1), then the kit with RSS, Mail,
  the agenda and Tasks as zero-change refactors, then GitHub. Or GitHub right after RSS (the kit
  proven on one old and one new widget), with Mail and Tasks later?
- **Q13. Linear's loopback redirect.** Linear's docs do not say whether a registered
  `http://127.0.0.1/...` redirect matches any port. If not, the descriptor uses
  `LoopbackPort.Fixed` with two or three registered ports. To be checked when the app is
  registered.
- **Q14. Todoist's console redirect.** Whether a console app's redirect may be `http://127.0.0.1`
  and whether its port must match is not documented; checked in the console at registration (the
  descriptor has `Fixed(ports)` if it must).

## 13. Paper test: GitHub, Linear, Todoist

Each service below is written as if it were being added today, as a provider project (section 4)
using only what section 5.7 allows a service to add. Facts come from the services' own developer docs (read 2026-10-17, sources in
section 14); a fact marked *unverified* was not stated in the docs and is checked against a
recorded reply or at registration. The "kit changes this service forced" lists are the changes the
first draft of the kit needed; each is folded into sections 5 and 6 above, so every list ends with
**open: none**. Updated after the user's decisions (Q5: GitHub App, no notifications; Q11/Q12:
Todoist console app, Sync API).

### 13.1 GitHub (REST v3)

**Facts.** REST JSON at `https://api.github.com/`, version header `X-GitHub-Api-Version` (supported:
`2026-03-10` and `2022-11-28`, the latter until 2028-03-10) [G1]. Paging by `Link` with `rel="next"`,
`per_page` usually at most 100 (notifications 50) [G2][G5]. Conditional requests with `ETag`/
`If-None-Match` and `Last-Modified`/`If-Modified-Since`; an authorised 304 does not count against
the primary limit; respect `x-poll-interval` [G3][G5]. Limits: 5,000 requests an hour signed in,
60 anonymous per IP; headers `x-ratelimit-limit`, `-remaining`, `-used`, `-reset` (epoch seconds),
`-resource`; a primary or secondary limit answers 403 or 429; secondary: `retry-after`, else the
reset when remaining is 0, else at least a minute [G4]. Search has its own budget: 30 a minute
signed in, 10 anonymous, at most 1,000 results; a GitHub App user token needs `is:issue` or
`is:pull-request` in an issues search (422 otherwise) [G6]. Sign-in: device flow for OAuth apps and
GitHub Apps (enabled in the app's settings; `POST https://github.com/login/device/code`, poll
`https://github.com/login/oauth/access_token` with `grant_type=urn:ietf:params:oauth:grant-type:device_code`,
interval 5 s, +5 s on `slow_down`, codes live 15 minutes), **no client secret** [G7]; the browser
flow requires the client secret at the token exchange (PKCE S256 is supported in addition, not
instead) [G7]; a loopback redirect may use any port of the registered `http://127.0.0.1/path` [G7].
GitHub App user tokens expire after 8 hours with a 6-month refresh token; refreshing needs the
client secret "unless the user access token was generated using the device flow" [G8][G9]. OAuth-app
scopes: none read-only for private repositories (`repo` is full access) [G10]. Notifications accept
only classic-style tokens (not GitHub App or fine-grained tokens) [G5], which is why the decided
GitHub App has no notifications widget. A GitHub App reads only what it is installed on and the
user can see; read-only repository permissions are chosen at registration [G8].

**Chosen strategies.**

| Field | GitHub |
|---|---|
| Project | `src/Providers/Themia.Provider.GitHub/`; widgets `Themia.Widget.GitHubReviews`, `Themia.Widget.GitHubChecks` (one project per widget, Q16) |
| Provider, feature, cadence | id `gitHub`, feature `gitHub`, cadence row 1, 2, 5, 15 min (default 5) |
| Transport | `RestJson` |
| ApiRoot, rule | `https://api.github.com/`, `PerAccount` (Enterprise `https://<host>/api/v3/`, Q6) |
| SignIn | 1. `OAuthDeviceCode(github.com/login/device/code, github.com/login/oauth/access_token, the GitHub App's client id, no scopes (a GitHub App's access is its permissions), Space, Refresh(rotates, 8 h tokens, refreshed without a secret), GrantPage https://github.com/apps/<slug>/installations/new)`, stored as `OAuthRefresh`; 2. `PastedToken(https://github.com/settings/personal-access-tokens/new, fine-grained shape, Bearer)`; 3. `Anonymous` if Q7 keeps it |
| Token header | `Bearer` |
| Pinned | `Accept: application/vnd.github+json`, `X-GitHub-Api-Version: 2026-03-10` |
| Limits | Budgets `[(x-ratelimit-limit, x-ratelimit-remaining, x-ratelimit-reset)]`, `EpochSeconds`, bucket header `x-ratelimit-resource`, throttle statuses {403, 429}, Retry-After honoured on all |
| Errors | `JsonCode` none (`message` only); Messages `["secondary rate limit" -> RateLimited]` |
| Freshness | `ETag` |
| Anonymous | `PublicReads(15 min)` (Q7) or `None` |
| Bounds | MaxPages 5, ItemBound 200 |
| WebHosts | `github.com` (plus the Enterprise host of a `PerAccount` root) |
| Identity | `GET /user` -> `id`, `login` |

**Widgets.**

1. *Review requests* (`GitHubList.ReviewRequests`). `GET /search/issues?q=is:pr is:open
   review-requested:@me archived:false&sort=updated&per_page=<n>`; bucket `search`; `LinkHeader`;
   `ETag`. Map: Id `pr:<id>`; Title `title`; Subtitle `<owner>/<repo> #<number>` (from
   `repository_url`); Lead `Icon(PullRequest)`; Badges `Draft` when `draft`; When `Age(updated_at)`;
   Link `html_url`. Actions: Open; `OpenTo("Review on GitHub", <html_url>/files)`; CopyLink;
   `CopyText(#<number>)`. Empty: "No reviews waiting".
2. *CI status* of a repository (`GitHubList.WorkflowRuns`, input `owner/name` validated by the rules).
   Step 1 `GET /repos/{o}/{r}` -> `default_branch` (`ETag`). Query `GET
   /repos/{o}/{r}/actions/runs?branch=<default_branch>&per_page=<n>` (`ETag`, `LinkHeader`). Map:
   Id `run:<id>`; Title workflow `name`; Subtitle first line of `head_commit.message`; Lead
   `StatusDot` with tone from `status`/`conclusion` (success -> Success, failure/timed_out -> Critical,
   in progress/queued -> Accent, cancelled/skipped -> Neutral); When `Age(updated_at)`; Link `html_url`.
   Summary: `"<branch> · <latest conclusion>"` with its tone. Actions: Open; `OpenTo("Re-run on
   GitHub", html_url)`; `CopyText(head_sha)`. Empty sentence from the rules: "No workflow runs on
   <branch>".
No notifications widget (Q5): the notifications API does not accept GitHub App tokens.

A repository the app is not installed on answers 404 (`NotFound`) for a private repository; the
widget's screen offers the descriptor's `GrantPage` ("Choose repositories on GitHub") beside the
Accounts link, and review requests from repositories outside the installation simply do not
appear (search returns what the token may see; *unverified* in detail, checked with a recorded
reply).

Refresh: the cadence choice; 304s keep a 2-minute cadence cheap; search stays far under 30 a
minute even with several widgets.

**Kit changes this service forced** (folded in): rate-limit blocks per account **and bucket**
(search's budget is not core's); a secondary limit recognised by its message (`ErrorScheme.Messages`);
dependent requests
(`ServiceStep`) for the default branch; the summary line with a tone (`KitSummary`); a per-account
API root (`ApiRootRule`); device flow as an auth member with no secret and a rotating refresh;
a grant page for per-repository access (`GrantPage`, `KitScreen.OffersGrant`). **Open: none.**

**Registration (Lometics organisation, later, browser-assisted).** A GitHub App (Q5); no OAuth app.
- GitHub App: `https://github.com/organizations/<lometics-org>/settings/apps/new`; webhook off; tick
  *Enable Device Flow*; keep *Expire user authorization tokens* on; repository permissions read-only
  (Metadata, Pull requests, Issues, Actions, Checks); no organisation write permission; installable
  by any account. Device-flow refresh needs no secret, so none is stored.
- No client secret is unavoidable for GitHub.

### 13.2 Linear (GraphQL)

**Facts.** GraphQL at `https://api.linear.app/graphql`; OAuth tokens as `Authorization: Bearer
<token>`, personal API keys as `Authorization: <API_KEY>` without `Bearer`; errors in a standard
`errors` array with `extensions`; a query can "partially succeed" with HTTP 200 [L1]. Relay paging:
`first`/`after`, `pageInfo { hasNextPage endCursor }`, default 50, `orderBy: updatedAt` [L2].
Filters with comparators and ISO 8601 relative durations (`-P2W`) [L3]. Limits: OAuth 5,000 requests
and 2,000,000 complexity points an hour per user, API keys 2,500 and 3,000,000, at most 10,000
points per query; headers `X-RateLimit-Requests-Limit/-Remaining/-Reset`,
`X-RateLimit-Complexity-Limit/-Remaining/-Reset`, `X-Complexity`; reset in **UTC epoch
milliseconds**; a rate-limited request answers **HTTP 400** with `extensions.code` `RATELIMITED`
[L4]. No conditional requests are documented [L1]. OAuth: authorise at
`https://linear.app/oauth/authorize`, token at `https://api.linear.app/oauth/token`, PKCE (`S256` or
`plain`); with PKCE the client secret is optional at the exchange and only `client_id` is needed to
refresh; scopes comma-separated, `read` always present; access tokens live 24 hours with rotating
refresh tokens (a lost refresh answer can be replayed within 30 minutes); no device flow is
documented; the redirect URI must be configured on the app and repeated at the exchange; loopback
port rules are not documented (Q13) [L5]. Personal API keys are created in Settings › Account ›
Security & Access and can be restricted to certain permissions (such as read) and teams; OAuth apps
are created by an admin in Settings › Administration › API [L6].

**Chosen strategies.**

| Field | Linear |
|---|---|
| Project | `src/Providers/Themia.Provider.Linear/`; widgets `Themia.Widget.LinearIssues`, `Themia.Widget.LinearCycle` |
| Provider, feature, cadence | id `linear`, feature `linear`, cadence row 1, 2, 5, 15 min (default 2) |
| Transport | `GraphQL` |
| ApiRoot, rule | `https://api.linear.app/graphql`, `Fixed` |
| SignIn | 1. `OAuthPkceLoopback(linear.app/oauth/authorize, api.linear.app/oauth/token, client id, "read", Comma, Loopback4 "/callback" Any or Fixed (Q13), ClientSecret None, Refresh(rotates, 30 min grace))`; 2. `PastedToken(https://linear.app/settings/account/security, lin_api_ shape, Raw)` |
| Token header | `Bearer` (the pasted member overrides with `Raw`) |
| Pinned | none (the transport sets `Content-Type`) |
| Limits | Budgets `[(X-RateLimit-Requests-Limit, -Remaining, -Reset), (X-RateLimit-Complexity-Limit, -Remaining, -Reset)]`, `EpochMillis`, no bucket header (bucket `graphql`), throttle statuses {400, 429} when a budget is spent |
| Errors | `GraphQLErrors`; Codes `RATELIMITED -> RateLimited` (documented); authentication and forbidden codes mapped from recorded replies (*unverified* names) |
| Freshness | `None` (`Incremental.Probe` available, off) |
| Anonymous | `None` (Linear has unauthenticated limits, but no public data a widget would read) |
| Bounds | MaxPages 4, ItemBound 200 |
| WebHosts | `linear.app` |
| Identity | `query { viewer { id name } organization { urlKey } }` |

**Widgets.**

1. *My issues* (`LinearList.Assigned`).
   ```graphql
   query Assigned($first: Int!, $after: String) {
     viewer { assignedIssues(first: $first, after: $after, orderBy: updatedAt,
         filter: { state: { type: { nin: ["completed", "canceled"] } } }) {
       nodes { id identifier title url priority dueDate updatedAt state { name type } team { key } }
       pageInfo { hasNextPage endCursor } } }
   }
   ```
   `BodyCursor` (`after` from `endCursor` while `hasNextPage`). Map: Id `id`; Title `title`; Subtitle
   `"<identifier> · <state.name>"`; Lead `Icon` by `priority` (1 urgent -> Critical, 2 high ->
   Caution, others Neutral); When `dueDate` as `KitWhen.Day` with `KitTime.Due` (overdue ->
   Critical tone), else `Age(updatedAt)`; Group `team.key` when the user turns groups on; Link `url`.
   Actions: Open; `OpenTo("Change status in Linear", url)`; `CopyText(identifier)`; CopyLink.
2. *Cycle progress* (`LinearList.ActiveCycle`, input: a team key validated by the rules).
   ```graphql
   query Cycle($team: String!, $first: Int!, $after: String) {
     teams(filter: { key: { eq: $team } }) { nodes { activeCycle { number name progress endsAt
       issues(first: $first, after: $after, filter: { assignee: { isMe: { eq: true } } }) {
         nodes { id identifier title url priority state { name type } }
         pageInfo { hasNextPage endCursor } } } } }
   }
   ```
   (`progress`, `isMe` are schema fields to confirm when recording, *unverified* in the docs read.)
   Summary: `"Cycle <number> · ends <endsAt as LocaleFormat day>"`, `Fraction = progress`. Items as
   in widget 1. No active cycle: no summary, no items, `EmptySentence = "No active cycle"`.

Refresh: default 2 minutes = 30 requests an hour per widget, far under 5,000; a two-page answer
of 50 issues costs well under 10,000 points. `X-Complexity` is logged at Debug so a heavy query is
visible.

**Kit changes this service forced** (folded in): the `GraphQL` transport with partial data; a
throttle recognised from the body code before the status (an HTTP 400 that is not a bad request);
reset units (`EpochMillis`); several budgets in one scheme; the token header form per auth member
(`Raw` API keys); the scope separator; a fixed-port loopback in case Q13 says so; date-only due
dates (`KitWhen`); a summary with a fraction; a cursor read by the rules' map, so nested
connections page like top-level ones; a rules-chosen empty sentence. **Open: none.**

**Registration (later).** In the Lometics Linear workspace, an admin opens Settings ›
Administration › API › OAuth applications › New. Callback URL(s): `http://127.0.0.1/callback` if
Linear ignores the loopback port, else two or three fixed ports (Q13); make the application
available to other workspaces (*unverified* setting name). Scopes are requested at sign-in (`read`
only). PKCE means the client secret Linear shows is **not** shipped and not needed; no secret is
unavoidable.

### 13.3 Todoist (API v1)

**Facts.** The current API is the unified **Todoist API v1** at `https://api.todoist.com/api/v1/`,
which "unifies the Sync API v9 and the REST API v2"; the older docs remain only "for reference"
[T1]. (Third-party reports say REST v2 now answers 410 Gone [T7].) Paging: `results` plus
`next_cursor` (null at the end), `limit` default 50, maximum 200, cursors tied to the user and the
parameters; `/tasks` and `/tasks/filter` among the paginated endpoints [T2]. `GET
/api/v1/tasks/filter?query=today | overdue` evaluates Todoist's filter language server-side [T3].
Task web URLs are `https://app.todoist.com/app/task/<id>` (the old `url` field was removed) [T4].
Limits: 1,000 partial and 100 full sync requests per user per 15 minutes; no header budget is
documented for the REST-style endpoints; 429 for too many requests, with `retry_after` (seconds) in
the error body's `error_extra`; a 401 (`error_tag: "UNAUTHORIZED"`) may carry `Retry-After`, which
is **not** a wait: refresh the token instead [T5]. No conditional requests are documented [T1].
Sign-in: authorise at `https://app.todoist.com/oauth/authorize`, token at
`https://api.todoist.com/oauth/access_token`; console-registered apps get a client id and **client
secret** needed for the flow; public clients (`token_endpoint_auth_method: none`, PKCE) are
available through dynamic registration or a client ID metadata document, whose redirect URIs "must
be HTTPS (localhost allowed for testing)"; scopes comma-separated, `data:read` is read-only; new
apps get 1-hour access tokens with refresh tokens that rotate on every refresh, and reuse outside a
60-second grace revokes all the user's tokens for the app; no device flow is documented; personal
API tokens come from the integrations settings and are sent as Bearer [T6]. Sync: `POST
/api/v1/sync` as `application/x-www-form-urlencoded`, `sync_token` (`*` for all active data) and
`resource_types` (a JSON-encoded array of strings); the answer carries a new `sync_token`,
`full_sync` (whether it holds all data or only the changes), `full_sync_date_utc` (for big
accounts a full sync may lag; then an incremental sync with its token catches up), `items`,
`projects` and `user`; `user.tz_info` has `timezone`, `hours`, `minutes`, `is_dst` and
`gmt_string`; deleted objects come back as tombstones with `is_deleted: true` [T5][T8]. The item
fields the rules read (`content`, `project_id`, `priority`, `labels`, `checked`, `is_deleted`,
`responsible_uid`, `child_order`, `due {date, timezone, is_recurring, string}`, `deadline`) are
named as in the v1 item object; the parts of [T8] read did not show the item schema, so their
exact shape is *unverified* until a recorded reply.

**Chosen strategies.**

| Field | Todoist |
|---|---|
| Project | `src/Providers/Themia.Provider.Todoist/`; widgets `Themia.Widget.TodoistToday`, `Themia.Widget.TodoistUpcoming` (one project per widget, Q16) |
| Provider, feature, cadence | id `todoist`, feature `todoist`, cadence row 1, 5, 15, 30 min (default 5) |
| Transport | `FormPost` to `sync` |
| ApiRoot, rule | `https://api.todoist.com/api/v1/`, `Fixed` |
| SignIn | 1. `OAuthPkceLoopback(app.todoist.com/oauth/authorize, api.todoist.com/oauth/access_token, the console app's client id, "data:read", Comma, Loopback4 with `Any` or `Fixed(ports)` per Q14, ClientSecret BuildTime, Refresh(rotates, 60 s grace))`, build secret key `todoist`; 2. `PastedToken(Todoist Settings › Integrations › Developer, 40-hex shape, Bearer)` (full access: offered last, and the Accounts page says so) |
| Token header | `Bearer` |
| Pinned | none |
| Limits | Budgets none (no headers documented), `DeltaSeconds`, no bucket header; buckets `sync-partial` (1,000 per 15 min) and `sync-full` (100 per 15 min); throttle statuses {429}, Retry-After ignored on {401} |
| Errors | `JsonCode` with `CodeField = "error_tag"`; Codes `UNAUTHORIZED -> SignInRequired`, `INVALID_ARGUMENT_VALUE -> BadResponse` (documented), scope tags from recorded replies (*unverified*); `RetryAfterField = "error_extra.retry_after"`; a rejected sync token -> a full read |
| Freshness | `Incremental.SyncToken`, a full read at least daily and whenever the token is rejected |
| Replica | `TodoistReplica`: items and projects by id, the user's `tz_info`, the sync token, `full_sync_date_utc`; bounded (5,000 items; past the bound the furthest-due open items go first, logged) |
| Anonymous | `None` |
| Bounds | MaxPages 1 (sync has no pages), ItemBound 5,000 |
| WebHosts | `app.todoist.com` |
| Identity | the first full sync's `user` (`id`, `full_name`); a pasted token is checked with a sync of `resource_types=["user"]` before it is stored |

**The replica and its rules** (all in `TodoistRules`, pure, tested on recorded syncs):

- *Request*: `sync_token=<held or *>&resource_types=["items","projects","user"]`; bucket
  `sync-full` for `*`, else `sync-partial`.
- *Merge*: `full_sync: true` replaces the replica; otherwise every object upserts by id, and
  `is_deleted: true` removes it. An item with `checked: true` leaves the open set (kept out of
  every view, gone at the next full read). An item whose project was deleted or archived goes with
  it. When `full_sync_date_utc` lags the request by more than a minute, the next request is an
  incremental one at once (the documented advice), not a second full read.
- *Validate on load*: ids once, strings cut to bounds, `due.date` parses as a day or a date-time,
  links rebuilt from ids (never stored URLs).
- *Today view* (`TodoistList.Today`): open items due on or before today; overdue first, then
  today; sorted by due (timed before all-day on the same day), then priority, then `child_order`.
  An item assigned to someone else (`responsible_uid` set and not the account's user) is left out,
  as Todoist's Today shows the user's own tasks (*unverified*, checked against the Todoist app with
  a shared project). A recurring task shows its current occurrence only (its `due` is the next
  instance; Themia does not expand recurrences).
- *Upcoming view* (`TodoistList.Upcoming`, 3, 7 or 14 days): open items due after today up to the
  horizon, grouped by due day (`KitGroup(Day:)`, so the kit draws "Tomorrow", "Mon 20 Oct"); a
  recurring task appears once, on its next occurrence (Todoist's own Upcoming repeats it on each
  day; the difference is a SPEC line, not a bug).
- *Day boundary*: the day in the time zone set in the Todoist account (Q18, decided), as Todoist's
  own Today shows it. Under `InvariantGlobalization` the IANA name in `tz_info.timezone` cannot be
  mapped to rules, so the zone is the offset `tz_info` carries (`hours`, `minutes`, `is_dst`),
  refreshed on every sync (a DST change reaches the replica with the next sync's `user`). An
  all-day `due.date` is a `KitWhen.Day` and never moves with the zone; a floating date-time (no
  `timezone`) is read in the account's zone; a fixed one is converted. Views are recomputed on
  every merge and at midnight in the account's zone (a ticker deadline at that instant), without
  a request.
- *Map to items*: Id `id`; Title `content` with Markdown reduced to plain text; Subtitle the
  project's name from the replica; Lead `StatusDot` by `priority` (4 = p1 -> Critical, 3 -> Caution,
  2 -> Accent, 1 -> none); When `KitTime.Due`, overdue -> Critical tone; Badges the first two
  `labels`; Link `https://app.todoist.com/app/task/<id>`. Actions: Open; `OpenTo("Complete in
  Todoist", link)`; `OpenTo("Reschedule in Todoist", link)`; `CopyText(content)`. Empty: "Nothing
  due today" / "Nothing in the next 7 days".

Refresh: default 5 minutes, which is 3 partial syncs per 15 minutes per account against a budget
of 1,000, however many Todoist widgets there are (they share the replica); the daily full read is
one of 100. A 429 blocks the account's bucket for `retry_after`.

**Kit changes this service forced** (folded in): the `FormPost` transport; the replica contract
(`IServiceReplica`: merge, validate, views) with one entry per account shared by every widget of
the provider; sync-token freshness with a rejected-token and daily full read; the bucket chosen
per request (full or partial); views recomputed on a day tick without a request; Retry-After
ignored on a 401; a retry time read from the error body (`RetryAfterField`); error codes in a named
JSON field (`JsonCode`); a build-time client secret for any provider (`THEMIA_CLIENT_SECRETS`
keyed by the provider's `BuildSecret`); rotating refresh tokens persisted before use, with the
reuse grace as data; day groups drawn by the kit (`KitGroup.Day`); date-only and floating due
times (`KitWhen`); comma scopes; links built by the rules and checked against `WebHosts`; app URL
schemes deliberately not offered. **Open: none.**

**Registration (later).** Todoist App Management Console
(`https://app.todoist.com/app/settings/integrations/app-management`), signed in as the Lometics
account (Q11: decided). Create a console app with a loopback redirect URL
(`http://127.0.0.1:<port>/callback`, or the port list of Q14), scope `data:read`; ship its client
secret as `todoist=` in `THEMIA_CLIENT_SECRETS` (unavoidable on this path; a build secret, never
in source). Whether the console accepts a loopback redirect and whether the port must match is
checked there (Q14).

### 13.4 Result

| | GitHub | Linear | Todoist |
|---|---|---|---|
| Project | `Themia.Provider.GitHub` | `Themia.Provider.Linear` | `Themia.Provider.Todoist` |
| Transport | RestJson | GraphQL | FormPost (Sync) |
| Paging | LinkHeader | BodyCursor (`pageInfo`) | none (replica) |
| Auth | OAuthDeviceCode (GitHub App, rotating refresh, grant page); PastedToken; Anonymous (Q7) | OAuthPkceLoopback (no secret); PastedToken (Raw) | OAuthPkceLoopback (BuildTime secret); PastedToken |
| Freshness | ETag | None | SyncToken replica, local Today/Upcoming views |
| Rate limits | headers, epoch s, bucket header | two budgets, epoch ms, 400 + body code | 429 + body retry, Retry-After ignored on 401 |
| Errors | status + message rule | GraphQL codes | `error_tag` codes |
| Read-only scope | GitHub App read-only permissions | `read` | `data:read` (OAuth only) |

Every row is a member of a section 5.7 set with parameters from the table above; no service needs
a line outside its provider project (and Todoist's build secret in the build environment). The
three providers' `SPEC.md` files ([S-7100], [S-7200], [S-7300] blocks) copy these facts with their
sources.

## 14. Sources

Read 2026-10-17. Re-read before building each service; the descriptor's facts carry these links in
the service's SPEC section.

- [G1] GitHub, API versions: https://docs.github.com/en/rest/about-the-rest-api/api-versions
- [G2] GitHub, Using pagination in the REST API: https://docs.github.com/en/rest/using-the-rest-api/using-pagination-in-the-rest-api
- [G3] GitHub, Best practices for using the REST API: https://docs.github.com/en/rest/using-the-rest-api/best-practices-for-using-the-rest-api
- [G4] GitHub, Rate limits for the REST API: https://docs.github.com/en/rest/using-the-rest-api/rate-limits-for-the-rest-api
- [G5] GitHub, Notifications: https://docs.github.com/en/rest/activity/notifications
- [G6] GitHub, Search: https://docs.github.com/en/rest/search/search
- [G7] GitHub, Authorizing OAuth apps: https://docs.github.com/en/apps/oauth-apps/building-oauth-apps/authorizing-oauth-apps
- [G8] GitHub, Generating a user access token for a GitHub App: https://docs.github.com/en/apps/creating-github-apps/authenticating-with-a-github-app/generating-a-user-access-token-for-a-github-app
- [G9] GitHub, Refreshing user access tokens: https://docs.github.com/en/apps/creating-github-apps/authenticating-with-a-github-app/refreshing-user-access-tokens
- [G10] GitHub, Scopes for OAuth apps: https://docs.github.com/en/apps/oauth-apps/building-oauth-apps/scopes-for-oauth-apps
- [L1] Linear, GraphQL API: https://linear.app/developers/graphql
- [L2] Linear, Pagination: https://linear.app/developers/pagination
- [L3] Linear, Filtering: https://linear.app/developers/filtering
- [L4] Linear, Rate limiting: https://linear.app/developers/rate-limiting
- [L5] Linear, OAuth 2.0 authentication: https://linear.app/developers/oauth-2-0-authentication
- [L6] Linear, API and webhooks: https://linear.app/docs/api-and-webhooks
- [T1] Todoist API v1, Migrating from v9: https://developer.todoist.com/api/v1/ (section "Migrating from v9")
- [T2] Todoist API v1, Pagination: https://developer.todoist.com/api/v1/ (section "Pagination")
- [T3] Todoist API v1, Get Tasks By Filter: https://developer.todoist.com/api/v1/ (section "Tasks")
- [T4] Todoist API v1, Task URLs: https://developer.todoist.com/api/v1/ (section "Migrating from v9 › Task URLs")
- [T5] Todoist API v1, Request limits, Sync, error responses: https://developer.todoist.com/api/v1/ (sections "Request limits", "Sync", "Refreshing access tokens")
- [T6] Todoist API v1, Authorization (OAuth, dynamic registration, client ID metadata document, scopes): https://developer.todoist.com/api/v1/ (section "Authorization")
- [T7] Secondary: Airbyte issue on REST v2 returning 410: https://github.com/airbytehq/airbyte/issues/86899
- [T8] Todoist API v1, Sync (request and response fields, full sync delay) and the User object (`tz_info`): https://developer.todoist.com/api/v1/ (sections "Sync", "User")
- [N1] The module spike (section 4.11), 2026-10-17. The .NET behaviour it relied on was measured, not read: module initializer timing under CoreCLR and Native AOT, resolver combination and contract modifiers under AOT, XAML in a WinUI class library.

## 15. A widget's options: the selection's page

User decision 2026-10-19: a widget's options live on the selection in edit mode, never on a settings
page: every widget has moved, and `IWidgetModule.SettingsRows`, `WidgetSettingsRows`, the widget
pages, More settings and the card menu's Settings are gone ([S-6536]). The desktop icon (an own
icon's lines, `src/Widgets/Themia.Widget.DesktopItem/OwnIconMenu.cs`) and Clock
(`src/Widgets/Themia.Widget.Clock/ClockMenu.cs`) are the references.

Since 2026-11-12 (SPEC "EDITBAR-PAGES", [S-2300]..[S-2343]) the selection is an entry on the edit bar,
Karpo's command bar, and its options its **page**: a flyout hung from that entry, drawn as Windows'
settings cards by the one page view (`src/Themia.App/Shell/Pages/`) that draws the app's own pages
(General, Accounts, Display, Views, Appearance). The page is a header card (the kind's tile, the name,
Cut / Copy / Remove), then three tabs ([S-19920]): **Content** (What it shows: the widget's `Lines`), **Layout**, second and on every page
([S-2378]..[S-2380], [S-20051]), and **Appearance** (the card's
own look). The Layout tab, from its top: **Background**, Card or Transparent ([S-20051], [S-20067]); then a list config (`IListLayout`) with two kinds of list or more has the dropdown
**List type** (`SelectionPage.ListType`, [S-19926]); any other kind with looks to choose (an `IStyled` config with two styles
or more) has every look pictured as this widget's own card in it, the held
one marked, a click picks it; then the widget's `StyleLines` (a list's from `ListLayoutLines.Add`, [S-19927], its own layout
lines after them). The host draws List type, the pictures and
Background from the config alone: a module adds no style line. A row is 48 tall (60 with a caption); a
card opens one level inside it (a choice, a colour, a lookup, a group of lines), never a third; a line
of text asked or an "are you sure?" opens in place in its own card, never a page of its own ([S-2351]). A
widget writes lines, never a layout.

*2026-12-23, WR-171: the base line (`ItemMenuLines.Base`) is superseded for every kind that is not a list; see section 20. A kind with one
design has no look to choose (20.8).*

### 15.1 The vocabulary

The module implements `IWidgetModule.MenuLines(WidgetMenuLines menu, WidgetConfig config)` (usually
one line calling a static `<Name>Menu.Lines(menu, (<Name>Config)config, …)`). Every line is an
`ItemMenuEntry` built by `WidgetMenuLines` (`src/Themia.Sdk.WinUI/Modules/WidgetMenuLines.cs`); each
helper sets the value and calls the save itself, and the host builds the menu again after every
change, so a closure may keep the value it was built with.

| Setting | Helper | On the menu |
|---|---|---|
| bool | `menu.Toggle(glyph, text, on, set)` | On / Off and Windows' toggle switch at the row's end; a click anywhere on the row flips it ([S-2302]) |
| enum, any closed set | `menu.Choice(glyph, text, [(value, words)…], current, set)` | an inline picker: its radio rows open in the card, more than six in columns ([S-2308]); the head shows the one that holds |
| an amount from an ordered row of them, each a number with a unit (15 / 30 / 60 minutes) | `menu.Steps(glyph, text, [(value, words)…], current, set)` | a slider with a stop a value, the chosen one's words at the end ([S-20122]) |
| a day, a time of day, both | `menu.Date(glyph, text, day, set)`, `menu.Time(…)`, `menu.Moment(…)` | a box typed into, with a button that opens the month's days and the clock in the row's card ([S-20124]) |
| a free length of time | `menu.Duration(glyph, text, value, min, max, step, DurationUnit.Minutes, set)` | the number box with its unit ([S-20125]) |
| a path, an address | `menu.Path(glyph, text, current, set, placeholder?, refuse?, browse?)` | the text box with its check and a Browse button ([S-20126]) |
| number without a natural range (a port, shares) | `menu.Number(glyph, text, value, min, max, step, format, set)` (any `INumber<T>`) | the page's number box, 240 × 32 with − and + inside, its value in its unit; a typed number held to the range and rounded to a step ([S-2370]), or to a finer `grain`; `read` its own reading of what is typed ([S-20466]) |
| number with a natural range (a volume, a size) | `menu.Slider(glyph, text, value, min, max, step, format, set)` (any `INumber<T>`) | a slider, its value in a box at the end; a typed value is read in the box's units and held to the range and step ([S-20123], [S-2309]) |
| colour `#RRGGBB` or empty | `menu.Colour(text, current, set, options?)` (`ColorChoiceOptions`: `DefaultLabel` null when a colour is required, `Presets` `ColorPresets.Surfaces` by default or `ColorPresets.Windows`, `AllowCustom`) | the one inline colour picker, as Appearance's Item text: swatches, the custom picker, the eyedropper; the head shows the swatch and its words |
| `FillChoice` | `menu.Fill(text, current, set, options?)` (`FillChoiceOptions`) | the same level as Appearance › Background |
| text the widget holds (a title, an address) | `menu.Text(glyph, text, current, set, placeholder?, refuse?, allowEmpty:)` | its box at the line's end, typed in place ([S-2332]) |
| text asked once (Rename…, Add…, a path typed) | `WidgetMenuLines.Ask(glyph, text, new WidgetTextAsk(title, placeholder, accept, refuse, done, Initial:, AllowEmpty:), value?, disabled:)` | a section in its own card ([S-2351]): the row says what it holds and the expand chevron; opened, the field (selected), why it is refused under it, `accept`'s button greyed while refused; Enter gives it, Escape or a press elsewhere closes it; `refuse` is the trust boundary (validate as typed) |
| a place, a zone, anything searched | `WidgetMenuLines.Search(glyph, text, value, new MenuSearch(placeholder, find, fixedLines, settle))` | an inline lookup: the box over at most eight answers and a status line, fixed rows under them ([S-2308]) |
| a folder | `menu.PickFolder(glyph, text, path, set)` | Windows' folder picker; the folder's name at the end |
| the accounts a widget reads | `AccountMenuLines.Block(…)` / `.Of(…)` / `OfficeMenuLines.CalendarAccounts` | All accounts, a switch each with its calendars or lists under it, Manage accounts (`menu.AccountsLine`: a link row to ⚙ › Accounts, [S-3745], [S-3749]) |
| something read asynchronously (an account's calendars, its lists) | a static `MenuLoads<T>` keyed per source, `Read(key, menu, read)` | what is held now ("Looking…" note until it comes); an answer that differs outdates the menu (`WidgetMenuLines.Outdated`) and the host builds it again ([S-3746]) |
| a list (feeds, symbols, hosts) | `menu.List(glyph, text, items, new MenuList<T>(name, emptySentence) { Rename, Extra, Add, AddLines, Max, Reorder, Glyph, IconFile })` | a level of items (each a level: Rename…, own lines, Remove greyed at `Min`), Add…; the item rows are dragged up and down to reorder, or Ctrl+Up / Down (`ItemMenuEntry.Order`, [S-3732], [S-3748]) |
| a destructive command | `menu.Confirm(glyph, text, question, confirmWords, action, danger: true, disabled:, detail:)` | its "are you sure?" first, in place in its own card ([S-2351]): the question, `detail`, the action and Cancel; danger rows in the critical colour |
| a change, a command | `menu.Command(glyph, text, change, disabled:)` or a plain `new ItemMenuEntry(glyph, text, action)` | runs on a click (a plain command does not save) |
| words only | `WidgetMenuLines.Note(text)` | greyed, never clickable (a data source's credit) |
| where setup happens | `WidgetMenuLines.SetsUp(line)` around the line that sets what the widget waits for (`ISetupRule`) | the card's Set up button opens the menu at it, as a click would ([S-1862]); one per widget |
| a group | `WidgetMenuLines.Submenu(glyph, text, lines)`, `ItemMenuEntry.Separator` | an expander card (its lines inside it); a separator ends a card |
| the accounts it reads (add or manage one) | `menu.AccountsLine(glyph, text)` | a link row: its icon and words, "open in new window" after it, no chevron; a pick closes the menu and opens ⚙ › Accounts ([S-3749]); it changes and saves nothing. A setting the widget merely follows (the time format, the start of the week, the temperature unit, an update interval) gets no line and no link: the widget just follows it ([S-3590]) |

Where lines go: `menu.StyleLines` (on the Layout tab, under the looks' pictures or a list's List type; a kind of one look has
them first there) for what only the current look draws, `menu.Lines` for the
rest, in groups the widget marks with `ItemMenuEntry.Separator` (the host parts the cards there).
The host draws the Header section (title and positions) for every widget that can have a header and
the card's Appearance section ([S-2342]): a widget never places them. Something the vocabulary lacks is an SDK change first, in its own commit, with tests
in `tests/Themia.Modules.Tests/WidgetMenuLinesTests.cs`, rendered in `--render editbar`
(`select-*-vocabulary*.png`, [S-2328]).

### 15.2 The rules

- **StyleLines for what the look draws.** An option only some styles draw goes on the Layout tab, guarded
  by the config's `Offers(setting)` ([S-6070], `IShownSettings<T>`), so a style that does not draw it
  never shows it (Folder: its columns in Details). A piece of the face shown or left out is a part (15.3), never a
  switch of its own.
- **Every option is one row.** There is nowhere else for one to go, and no row is ever more than one
  row high: a value typed is a box in its row or asked in place in its card, a choice an inline picker, a long
  explanation a `Note` or nothing. A line that asks carries what it asks (`ItemMenuEntry.Ask`, `.Confirm`) and has
  no action of its own; nothing opens a page of its own for one input ([S-2351]).
- **One setting, one level** ([S-3590]). A setting is a widget's, a view's (View ▾), a display's
  (Display ▾) or Themia's as a whole (⚙), and that level's menu alone sets it, so the user always
  knows whether they are changing this widget or every widget. A widget that follows a higher
  level's setting just follows it, with no line and no link row ([S-3749]), and never carries its own copy: no
  config property of `TemperatureUnit`, `ClockHours`, `FirstWeekday`, `WeekStartDay`,
  `RefreshPreferences`, `AppTheme` or `AppLanguage`, no line under the words of a ⚙, Display ▾ or
  View ▾ setting, and no second way to what the card's own rows set (the header's title is the
  Header row's; the card's look, scale and alignment are the Appearance foot's). The guard tests
  fail on either (`SettingOwnershipTests`, Core `SettingsMenuTests` `S3592_`). What only this
  widget means (its place, its zone, its feeds, its own text size) stays its own. Read a format
  through `RegionFormat.Current` and a cadence through `UpdateCadence.Interval`, never a default of
  your own.
- **Set up opens a line.** A widget with a setup rule (`ISetupRule`, [S-1860]) that waits for an
  option (not only an account) marks that option's line with `WidgetMenuLines.SetsUp` ([S-1862]).
- **Dead strings go.** A locale key nothing reads any more is removed from all 30 locale files of
  its area. New words go into `en.json` and its `$englishOnly` list.
- **Tests in the module's `Tests/`**, named after its own SPEC tags (`S9509_…`, see
  `OwnIconMenuTests`, `ClockMenuTests`): what each style offers on the Layout tab, the Content tab's
  order, what a click sets and that it saves once, that picking the current value saves nothing, and
  the `refuse` checks of every typed value.
- **The module's `SPEC.md`** says its options are on the properties menu ([S-3719], with the date of
  the user's request) and lists them; retire the page's lines there.
- **Render it**: `--render editbar --only select` with the widget selected and its rows open (add a case to
  `EditBarRender.SelectionShots`), and look at the PNGs.

### 15.3 The parts: what a face shows

Owner, WR-81: "the now playing widget has individual customization options to show the individual buttons for example.
this should implemented for all the other widgets where it makes sense as well" and "i would like the settings to actually
always have the same structure, for all the configuration options. think of a system that we can use here, possibly one
that is compile save". SPEC PARTS, [S-19000]..[S-19018].

- **A part is an enum member.** `enum <Kind>Part` in the config's file (Music: `MusicPart`; the item base's kinds:
  `ItemPart`). The config implements `IHasParts<<Kind>Part>`: one stored list, `HiddenParts`, with
  `[JsonConverter(typeof(PartsJsonConverter<<Kind>Part>))]` (camelCase names on the wire, `"hiddenParts": ["seconds"]`;
  the converter never throws and is AOT-made like `StyleJsonConverter`). What a style does not draw it says per config:
  an explicit `bool IHasParts<T>.Offers(T part)` (Music's strip has no cover; a stock's coin no market hours).
- **The table is compile-checked.** `sealed class <Kind>Parts : IPartTable<<Kind>Part>` states `Group` (Content, Details,
  Progress, Controls: `PartGroup`, the shared words) and `Name` (its words, through the module's `Str`) as switch
  expressions with **no discard arm**: a member added without its arms is error CS8509 (CS8524, the unnamed-value warning,
  is off in `Directory.Build.props` for this). `StartsHidden` names what a new card leaves out (default none),
  `KeepsOne` whether the last offered part shown may be hidden (Music: never a face of nothing).
- **The rules are `PartRules`** (pure, tested in Core): `Shows(config, part)` is what a view and a sizing read (offered
  and not hidden), `Set<T, TTable>` what a switch writes (never hides the last part under `KeepsOne`), `Repair<T, TTable>`
  from the config's `Repair` (unknown or repeated names dropped with a note), `Initial<T, TTable>()` a new card's list;
  `Clone` copies the list (`[.. HiddenParts ?? []]`).
- **The menu is one call.** `PartLines.Add<TPart, TTable>(menu, config)` adds one card per group with an offered part to
  `menu.StyleLines` (on the Layout tab), each part a switch in it. An
  item list keeps its reorderable checklist (`ItemMenuLines.Parts`) over the same contract and `ItemParts`' words.
- **A kit list derives its fields.** Its `IKitConfig.Shows` (`KitShow`) is computed from `PartRules.Shows`; the kit has no
  switch line of its own (RSS is the reference).
- **Guards** (`PartsGuardTests`, [S-19008]): no config holds a loose `bool Show*` (or `SearchBox`, `YearNumbers`,
  `HoverControls`) beyond a shrink-only list of filters and open item-base pieces, each with why; every parts enum has a
  table naming and grouping every member, no two names alike.
- *2026-12-23, WR-171: the next point is superseded for every kind that is not a list; see section 20.*
- **A kind on the item base has details** ([S-19010], [S-19011]): what its base's slots do not name (a meeting's place, a
  device's signal, a list's search box) is `enum <Kind>Detail` with its `<Kind>Details` table, the config's
  `IHasDetails<<Kind>Detail>` (`HiddenDetails`, `"hiddenDetails"`, the same converter), its menu one more
  `PartLines.Add<<Kind>Detail, <Kind>Details>(menu, config)`; the same `PartRules`. A piece that is exactly one base slot
  is that slot's part instead, and a kind with parts of its own (not on the item base) adds a member to them.
- **Moving a switch onto the contract:** the enum member and table arms, `HiddenParts` with the converter and its
  `Initial`, the `Offers` the old menu's guard said, the reads through `PartRules.Shows`, the menu line out and
  `PartLines.Add` in, `Repair` and `Clone`, the state fixtures' key (`"showX": false` becomes `"hiddenParts": ["x"]`), the
  module SPEC; no reader for the old key ([S-1050]).

## 16. One family: tokens, blocks and the guard

*Added 2026-10-29 (phase A of "make every widget look like it belongs to one family"; SPEC "The widget
family: tokens and blocks (FAMILY)", [S-6700]..[S-6732]).* A widget is drawn from a handful of sizes,
colours and parts. This section is what a module author uses; the reasons are in the SPEC lines.

### 16.1 The tokens (`Themia.Sdk.Kit`, pure; `Themia.Sdk.WinUI.Kit`, WinUI; each in a `Kit/Family/` folder)

| what | token | values |
|---|---|---|
| type | `FamilyType.Caption`, `Body`, `BodyStrong`, `Title`; `Big28`/`Big40` (`Big`: a data widget's number, 40 only once expanded both ways); `Hero68`/`Hero96`/`Hero136`/`Hero192` (`Hero`, one-readout widgets only) | 12/16, 14/20, 14/20 600, 20/28 600; 28/36, 40/52 600; 68/92, 96/128, 136/180, 192/252 600 |
| the user's text size | `FamilyType.TextScale` (every step is its base times this), `StepsAt(scale)`, `EstimateWidth(step, chars)` | 0.5 to 2 |
| a value's unit, its line under | `FamilyType.Unit(step)`, `FamilyType.Under(step)` | 28→14 / Caption, 40→20 / Body, 68→28 / Body, 96 and 136→40 / Title, 192→68 / Title |
| space | `FamilySpace.S1`, `S2`, `S3`, `S4`, `S6`; `Inset`, `HeaderLine`, `HeaderGap`, `ContentTop`, `GlyphGap`, `ColumnGap`, `TextEdge` | 4, 8, 12, 16, 24; 12, 20, 4, 12 (the inset), 8, 12, 36 |
| shapes | `FamilyShape.Row1`/`Row2`/`Row3` (`RowHeight(lines)`), `Icon`/`IconLarge`/`IconHuge`, `Radius`, `Round(w, h)`, `Stroke`, `Track`, `Hairline`, `Wash`, `Button`, `ButtonPadding`, `IconButton`, `HeaderButton` | 28/40/56, 16/32/48, 4, half the short side, 2, 4, 1, 0.16, 28, 12, 28, 24 |
| colour | `ColourRole` (`ColourRoles.Key`): `TextPrimary`, `TextSecondary`, `TextTertiary`, `TextDisabled`, `Accent`, `TextOnAccent`, `TextOnAccentSecondary`, `Caution`, `Critical`, `Track`, `Solid`, `Subtle`, `SubtlePressed`, `Clear`, `Control`, `ControlStroke`, `ControlStrongStroke` | the theme's brushes |

In WinUI: `Family.Text(step, role, text)` (a one-line text, its line exact), `Family.Step(block, step)`,
`Family.Run(step, role, text)`, `Family.Glyph(glyph, size, role)`, `Family.Brush(role)`,
`Family.Inset`/`SideInset`/`HeaderInset`, `Family.Radius`, `Family.Round(w, h)`, and
`Family.Data(hex)`, the one way to draw a data colour (a calendar's, an app's, a pen). The older
`Fluent.Space1..4`, `Space6`, `ControlRadius`, `IconSize`, `ChartStroke` and `ChartWash` are
these same values; new code names the family's. The shell's own sizes (the menus' rows, the
picker's rows, the layout editor's buttons) are `ShellMetrics`, never a widget's token ([S-2221]). The family's type is the only
type: there is no second ramp (`FluentType` is folded into `FamilyType`, [S-6748]).

Rules: what is read is primary (a fact's value, a list item's name); the accent is on/selected, the
one main action, charts and meters, never text; success green (`Gain`)
is a rising price's graph and change only ([S-20691]), a healthy reading elsewhere the accent; a count is neutral; a missing part
is `TextDisabled` (`UnavailableLook`).

### 16.2 The seven blocks (`Themia.Sdk.WinUI.Kit`; rules in `Themia.Sdk.Kit`)

*2026-12-23, WR-171: the Readout and the Tile as the face of a single reading or a button, and the meters and detail widgets as the
reference below, are superseded for every kind that is not a list; see section 20.*

| block | part | what a view calls | its rules |
|---|---|---|---|
| Header | none: the Header widget draws its own heading, and at 30 high the lists' title bar through `HeadFrame` ([S-21300]); no card has a header ([S-12480]) | | |
| Tool line | `ToolLine`, `LineParts` ([S-12481]) | the content's first row at the side inset, the header's gap under it: `Label`, `Parts.Add(kind, ToolLine.Problem(lines) / Busy() / Note(text) / Button(glyph, tooltip, run) / Count(text))`, `Parts.Want(part, bool)`; collapsed with no label and no part | `LineRules.Shown`: the informing label, then buttons from the last, then the count give way; two buttons at most |
| Row | `RowBlock(kind, lead)`, `RowCell(icon)` | `Show(name, value, second, third)`, `Lines`, `Strong`, `LeadGlyph`/`Lead`, `Meter(bar, width)` (`double.NaN`: the meter takes the room between name and value), `Available`, `Focused`, `Interactive`, `Detach` | `RowRules.Roles(kind)`, `Fit(height, lines)`, `Cells`, `CellHeight` |
| Readout | `ReadoutBlock` | `Show(value, unit, under, delta, deltaRole, lead, valueRole)`, `Use(step)` (28, 40 where the kind states it, or a one-readout widget's Size) | `ReadoutRules.Width`, `Height`, `Fold`, `Split` |
| Chart | `ChartSeries`, `ChartBar` (`vertical`: a column), `ChartRing` (`half`: a gauge) | `Show(values, second)` or `Show(points, second)` / `Show(to, from)` / `Show(fraction)`, `Role(role)` | `ChartRules.Role(reading, caution, critical)`, `Line`, `Y`, `Bar`, `Sweep`, `GaugeSweep`, `GaugeHeight` |
| Message (a base, [S-18670]; was the Status block) | `MessageView` (`Themia.Sdk.WinUI.Bases.Message`) | `Show(ItemListState)` or `Show(kind, glyph, sentence, action, run)`, `Hide`; in place of the face, laid in the card's whole box | `MessageLayout.Lay` (stack, line, words, mark; `Shorter`: the sentence said shorter for a small card, [S-22523]), `MessageRules.Of` (the one data rule), `StatusRules.Look(kind)` |
| Tile | `TileBlock(look, ringed)` | `Show(glyph, label, state, tone)` (`TileState`: off, on, unknown, unavailable, critical), `Use(face)` (a button's `ButtonForms.Face`), `Use(step)` (an icon's glyph alone), `Corners(corners)`, `Face(itemState)`, `Look`, `Ring` (`Drain(remaining, left)`, `Stop`) | `ButtonForms.Face(look, width, height, words)`, `TileRules.Sizing(look, stateLine)`, `Roles(look, tone)` |
| Controls | `ControlsBlock` | `Main(label, run)` or `MainIcon(glyph, tooltip, run)` (a transport's Play), `Button(label, run)`, `Icon(glyph, tooltip, run)`, `Slider(min, max, value, changed)`, `Switch(on, name, changed)` (and `Set` to show a state read back); `Relabel`/`Reglyph` (Start → Pause); `ControlsBlock.TextButton`/`IconButton`/`RailSlider` alone (a control in a row's meter place) | `ControlsRules.Check` (one main action), `Shown` (the main action and the switch stay) |

Layout around them is the family's too: content from the card's inset (12, joined to another card or
not, [S-12483]); rows, the status and a band full width (they carry their own inset); everything
else inside the 12 inset; Controls at the bottom inset. The meters (each widget's view, `MeterPlan`) and the
detail widgets (`DetailView`, `DetailFace`) are the reference for a widget of a Readout and a part under
it, or a Readout and rows under it. A block is looked at in its widgets' renders (`--render widget`,
`--tree` for the visual tree).

### 16.2a The kit on the blocks (G2, 2026-10-29)

*2026-12-23, WR-174: the row heights and the "rows and lines its config states" are superseded by the list item; see section 20.10.*

A list widget gets the family for free through the kit: `KitStatus` is its state over the content,
`KitStatePanel` the list's placeholder rows with the state inside the first ([S-16959]), `KitList` the Row block for every look, `AddFooterRow` a Row block
of 28. What a list widget still decides is its data (the `KitItem`s: title, subtitle, preview, time,
lead, tone, emphasis) and its Set up sentence. A widget with a list of its own (notifications, recent
files, the clipboard, contacts, the week planner) builds `RowBlock`s the same way: the rows and lines
its config states, the list as tall as those rows, a scroll under `ScrollFade` for the rest, the ring from `RowBlock.Focused`. A table's
columns go in the name's place (`RowBlock.Cells`). A data colour (a calendar's) is a 2 px bar or a dot
through `Family.Data`, never the accent; a count is the neutral pill; no text is in the accent.

### 16.2b A Readout and its facts, online (G3, 2026-10-29)

*2026-12-23, WR-171: superseded for every kind that is not a list; see section 20. The answer
frame (20.12) and the one-fact card (20.11) take its place.*

A widget about one number (weather now, air quality, a price, a rate) is the detail widgets' face:
a `ReadoutBlock` at the view's top, start-aligned, on the family's 28 (`Use(FamilyType.Big28)`; the
kind's sizing made from its widest case), the line under it its own (the sky, the band, the session), and
the fact rows its config picks (`RowBlock(RowKind.Fact)`, the value primary) 8 under it. A change is the
Readout's delta, folded beside the value or under it by `ReadoutRules.Fold`, secondary when rising,
Critical when falling ([S-6707]); a history is a `ChartSeries` band to the card's foot in the same
role. With no answer the view calls `OnlineParts.ShowState(row, status, glyph, retry)`: the Status row
at the top, a problem with Retry where asking again helps ([S-6734]); an answer kept through a
failure stays on screen and the header's problem glyph (`OnlineParts.Problems`) says so.

### 16.2c The Tile, for a one-readout widget (G4, 2026-10-29)

*2026-12-23, WR-171: superseded for every kind that is not a list; see section 20. The press
face (20.12) takes its place for the quick settings and the power buttons.*

A widget that is one glyph and its name (the quick toggles, the power buttons) is a `TileBlock` filling
the view: the view keeps the whole slot as its hit target
(its background `Family.Brush(ColourRole.Clear)`), lays the block out in the form its box holds
(`IWidgetSizeAware`: `Use(ButtonForms.Face(look, width, height, TileBlock.Words(why, inner)))`, [S-20705]; planned on the
family's widest name so a change of state moves nothing), takes the card's corners for its fill (`IWidgetCorners`), and on
every change calls `Show(glyph, name, state, tone)` and `Face(pointer)`. The tone says it all: on is the
accent tile (or circle), off the item layer's, not known secondary, unavailable disabled, critical (a
power button armed or failed) the glyph, the text and the ring in Critical; no Status row, the tile shows
its state (DECISIONS 4). A button with an arm ring is `ringed`: its glyph stands inside the ring
(`TileRules.RingGlyph`), and `Ring.Drain(remaining, left)` drains the ring on the compositor with no UI
timer ([S-1913]). Its module declares `WidgetTraits.OneReadout` ([S-6737]): the only widgets whose
glyph or readout may climb the Hero steps (`ReadoutRules.OneReadout`); the render walk reads the same
trait.

### 16.2d Files, stores and special widgets (G6, 2026-10-29)

*2026-12-23, WR-171: the Readout as the face of the Recycle Bin and a drive is superseded; see section 20.*

A grid of items (a folder's Grid and Icons; the Shortcuts list that also was one went on 2026-11-13, and
what one shortcut was is an own icon of the one desktop icon kind, `desktopItem`, drawn in `DesktopCell`) stands desktop icon cells (SPEC [S-19900]; `RowCell` and `RowRules.Cells` are gone since
2026-12-22), each cell's selection mark `SelectionChrome`'s, its look `SelectionLook`'s. A list or a table of files is the Row block (a table's columns on `RowBlock.Cells`, the
titles a Caption line at the text edge), the mark behind the row over its full width. A widget about one size or share (the Recycle Bin, a drive) is a Readout
sized on its widest case with its line under; a drive's bar is a `ChartBar`, its ring a `ChartRing`;
the one thing a person does to it (Empty) is the Controls row's main action at the bottom inset. A
colour that is the data's (an app's in the screen-time widgets, a pen, the selection's marks from
Windows' highlight, the item palette's) goes through `Family.Data`/`HexBrush` and is drawn as a bar, a
dot, a series or a wedge of the family's stroke; a part not in focus is drawn at the wash, never at an
opacity of its own. A picture, a stream or ink is content: only the header, the Status row (a missing
folder, a stream that dropped: one row at the top, Retry where reading again helps) and the overlays
over it (the Solid role, radius 4, 28 icon buttons) follow the family. `RingFace`, `HeroLayout` and
`ScreenTimeLayout` are gone; `UnavailableLook` stays, the disabled role ([S-1940]).

### 16.2d A timer, the clock and a transport (G5, 2026-10-29)

*2026-12-23, WR-171: the timers as items on the bases are superseded; see the timers' frame, section 20.12.*

The timers (alarm, countdown, stopwatch, pomodoro, focus session) are each one item on the bases, their Style
picking it (SPEC [S-18700]): `BaseStyles` the options and the card, `ItemFace` the view, their controls the item's
controls part ([S-18690]); there is no timer face. The clock's and a transport's rows below are the `ControlsBlock`'s. One main action: the start/pause toggle
(`Main`, `Relabel` to Pause), an alarm's Dismiss; icon buttons for reset, lap, skip and steppers; an on/off
state is the row's `Switch` (`Set` to show a state read back). The row never drops a button; the keys
and the card menu reach them too. Split-flap cards are `FlipCard`s sized by their widget's plan
(the clock's, `ClockFace.Flip`: 1.4 by 1.3 of the figures' step, 8 apart). A transport's Play is `MainIcon`; a slider in a
row's meter place is `ControlsBlock.RailSlider`.

### 16.3 The guard

- **Source** (`FamilyGuardTests`, in the Modules tests): a number given for a type size, weight, spacing,
  thickness, radius, size, stroke or opacity; a second ramp or an old helper (`FluentType.*`,
  `HeroLayout.*`, `HeroFit.*` but `Ems`, `Fluent.Space5`, `OverlayRadius`, `RowHeight`,
  `EmptyState`); a colour made from numbers outside `HexBrush` and `ShellColours`, a `Colors.*` that is
  not a fallback, a `#RRGGBB` string; a theme brush outside the roles; and in a module or a block, the
  shell's own tokens (16.4). Each fails: there is no list of exceptions any more (it held 505 entries
  on 2026-10-29 and every phase shrank it; the shell sweep emptied it and it is gone).
- **Render** (`powershell -ExecutionPolicy Bypass -File scripts/family-check.ps1`, needs a Debug
  build): every kind at its min, natural and max, in each theme, state and style, walked; any finding fails it (the list it once held
  has been empty since group G5 and is gone). Run it in the definition of done of any widget work;
  `-Kinds a,b` for the ones you touched.

A widget that needs something the blocks lack (a row look, a chart variant) gets it as a block change
first, in its own SDK commit with tests (4.1); a value the family has no token for is a token first.

### 16.4 The app's chrome (shell sweep, 2026-10-30)

The edit bar, the menus, the view bar, the notices, the pickers, the layout editor and the card's own
fill, markers, fault and waiting states are drawn from the same tokens as a widget: their spacings on
the scale, their type the family's steps, their glyphs the family's icons. Two tables hold what the
family has no token for, the shell's alone (the guard fails on a module or a block naming them):

| what | token | for |
|---|---|---|
| measurements | `ShellMetrics` (`Themia.Sdk/Kit/Family/ShellTokens.cs`): `OverlayRadius`, `Chevron`, `Shadow.*`, `Bar.*`, `Flyout.*`, `Page.*`, `Inline.*`, `ViewBar.*`, `Notice.*`, `Details.*`, `Window.*`, `LayoutEditor.*`, `Picker.*` | Windows' and Karpo's measures, each with its source: the edit bar's 48 and its 256 selection room, a flyout's 580 and its 8 beak, a page's 48 and 60 rows (pinned by `ShellTokensTests`), the view bar's squares, the toast's 364, the settings page's 48 title bar and 36 inset |
| colours | `ShellRole` (`ShellRoles.Key`, drawn by `ShellBrush.Of`): `Flyout`, `FlyoutStroke`, `Acrylic`, `Raised`, `Layer`, `CardBase`, `CardFill`, `CardStroke`, `AccentText`, `AccentHover`, `AccentPressed`, `AccentDisabled`, `TextOnAccentDisabled`, `ControlHover`, `ControlStrokeHover`, `SwitchTrack`(`Disabled`), `SwitchRimDisabled`, `StrongFill` | the chrome's sheets, the card's own brushes, the accent's states, a drawn switch |
| fixed colours | `ShellColours`: `Shadow`, `None`, `WindowsAccent`, the motion palettes (`Phosphor`, `Space`, `Star`) | colours no role or data gives; with `HexBrush` (data, the user's design, `Wash`, `Ink`) the only places a colour is made from numbers |

The card's fault and waiting states and the Set up row are the Status block ([S-6714]); a notice's
severity is the accent, Caution or Critical (never `Gain`, which is a price's only, [S-20691]).

## 17. Sizing: every size, a few forms

Owner's order 2026-12-23 (docs/WIDGET-RULES.md WR-156, WR-157): every widget is resizable in every direction; "the layout does
not set the size now, the layout just gives a few different options of how a widget can look like, you may add / remove details
depending on size, but try to keep it to a minimum"; "design them in a way that they still show useful information even when
they are very very small. try to minimize empty spaces as well when they are big." SPEC "Widget sizing (SIZE)",
[S-20600]..[S-20606]. There is one path; `OnePathSizingTests` fail on the names of the old ones.

*2026-12-23, WR-171: every size and the few forms stand; a face scaled up to fill its card (17.2, 17.3, 17.4) is superseded for every kind that
is not a list: type and icons stand on steps and a larger card adds facts; see sections 20.2 (D2, D5) and 20.3.*

### 17.1 The contract (`Themia.Sdk`, pure)

```csharp
public sealed record WidgetSizing
{
    const double Least = 20, Ceiling = 3840;       // every kind's, on both axes ([S-20601])
    SizeDip Natural;                               // what a new card gets; all a kind states
    static WidgetSizing Of(double width, double height);
    static WidgetSizing Fixed(SizeDip size);       // a desktop icon alone
}

// on WidgetDescriptor:
required Func<WidgetConfig, WidgetSizing> Sizing { get; init; }   // pure, from the config
```

A card is any whole number of cells from 2 x 2 up. The host adds a kind at Natural, resizes it one cell at a time on each axis,
paints the stored rect, and leaves the size alone when a setting changes ([S-20068]). Natural may read the config and ambient
facts the host owns (language, 12/24-hour time, text size), never the instance (rect, scale, joins). Natural is a new widget's
alone: a setting that moves nothing but Natural does nothing on a placed card, so do not offer one.

### 17.2 Forms: what shows at a size ([S-20602])

A view or base states its forms as data and asks one function:

```csharp
new FormNeed(Detail: 2, Width: 182, Height: 20, Text: 14, Glyph: 16)   // needs at scale 1, inside the insets
{
    Cut = 150,        // the width it still stands in with its long text cut (0: nothing is cut)
    Reads = 14,       // the size of what the widget is about (its value); decides between two forms of one Detail
    Centred = true,   // a few parts in the middle of the card: the smaller inset
};

FormChoice choice = FormFit.Fit(forms, cardWidth, cardHeight);         // choice.Index, choice.Scale
```

- The richest form (`Detail`) whose smallest text is at least 9 and smallest glyph at least 12 at its scale wins. Two forms of
  the same `Detail` are two arrangements of the same parts (a row and a stack): the one that draws `Reads` larger wins. If none is
  legible the last is drawn: end the list with the one thing the kind is about.
- The scale is the largest the box holds. There is no upper stop.
  *2026-12-23, WR-171: superseded for every kind that is not a list; see section 20.*
- The insets are `form.InsetAt(length)` per axis: 12 from 54 up, 5 at 30, 2 at 20.

How to put a face on it:

1. **List its forms in a pure class beside its layout** (`RowForms` is the model; the tile and the button, whose parts have sizes of their own, use `GrowingFit` instead, [S-20707]: `TileForms`, `ButtonForms`): an enum, and a function from the measured
   parts to a `FormNeed` or null (this item has nothing for that form). Three to five are enough: everything; without the second
   line; icon and value; the value; and a stacked variant where the box can be far from the natural shape. Drop in this order:
   what decorates (a bar beside a number, a second line), names, icons; the value goes last.
2. **Measure widths on the widest value the kind states** (WR-15), not the reading of the moment, so nothing jumps as it runs.
3. **At the natural size the first form must come out at scale 1.** State its height as `FamilySpace.Within(natural height)`.
4. **In the view**: fit in the measure pass, show the parts of the form, lay them in `card / scale` and draw them under a
   `ScaleTransform` (`ItemView.FitRow` and `ArrangeRow`), or give the scale to `ScaleBox`. Never compare a width with a number, never
   pick a type step by size, never clip.
5. **Buttons**: a control whose glyph would be under 12 is left out with its form; a button never stands for the widget.
6. **What has no scale** (a list, a graph, a month, an editor): more items, more points, more text as the box grows; at a small
   box its last form is its headline as a row (the next meeting, the graph's value, the count), drawn through
   `ItemList.Alone` / `ItemFace`, which already has every form of [S-20604].

A single item on the row or thin row base has all of this for nothing: every `MetricView` kind and every `ItemFace`.

*2026-12-23, WR-171: superseded for every kind that is not a list; see section 20. Every `MetricView` kind is the one-fact card (20.11).*

### 17.3 Items of one size (SPEC [S-14810])

Repeated items never scale with the card. `ItemSize` (`Themia.Sdk/Widgets`, whole device pixels): `Optimal` (the natural in
whole cells), `Lay` for a stack, `Rows` / `Reach` / `Count` for like rows, `RowReach.Span` a list's viewport.

| Block | Its size | Beyond it |
|---|---|---|
| Row (`RowBlock`), kit list, item list | its optimal, touching, from the content's top ([S-12807], [S-14810]) | the last cut by the card's foot or the add row; empty room under a shorter list |
| Calendar month | a grid of the card: its cells fill it up to its largest numbers ([S-21822], WR-9) | none |
| Readout, single item, tile, gauge, clock | its form at its form's scale | shared evenly round it |
| Chart, picture | the box | none |

*2026-12-23, WR-171: the line of the readout, single item, tile, gauge and clock is superseded; see sections 20.2 (D2, D5) and 20.4.*

**A list**: on the kit, implement `IKitRows` on the config (`Rows`, how many a new card stands: the kind's
own number, get-only, never stored and never a line, SPEC [S-19929]; `Lines` 1 or 2, copied in `Clone`, held to range in
`Repair` where they are the user's) and `IListLayout` for its Layout tab, state
`Sizing = c => KitSizing.Sizing(choice, addFooter)` (its natural) where `choice` is the rows as
drawn (a one-line style has one line). An `IKitConfig` passes its rows to the plan by itself (`IKitConfig.Choices`); a view that
plans itself passes `KitChoices.Rows`. The kit then plans one column, its lines, every field it has
on, at every size; the rows keep their one size, the last one the card reaches cut by its foot; more items scroll
inside them (SPEC [S-14810]).

Rows, list rows and their fills run edge to edge and carry the 12 side inset as their own padding; a chart, a tile's ground
and a cover run edge to edge. A fill at a card corner takes the card's corners (`IWidgetCorners`, [S-11883]).

### 17.4 Good enough, in numbers

- **20 x 20**: the value's figure at 9 or more, or, where the kind's widest value cannot be, its icon at 12 or more. Never an
  ellipsis alone, never a blank card.
- **From 80 x 30 up**: something in words or figures, at 9 or more, nothing clipped and nothing past the insets.
- **Growing never takes away**: a card wider and taller than another shows at least the same parts.
- **Above natural**: the block's ink reaches the inset on at least one axis. What is left on the other is shared evenly on both
  sides. If more than about half of a box between 1:3 and 3:1 is empty, the kind needs a stacked form (or more items).
  *2026-12-23, WR-171: superseded for every kind that is not a list; see section 20. What is left stands empty at the foot (D5).*
- **At natural**: exactly the design as it is.

### 17.5 Test it, look at it

- **Tests** (pure, no window): the form at a handful of boxes; a sweep over widths and heights that every chosen form fits inside
  its insets and is legible; that a larger box never says less; scale 1 at natural. Copy `RowFormsTests`.
- **The matrix** ([S-20606]): `Themia.exe --render widget <Kind> <out.png> [--style <name>] --state sample --machine sample
  --sizes matrix [--theme light]`, one labelled sheet of 21 boxes (20 x 20 to 800 x 800, strips, columns, squares, natural).
  Look at it before and after; one dark and one light. `--sizes 60x60,30x400` draws single boxes, `--sizes steps` the natural
  cell by cell.
- **The size check** (`python scripts/size-check.py --exe <exe> --kinds <kind>`; `--styles`, `--states`, `--sizes`, `--theme`
  narrow it): the kind at the matrix and at some 45 boxes between, for what a person finds on the sheet: a blank card, letters
  cut, content inside the inset, text under 9 and glyphs under 12, a text cut to a stub, "18 %" for "18%", a larger card that says less, and how
  empty the large boxes are. One table, `TestResults/size-check/sizes.md`, a row a fault with its boxes. `--reference <dir>`
  holds the natural box against an earlier run's `<out>/natural`; `--ground transparent` draws the Transparent card.
- **The item check** (`scripts/item-check.py`): the owner's rules on repeated items (WR-1..WR-6) at the matrix and round the
  natural. An item alone in its card is not asked them.
- **The gap check** (`scripts/gap-check.py`): the bands between the ink and the card's edges at the matrix, against the inset of
  each side ([S-20603]); a reading in the middle of its card, on the inset of one axis from its natural up; plots, fields and
  pictures edge to edge.
- **SPEC**: the kind's own `SPEC.md` states its natural and its forms on the tag of its layout.

### 17.6 The design check

`python scripts/design-check.py --exe <exe> --kinds <kind>` holds a kind to the design rules that can be measured
([S-20606]; WR-170..WR-174). It draws what the size check draws, from the same cache, so run both: the second draws nothing.
`--styles`, `--states`, `--sizes` (`--sizes matrix` for a quick look), `--theme` and `--ground transparent` narrow it.
It writes `TestResults/design-check/design.md` (`--out` for another folder), `design.json`, and the sheets it judged in `png`.
It exits 1 on a fault; warnings alone pass.

| Rule | A fault when |
|---|---|
| `step` | a text is drawn, with every scale round it, off the type steps 12, 14, 20, 28, 40 (9 only in a box Caption does not fit; a clock on the Transparent card is fitted by whole sizes from 12, [S-21481]); or on a Hero step (68 to 192) in a kind that is not in `FACES`, the table at the top of the script |
| `icon` | a font glyph is not 16, 32 or 48; a glyph is the largest thing in a body with words; a glyph or an item's picture grows by a larger factor than the largest text. Warnings: a glyph taller than the headline's line, a button's glyph the largest thing, an item's picture taller than the text beside it |
| `inflate` | in a large box the largest text is more than one step over the natural size's, or the box shows nothing new and only draws larger |
| `sides` | the body, or a list's rows, stand at another distance from the left than from the right, or off the title's left edge; on a Transparent card, off the card's edge |
| `flip` | the headline is centred in one box and at the left in another, both 100 wide or more (a narrower form is centred) |
| `echo` | the body says the title bar's words again |

**Reading its table.** One row is one fault of one look: its rule, what is wrong, then every box it stands in with the value
measured there, as `400x400 (52 "31 %" (set at 14))`: drawn at 52, set at 14 with a scale round it. Many boxes in one row are
one cause: fix the form or the scale, not the box. Start with `step`: a scale round the face is often the cause of the `icon`
and `inflate` rows too. Under the findings stands a list, no finding: whether the natural size has a title bar, and the boxes that
have none.

**What it does not see**: whether a figure has its reason, whether a style is worth having, colour, how an item's picture grows with the
Item size setting, the cells of a grid or a month, and right edges in a run at one width (what is right-aligned is told by
boxes of different widths). A pass is not a review.

## 18. Ready-made groups (recipes)

A ready-made group is data: several widgets of kinds that exist, placed touching (so they draw as
one panel) and locked together as a group under the recipe's name (SPEC [S-2450], [S-2470]..[S-2475]).
The add menu lists them in its first column, "Ready-made", and its search finds them with the widgets.

**Adding one** is two edits, no code:

1. An entry in `ReadyMadeGroups.All` (`src/Themia.Core/Model/ReadyMadeGroups.cs`):

   ```csharp
   public static ReadyMadeGroup Focus { get; } = new("focus", Str.Groups_Recipe_Focus, Str.Groups_Recipe_FocusAbout, Glyphs.Timer, AddFolderId.Notes,
   [
       new("clock", new(0, 0, 300, 140), Config: """{ "showDate": false }"""),
       new("pomodoro", new(0, 140, 300, 200)),
       new("tasks", new(0, 340, 300, 320)),
   ]);

   public static IReadOnlyList<ReadyMadeGroup> All { get; } = [ThisPc, MyDay, Weather, Focus];
   ```

   A widget is `ReadyMadeWidget(Kind, Box, Config?, Header?, Label?)`: the kind's widget id (as the
   add menu and the first-run seed name it), its box in DIPs from the group's top-left corner, and only
   what differs from the kind's defaults: a config fragment in the state file's shape (merged over the
   default property by property), a header placement, a title. A place, an account or a folder is left
   to the widget's own Set up, as on the first-run desktop: never someone else's town.
2. Its name and a one-line description in `src/Themia.Sdk/Localization/Locales/groups/en.json`, keys
   listed under `$englishOnly` until they are translated.

`ReadyMadeGroupsTests` (tests/Themia.Modules.Tests) then holds it to the rules: every kind installed,
every config property one the kind has, two widgets or more, no boxes overlapping, every widget
touching another, the whole within a 1280 × 720 work area. Look at it placed with
`Themia.exe --render recipe <id> <out.png> [--states kind=state,..]` (Debug): a widget given no state shows
its "sample" preview where it has one.

Adding one counts against the free limit as adding its widgets one by one would ([S-1065]): all or nothing.

## 19. Taking part in view links

What a user points at in one widget lights the same thing in the other widgets of the view (SPEC "View
links (VIEW-LINKS)", [S-3300]..[S-3311], [S-11900]..[S-11958]; Karpo's channels, `docs/widgets.md` §9).
A kind takes part in four moves:

1. **Declare it.** The descriptor says what the kind publishes and follows:
   `Links = LinkUse.Of([LinkTopicId.HoveredFile], [LinkTopicId.HoveredFile])`. There is no per-widget
   opt-out. The kind's code must name exactly those topics (`LinkTopics.X`, the conformance test
   `S11906_`), so a shared part takes its topics as arguments (`ScreenTimeLinks`, `LinkLights<T>`,
   `MeterSource.Instant`, `MeterSource.Drive`). SPEC's topic table is made from the declarations
   (`S11907_` prints the table it wants).
2. **Key it through `LinkKeys`.** An app is its lower-case executable stem, a person the address
   lower-cased else the name folded, a file its full path case-folded, a drive "C:", a device its twelve hex
   digits. Never a key of a kind's own: two kinds that show the same thing must publish the same value.
3. **Join the board.** Hold a `WidgetLinks`: `Follow(topic, handler)` once (it is told the value at once on
   every join), `Join(surface.Links)` in Attach (Bind runs first), `Leave()` in Detach,
   `Set(topic, value or null)` from the pointer and from the keyboard cursor ([S-3307]). Edit mode is
   handled for you: the boards go quiet.
4. **Draw the one look.** `LinkLights<T>` registers the parts as they are drawn (`Row` for rows, cells
   and items, `Mark` for a chart's parts; `Clear` before a redraw) and repaints only fills and opacities:
   a row pointed at elsewhere takes the item layer's hover fill, a picked row the selected fill and the
   accent pill, a chart's other parts go to 0.6 (pointed) or 0.3 (picked). A whole card that is the thing
   uses `LinkCard<T>` or `LinkLook.Row(view, light)`. A kit list decorates its rows through the
   binding's `Decorate`/`Redrawing` hooks. Using `LinkLights`/`LinkLook` paints items, so the kind has
   `WidgetTraits.HasItems`.

Never: scroll, page or resize for a hover (a selection may page); rebuild rows to light one; light a value
the widget does not show; animate. A store scene can set links (`"links": { "hoveredDate": "today+1", ... }`,
[S-11909]) to picture the effect.

## 20. Design rules: what stands inside a card

Owner's order 2026-12-23 (docs/WIDGET-RULES.md WR-170..WR-174). Section 16 says what a widget is drawn from, section 17 at which
sizes; this section says what stands inside: which facts, where, how large, which icons, and what a larger card adds. Where an
older section says otherwise, this one holds. The owner's sentences win over every rule here. A kind moves onto these rules with
its own change; until then its own `SPEC.md` says what it still draws. A type or member is named below where it exists; a rule
without one is held by the kind's own tests.

### 20.1 The order, in the owner's words

- **WR-170**: "the design should be professional, icons should not just be used as fillers. the data shown needs to have a
  purpose. they also have to fit in in the whole scheme, not just every widget individually." The same evening: "i liked the
  theming and styling of the widgets. just not the layout and contents inside." and "the spacing between the items or widgets
  are already good and well though out. this should not be thrown away."
- **WR-171**: "the idea with the base style should be forgotten as well. (except for the list widget ones.) but it should be
  realized more by having design rules that all of the widgets adhere too, not all have to have the same layout on all levels
  though."
- **WR-172**: "cpu gpu and these similar widgets can also get a header again, the same as the list widgets and similar ones
  have"
- **WR-173**: "you can leave out types / styles as you may. you dont have to implement all of them. they should just be there if
  they make sense and are different enougth."
- **WR-174**: "for the contact ones for example there is just not enough information density in them. also the paddings on the
  sides are not equal everywhere [...] also the icons are just very large when you have large items, the icon is basically the
  thing that scales the most, which i dont like."

### 20.2 The fifteen rules

These are common to every widget; the layout is each widget's own. The reason follows each rule.

- **D1 The theme stays.** Card, colours, fonts, weights, radius, the lists' title bar and their three item heights (30, 40 and
  60), a fence's cells, the 10 DIP grid and the spacing between items and between widgets are as they are. No new colour, font,
  shadow, gradient, border or card shape. *Why: the owner likes the look; only the inside was wrong (WR-170).*
- **D2 Type stands on steps and never scales with the card.** Caption 12, Body 14 (Strong at 600), Title 20, Big 28, Big 40. A
  card uses at most three steps, four above 400 x 300. A figure is Body Strong in a line, Title or Big 28 in a block, Big 40 at
  most. Only a face read from across the room (a clock, a date page, a running timer, the user's own Text, Quote, Header, Icon)
  uses the Hero steps (68, 96, 136, 192), and then a step chosen by the box, never a free scale. Caption is the least step for
  words at a card's natural size and above. In a box too small for Caption a least form may go down to 9 as the box shrinks
  ([S-21181]), so that a very small card still says its figure; nothing is drawn under 9, and nothing between the steps above
  12. *Why: neighbouring cards then share their sizes.*
- **D3 An icon is never a filler and never the part that grows.** A glyph stands only as a button; as a state (warning,
  charging, muted, stale); as the thing itself (a file's or an app's icon, a person's picture or initials, a stock's logo, the
  sky, the moon's phase); or alone in the very smallest boxes of a kind that has no figure. Never a kind's glyph beside its own
  name. Sizes are 16, 32 and 48; an icon does not grow with the card. In a list item it grows less than the text block and is
  never taller than it. *Why: "CPU" is a word, and the glyph beside it says nothing more (WR-170, WR-174).*
- **D4 Every figure has its reason.** A number has its unit and at least one of: the word for it ("Good", "Charging"), its limit
  ("of 32 GB"), its trend (a line), its change ("up 1.2%"), its cause ("Chrome 31%"), what comes next ("rain from 3 PM"). A fact
  that never changes, or means nothing alone, is never a headline. *Why: a bare "3.41 GHz" answers nobody's question.*
- **D5 A larger card adds, it never inflates.** A kind has an ordered ladder of facts; a larger box takes the next: a context
  fact, a trend, a scale on the graph, a longer history, a few causes, more rows. Nothing a smaller box shows is missing in a
  larger one. A larger box is filled with facts first, everything the kind knows that is worth saying, then by the graph or the
  list up to its own limit: "try to minimize empty spaces as well when they are big" (WR-158). Only what is left after that
  stays empty, at the foot: "worst case you have empty space which is fine" (WR-153). It is never filled by scaling type, icons
  or pictures. *Why: the same two facts drawn larger are no reason for a larger card.*
- **D6 One frame.** Content starts one inset from the card's edges (12, less in small boxes by [S-20603]), on the left edge of
  the title bar's text. Left equals right, in every card and every item. In a row the name stands left and the figure right, in
  digits of one width. A graph runs edge to edge at the foot. Alignment does not flip between sizes. *Why: unequal sides look
  off (WR-174), and a card that flips reads as another widget.*
- **D7 The title bar is the lists' own.** The lists keep it; the system meters have it (WR-172); another kind takes it where it
  is a panel of several facts; a single small fact has none. The body never repeats the name, with the bar shown or hidden.
  *Why: a name is said once.*
- **D8 Colour means something.** Accent: pressable, on, selected, the user's own mark, and the data itself: a graph's measured
  line and a level's fill. Green stands only where a thing is judged good against bad by its sign (a rising price and its
  graph), never for "fine" on a meter. Red: loss and broken. Amber: needs a look. Everything else stands in the text levels. A
  full accent fill is only on a control that is on. A healthy reading takes no other colour than the accent of its line or fill.
  *Why: one bright blue for everything says nothing.*
- **D9 A small box says one useful thing, with its subject.** 20 x 20: the short figure or the state. 40 x 20: figure and unit.
  From about 80 x 20: name and figure. Never a lone glyph where a figure fits, never an ellipsis alone. *Why: "useful
  information even when they are very very small" (WR-158).*
- **D10 A style exists only where it shows something different.** Sizes of one design are no styles (20.8). *Why: WR-173.*
- **D11 A list keeps its look and gains inside the item.** Title bar, the item heights 30, 40 and 60 and the spacing stay; an
  item says more facts, on two or three lines or in columns, with equal sides and a bounded picture, and has only the buttons it
  needs (20.10). *Why: WR-174.*
- **D12 Purpose first.** A widget answers one question at a glance, its SPEC names the question, and the first thing the eye
  reads is the answer. *Why: what does not help the answer is a filler.*
- **D13 At home on the grid.** A natural size is whole cells and looks right beside a fence and a list of the same width: 300 is
  the common width, items are 30, 40 or 60 high. *Why: widgets are seen together, never alone.*
- **D14 Real data.** A design uses facts the module already reads. One that needs new plumbing is left out until it is there,
  and the card stands without it. *Why: a place kept for a fact that never comes is an empty place.*
- **D15 Words.** Short, plain, sentence case, numbers with units, times relative where that is what the user wants ("in 12m");
  no jargon, no kind's name repeated. *Why: a card is read in passing.*

### 20.3 What a box says as it grows

- **A box that contains another never says less.** Walk 20 to 800 in width and in height, with and without the title bar, on a
  card and Transparent, in every state and style: the set of facts said (the subject, the figure, the end of the sentence, a
  row) only grows, and the figure is never drawn smaller. Where any other rule or a drawing contradicts this, this rule wins.
- **A part never comes and goes with the length of a text or with the data.** Decide on the widest value the format can write
  (an hour-long track's time, "100%", "888 MB/s"), never on the present one.
- **A new part never costs what stood before.** It appears from the width at which the parts before it stand whole; a name that
  was whole one step narrower is not cut by the newcomer.
- **Where two parts do not fit side by side, the secondary one goes**, never the end of the sentence.
- **The smallest forms name their subject and their figure** ("Air 118", never a bare "Risky"). A figure stands alone only where
  nothing else fits; a strip with room says name and figure, then the sentence.
- **Low boxes (20 and 30 high) are one ladder by width.** A name too short to be of use ("Nort...") is not shown: the form
  before it stays.
- **A thing is said once.** A line never says what a row under it says; a row whose value the card has said already is left out.
  One card has one name for one thing: a short word and the long official name of a state never stand together.
- **A fact that says nothing happens is not shown** ("Do not disturb: not changed"), and a part of a count that is 0 is left
  out. A wording is chosen for what it says, never for the DIPs it saves at one size.
- **Never claim more than the data covers.** "All week" needs seven days of data; with less, say up to the last day there is.

### 20.4 Where content stands

- **From two lines of words on, content starts at the top inset; the bare room is at the foot**, never in the middle of a card.
- **A single object is centred**: a dial, a clock's digits, a calendar page, a picture, a gauge. So is a least form, which is
  one object: one figure or word, or one figure with a single line under or over it (the press face under 100 wide, a timer's
  least form, the one-fact card's low forms).
- **What follows, follows at the gap.** A control row, a slider, a progress line, a strip or a block stands at the family's gap
  under what it belongs to, at every size. It is never pinned to the foot with bare room over it; a line at the foot is for
  forms whose content reaches the foot.
- **Sides.** 12 left and right on a card, none on a Transparent one (`CardForms.Side`, WR-127); two halves of a Transparent card
  keep 24 between them (`CardForms.Halves`). A length that holds text grows with the user's text size (`CardForms.Of`,
  [S-21000]).
- **A mark keeps 4 from its figure** in the least boxes; where that does not fit the figure's short unit goes first.

### 20.5 What is cut, and what never

- **Whole or absent**: a time, a figure, a quote, a unit, a fact of a context line, a title bar's phrase. A range falls back to
  its start, a quote to its author, a figure to its shorter form.
- **Only a name or a title may end in an ellipsis.** Two names on one line ("artist · album") are one text that may; the second
  is no part of its own that shows only when both happen to fit. A list item's sentence (a mail's subject, a message, a
  headline) is its title.
- **Every text is given in all its wordings, longest first**, and the drawing takes the longest that stands whole. Give the
  first piece of every line a short wording, or it stops those after it.
- **Measure the translated text** (`TextRuler.Wide`), never a count of letters.

### 20.6 States

- **No reading**: "--" in the figure's place and the reason as the one context line; no picture, row or graph (WR-10). A real
  error with nothing held is the message base ([S-18670]) with Retry; a kind that waits for a place or an account shows Set up.
- **An old reading stays** and is marked once, "From 8:12 AM" with the warning glyph; a box too small for it says so in the
  tooltip. The mark never moves the figure.
- **Every state has a preview**: loading, offline, failed, stale, empty, the worst value and every state the kind's data knows.
  Look at each at the natural size, as a row and as a tile. The previews are Debug files in the module's `Preview/` (6.7).

### 20.7 One wording for one thing

A length of time, a clock time or a percent is written one way on the whole desktop, by the app's one formatter in the user's
language. No frame and no kind has a wording of its own for these.

| | What | The one way | Reads |
|---|---|---|---|
| W1 | a length of time | `Formatting.Duration(locale, span)` ([S-22030]); with `parts` its largest units in a row, days to seconds, and `zeros` for a ticking figure | "4h 20m", "3h", "<1m"; "3d 5h", "12m 5s" |
| W2 | "in", "ago" | `LocaleFormat.Relative`, one unit; a phrase of two units is a translated sentence with a `{duration}` place W1 fills | "in 3 days"; "Sunset in 5h 56m" |
| W3 | an age in the age column of a list | `KitText.Compact`, `ItemEnd.Age` in an item | "4m", "3h", "2d", from seven days "Dec 14" |
| W4 | a clock time | `LocaleFormat.Time` | "6:45 AM", "18:45" |
| W5 | a full hour | on an axis `LocaleFormat.Hour`, in a sentence `LocaleFormat.HourSaid` ([S-21878]) | "2 PM", "14"; "from 2 PM", "ab 14:00" |
| W6 | a percent | `Formatting.Percent` (a fraction), `LocaleFormat.Percent` (a percent) | "84%"; another language's space and order are the formatter's |
| W7 | a date | `LocaleFormat.Date` | "Dec 25", "Friday, Dec 25" |
| W8 | a number, a size, a rate | `LocaleFormat.Number`, `Formatting.Bytes`, `Formatting.Rate` | "3.4 MB/s", "419 GB" |

- W3 is for the column alone. An age inside a phrase is words, W2: "Edited yesterday", never "Edited 1d".
- A time read from hourly data is a full hour, W5, never "7:00 PM".
- A range inside one half of the day says it once: "11:00–11:45 AM" (`ScheduleWords.Range`).
- A time left in a box 20 or 40 wide is `ShortSpan`'s ([S-21550]), never a bare number.
- A figure may set its unit letters smaller and secondary; its text is still the formatter's.
- **A span of time is said once in a card**, and once in each half of a card of two directions. Where the legend over the graph
  says "Last hour", neither the headline's line nor a row's name repeats it. Where no legend stands the line says "in the last
  hour" if that fits whole, else nothing; never "in 1h".
- Test: the text a kind writes equals the formatter's for the same value, in English and in one other language.

### 20.8 Styles

- **A style exists where it shows the data differently**, not larger, smaller or with a part more. A size of the same design is
  a form (17.2), a part shown or hidden is a part (15.3).
- **A kind with one design has no style choice**: no `Style` in its config, no line in its settings
  (`WidgetStylesTests.S6001_`).
- **A cut style is gone**: its enum value, settings, code, SPEC lines and tests. Its stored name is mapped as data beside the
  style enum with `IRetiredStyles<T>` ([S-21330]), a test per name; the saved widget keeps its box and the log says it. There is
  no second way.
- **A setting that goes with it goes whole**; one that draws nothing in the current look is not shown (WR-136).

### 20.9 How a card is built, and its proof

- **One pure rule lays the card**: for a box it says which parts stand, where, in which wording and on which step. It has no
  WinUI type and a file of its own. The view draws what the rule says and chooses nothing. Kinds that share a design share the
  rule and the view.
- **A `PlacedPanel` draws it** ([S-21005]): `Lay` asks the rule, `Put(part, box)` places a part, a part without a box is not
  drawn. Write a child (a text, a mark, a tooltip) only on a new size or new data, and otherwise only place it; new data is said
  through `Again()`, never with `InvalidateMeasure` or `InvalidateArrange` from outside. A panel that writes in every pass
  measures without end.
- **A view that draws in its whole box** owns the card's top edge (`IWidgetTopEdge.OwnsTopEdge`), or the rule is asked for a
  lower box. A meter on `MeterFrame` leaves that to the frame.
- **No number in a view** that is not a family token or made from one (`FamilyGuardTests.S6730_`).
- **Tests** walk every 10 from 20 to 800 both ways, in every style and state, and skip nothing: never less said, every size a
  step, whole DIPs, no part over another or past the card, left equal to right. `GrowthWalk` (`tests/Shared`) is a shared walk.
- **Guards to run for a changed kind**: `WidgetStylesTests.S6001_`; `StateFixtureTests` (the every-kind fixture holds the kind's
  new default config); `FamilyGuardTests.S6730_`; `ModuleConformanceTests.S6570_` (`HasItems` exactly when the view paints
  items); `HeadedBoxesTests.S20450_` (headed lists only); `SpecTagGuardTests`; `SettingsInputGuardTests`. A guard is not
  weakened for a kind.
- **The gallery and the ready-made groups keep their small forms.** Never take a box out of `CuratedLayouts` or
  `ReadyMadeGroups` to make a guard pass. Change one only where the new card is not whole in it, to the nearest size at which it
  is.
- **Look at it** on the size matrix, dark, light and Transparent, and beside a list and a fence; then run the checks of 17.5 and
  17.6.

### 20.10 The list item

One item for every list (SPEC "The list item", [S-21591]..[S-21608]): `ItemRows`, `ItemLines`, `ItemTable` and `ItemLayout` say
what stands where, the one `ItemView` draws it, and the widget fills `Item.Lines`, `Item.Facts` and `Item.Cells`. The fence is
no list here: its cells and rows keep their own sizes ([S-21590]). `contact` and `bluetoothDevice` are single cards.

**Sizes** (`ItemDensity`, the setting "Each item shows"). One height per list; no item, width or state changes it. Unread,
current and next are told by weight and colour. A larger size buys lines, never type: the name is Body, a fact Caption, in all
three.

| Size | Height | What it says |
|---|---|---|
| Compact | 30 | the name, one fact 8 behind it, the end |
| Dense | 40 | the name and the end; a line of facts |
| Regular | 60 | the name and the end; two lines of facts, or a bar and a line, or a sentence on two lines and a line |

Headings ("Tomorrow", an app's name) and control rows ("Add a task") are no items and are 30 in every size.

**What an item holds.**

- **The lead**, one class for the whole list (`ItemLeadKind`), so all texts start at one place, 12, 36 or 52. A **picture** (a
  file's, program's or drive's) is 16, and 32 in Regular. A **person** is 32, absent in Compact, where initials cannot be read.
  A **mark** (an outline glyph, a task's ring, a swatch) is 16. **None** for news, clipboard text and adapters. Where no item
  has a picture there is no lead: give a picture that does not exist no `ItemLead.Key`.
- **Two ends on every line.** On line 1 the name left and the item's end right; on the others a fact left and a fact right.
  Never a block centred at the item's right. The end is a reading (Strong, its unit Body and secondary, a warning's colour on
  the figure) or a context (an age, a date, a phone number: Caption, secondary). It is never cut and stands 12 from the name.
- **Facts** (`ItemLine`) are given longest wording first. "·" joins them, never at an end. The fact behind a Compact name stands
  whole or not at all; a text (a subject, a message) may be cut where 96 of it shows.
- **A bar** is 4 high and quiet ([S-21595]). In Regular it takes line 2's place, so `Second` may stay filled for Dense.
- **A button** (Join, mute) is 22 to 24 high at the right inset; the lines end 12 before it.
- **Sides** are 12 and 12 in every size. On a Transparent ground tasks, the feed, the clipboard and the three file lists have 0
  and 0; the others keep 12 inside each item's own card.

**The foot cuts the last item**, with the fade on that one only ([S-21608]); the list scrolls and holds everything. No "whole
rows only", no "6 more" line, no totals line, no larger first item.

**The title bar** stands from 160 wide and 100 high, or 110 wide and 200 high. At its right end is at most one **phrase**
(`HeadView.Phrase`, [S-21603]), the answer over all items: "3 unread", "1 late · 1 today". It is whole or absent, leaves before
the title is cut, and is not there while the list searches, loads, is empty, in an error or rolled up. Colour is on the part
that is wrong only; a part that is 0 is left out.

**Over and under the list.** A block stands over it only where the answer is none of its items: the forecast's sentence, the
bin's size (`HeadFrame.Block`). A graph stands under it only for `networkAdapters`, `drives` and `screenTimeApps`, short lists
whose figure has a course: in one column, when every item stands whole and at least 80 are left, at most 170 high
(`ItemList.Graph`, [S-21605]).

**Width of one column.** Height never follows it.

| Width | What changes |
|---|---|
| under 160 | the name, and line 2's left part |
| 160 to 239 | the lead leaves (a ring, a file's and a program's icon stay, at 16), the bar and the other right parts leave, the end moves to the last line; in Compact it stays while 96 are left for the name ([S-21596]) |
| 240 to 399 | as the size's table says |
| 400 to 599 | the longer wording of line 2 where it fits; a Dense bar 120 instead of 60 |
| card from 600, short items | `floor(width / 300)` equal columns, across and then down, a heading over all of them ([S-21600]); the forecast's days run down ([S-21602]) |
| card from 600, sentences (mail, notifications, news) | one column, the name in a column of its own, 160 wide, 200 from 720 ([S-21601]) |

**Small forms.** Under the title bar's sizes a list is a tile (100 to 159 wide, 100 to 199 high), a line or a figure: its count
or first item in words, by D9. It is the same answer as the phrase.

**Grid and Horizontal list** stand the desktop icon's cells, touching, never stretched, the rest at the right (WR-116, WR-153).
The picture is 32, 32 and 48 in Small, Medium and Large; a larger cell adds lines. Icon only is for people and files: elsewhere
a cell without its figure says nothing ([S-21604]).

**The table** has rows of 30, a title row of 30, 12 between columns. The name is Body, the reading Strong, every other cell
Caption, on one base line. Numbers, dates and phone numbers stand right with their titles. Columns stand in the order of
importance, each only where its longest value fits whole; one too wide is skipped. Only the name (and a mail's subject) is cut.
Nothing to say is an empty place, no "0" and no dash ([S-21606]).

**What each list offers.** A stored value a kind no longer offers draws the nearest and stays in the file until the user picks
([S-21607]). A list that offers one type or one size has no line for it.

| Kind | Sizes (default first) | Lead | List types | Phrase |
|---|---|---|---|---|
| `email` | Dense, Compact, Regular | person | List, Table | "3 unread" |
| `contacts` | Dense, Compact, Regular | person | List, Horizontal list, Grid, Table | none |
| `tasks` | Compact, Dense | ring | List | "1 late · 1 today" |
| `rss` | Regular, Compact, Dense | none | List | "5 today" |
| `notifications` | Dense, Compact, Regular | picture | List, Table | "10 new" |
| `clipboard` | Compact, Regular | none; a colour its swatch | List | none |
| `bluetooth` | Dense, Compact, Regular | mark | all four | "1 low", else "4 of 5 connected" |
| `deviceBatteries` | Regular, Compact, Dense | mark | all four | "1 low", else none |
| `drives` | Regular, Compact, Dense | picture | all four | "1 almost full", else none |
| `networkAdapters` | Dense, Compact, Regular | none | List, Table | none |
| `topProcesses` | Dense, Compact | picture | all four | "31% CPU"; sorted by memory "16.6 of 32 GB" |
| `folder` | Compact, Dense, Regular | picture | List, Grid, Table | "7 changed today", or the Git badge |
| `recentFiles` | Dense, Compact, Regular | picture | List, Grid, Table | none |
| `fileQuery` | Dense, Compact, Regular | picture | List, Grid, Table | "8 in 3 folders" |
| `mixer` | Compact, Regular | picture | List | "3 playing" |
| `screenTimeApps` | Compact, Regular | picture | List | "7 days, 23h 8m" |

The agenda and the meetings have the three sizes too, List and Table; their lead is the time column with the calendar's colour
(20.12).

### 20.11 The one-fact card

Every kind of one reading (the facts of the CPU, the graphics card, memory, battery, drives, network, ping, weather, air, sun
and moon) is one card laid by one plan (SPEC METRICS, [S-21960]..[S-21974]). The kind gives a record, `FactCard`;
`FactCardPlan.Of` says what of it stands in a box; `FactPanel` draws it. A family writes no layout, no drawing and no light of
its own. No title bar and no glyph before the name at any size: the first line names the fact and its subject ("Free on System
(C:)"), and the host, adapter or window stands in the context.

- **Three classes** (`FactClass`). **Live**, a reading that moves: natural 300 x 60. **Moment**, fixed for the day (a time, a
  date, a single pollen): 300 x 30. **Constant**, what nobody waits to see change (a core count, a maker): 300 x 30, its name
  secondary, its figure Body regular at every size, never a picture, graph or colour.
- **The figure** is the only thing above Body: Title from 60 high, Big 28 from 130 high. A word, a date or an address never
  passes Title. The unit is regular and secondary.
- **The reason.** From 260 wide and 50 to 129 high exactly one stands under the figure: a word or short note, or a picture 60
  wide. From 130 high the note opens the context instead.
- **The context** is facts joined by ", " (inside a list item it is " · "), a limit first ("of 931 GB"), each whole or absent,
  each once per card.
- **From 260 wide the name stands left and the figure right**, at every height; under 260 all stands left in the order name,
  figure, context. A line under 50 high keeps left and right. From 560 wide the left column stays 276, so the figure never
  drifts from its name.

| Box | What stands there |
|---|---|
| under 30 wide, or under 60 wide and 40 high | the shortest figure, centred |
| under 60 wide, from 40 high | the tag over the figure, centred as one |
| under 50 high | one line, centred in the height: tag or name and figure; from 260 wide the context between them |
| 60 to 99 wide | tag, figure, up to five short lines of context; under 90 high a small picture stands instead of the context |
| 100 to 259 wide, under 88 high | the name; under it the figure and what context fits; the two lines centred in the height as one |
| 100 to 259 wide, from 88 high | name, figure, up to three lines of context, a bare picture or graph at the foot; the ladder from 160 high |
| from 260 wide, 50 to 129 high | the head of 60, under 88 high centred in the height as one; from 88 high at the top, the ladder under it |
| from 260 wide, from 130 high | the larger head, the ladder under it |

- **The ladder** adds the kind's picture, its partner facts as rows of 30, its causes, the one graph. Its own graph on a card
  under 200 high follows the picture and takes the rest. When all is said the rest stays empty.
- **Pictures are records** (`FactPictures.cs`): `FactRail`, `FactScale`, `FactSteps`, `FactTrack`, `FactCycle`, `FactTicks`,
  `FactProbes`. The card draws each small, 60 wide under the figure, and large, in one slot 34 high. A picture none of these is
  becomes a record of the card first.
- **One graph at most.** Its own history or forecast stands from 100 x 88. A graph of another reading (the load under a
  temperature) always has its label and stands from 200 high only, after rows and causes. What was measured is the accent; what
  is predicted is grey with one accent dot at now.
- **Levels come from one table**, `FactLevels`: every judging word, where it begins, its colour past the level, and why, for the
  whole app. A kind that is not in it says no such word and stands a fact there instead. The level is taken from the number as
  written, so word and figure agree; a word the figure holds already ("Fair 25") is not said again. Past a level the number, its
  word and its picture take the colour together, at every size; the unit, the name and a healthy state never do. A long official
  name has a short one beside it.
- **Reach** (`FactReach`) says the most a box may show. The view holds the feeds of that and lets go of the rest, never faster
  than before. The hours of a forecast are held with `FactReach.Context`, so the natural size can already say its reason.
- **Values are handed over as values**, and the card words them: `FactCard.Stale`, `FactFigure.Of` and `.Percent`,
  `FactLine.Of`, `FactSay.In`, `.Since`, `.Until`. Names, tags, notes and context are finished texts in every wording
  (`FactWords`). Write the tags first: without them a long name has nothing to give way to under 100 wide.
- **Styles**: one, Card. **Gauge** is offered by `driveUsed`, `driveFree` and `batteryHealth` only, because an arc shows a share
  of a whole that is full or empty. An index is steps, and its steps say more than an arc.
- **Test**: every full record goes through `FactPlans.Hold` (`tests/Shared`).

### 20.12 The shared frames

Kinds that answer the same sort of question share a frame. A frame is a pure rule and its drawing: the kind hands it words,
figures and rows and places nothing. It is no base and no style. Before writing a row of label and value, a table of forms, a
running line or an event's row, look here: where a part does not fit, the shared part grows first, in its own commit.

- **The cards' parts** (`Themia.Sdk/Cards`, CARDS [S-21000]..[S-21006]) stand under all the others. `CardForms` picks the form
  by the box; `TopLine` is the line of 60 every larger card keeps at its top; `FactRow` with `FactRowsView` is THE row of a
  fact, 30 high, name left and value right, whole or absent, with `Shorter` names; `RunningLine` is the thin line of a share or
  of time running out; `LevelSlider` has a thumb and is dragged, `ChartBar` has none and is read; `SeekBar` is the thick bar that is dragged.
  The power buttons and the mixer are built from them.
- **The level** (`LevelLayout`, `LevelBar`, [S-22840]): volume and brightness, the title bar's figure and one thick bar.
- **The picture's frame** (`PictureFrame`, [S-22843]): a picture that is a widget's whole content, framed under its title bar, else to the card's edges.
- **The press face** (`PressFace`, [S-21050]): the whole card is one button. A plan (`PressPlan`, laid by `PressLayout`)
  stands glyph, name, one fact and, on a larger card, rows of facts; the glyph is 16 at every size. The power buttons stand on it.
- **The toggle's face** (`ToggleFace`, [S-22800]..[S-22807]): the quick settings' four layouts (Button, Filled, Switch, Light bar), planned by
  `ToggleLayout`: glyph, name and one lamp in the accent while on.
- **The meters' frame** (`MeterFrame`, METERCARD [S-20950]..[S-20966]): the title bar from 100 x 90, a lead figure at Big 28
  with one line of what it means and its peak, then the graph, its legend, rows, the programs. A kind returns `MeterFacts` from
  its source's `Say`; one with a feed needs only `MeterCard`. Two directions are never added up (`MeterDirection`): two halves
  on the same step with the same rows. Natural 300 x 130, no styles. For `cpu`, `gpu`, `memory`, `disk`, `diskRead`,
  `diskWrite`, `network`, `networkDownload`, `networkUpload`, `ping`, `battery`, `drive`.
- **The answer frame** (`AnswerView`, ANSWER [S-21180]..[S-21189]): a question about time answered in one sentence ("Rain from 2
  PM"), with a figure at its right, facts in columns and one graph that ends in an axis with "Now". The title bar stands from
  160 x 130. A kind fills an `AnswerSheet`, a pure function of its data, with each form's wordings, longest first. For the
  weather, the rain, the air, the sun and the moon.
- **The timers' frame** (`TimeFrameView`, TIME [S-21510]..[S-21517]): a figure picked from its widest text, two facts beside or
  under it, a strip that shows the whole span 12 under them, the buttons in the title bar or at the row's end. A panel under the
  title bar from 200 x 130. What must be answered now takes the strip's place, in words. A kind fills `TimeShown`. For `alarm`,
  `countdown`, `stopwatch`, `pomodoro`, `focusSession`.
- **The schedule** (`Themia.Sdk/Schedule`, SCHEDULE [S-21860]..[S-21874]), for the calendars and the meetings. The **event row**
  (`EventRow`, drawn by `EventRowView`) says an event one way: the time column, the calendar's colour 2 wide, name, place,
  length, Join; the next one Strong with how long until it, never taller. The **day track** (`DayTrack`, drawn by
  `DayTrackView`) stands the events at their true place on a rail, over one span of hours for all days of a card (`DaySpan`),
  with now as a mark. Booked and free time, overlaps and every wording come from `BusyTime` and `ScheduleWords`.
