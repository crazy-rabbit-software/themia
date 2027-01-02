# The widget kit

What a widget is built from, and the rules its look follows. Read [PRINCIPLES.md](PRINCIPLES.md) first; this file adds to it and never
overrides it. What the parts do, rule by rule, is in [SPEC.md](../SPEC.md)'s files (`docs/spec/modules.md`,
`docs/spec/sizing.md`); where this guide and a rule there differ, the rule holds.

- **Parts**: 3 the kit at a glance, 4 modules, 5 and 6 a list widget's parts, 8 the scaffolder, 9 and 10 the checks.
- **Options and look**: 15 a widget's options, 16 tokens and blocks, 17 sizes, 18 ready-made groups, 19 view links,
  20 what stands inside a card.

A missing number is a section that was a plan and is done; the numbers of the others stay, since code points at them.

---

## 3. The kit at a glance

```
Themia.Sdk  (pure, tested; what modules may use)     Themia.Sdk.WinUI  (WinUI parts modules may use)
-----------------------------------------------      -------------------------------------------
KitItem, KitLead, KitBadge, KitTone, KitTime         ItemKit          items on the item base's ItemList
KitAction, KitActionKind  ---- KitMenu.Entries -->   KitMenu          -> ItemMenuEntry, KeyChord
KitKeys (one key map)                                KitStatus        busy ring, problem glyph
KitPlan = KitChecks.Plan(...) (a check list)         KitStatePanel    loading / empty / problem + link
KitScreen = KitScreens.Decide(...)                   KitBinding       source <-> ItemKit, Detach-safe
KitFreshness (the one stale rule)                    KitMenuLines     standard properties-menu lines
IKitConfig  (setup, interest, shown rows)            IWidgetModule, IWidgetView & co, Fluent, Glyphs
Module contracts, ids (WidgetId, ProviderId, ...)
                                                     Themia.App       (host)
                                                     ModuleRegistry   generated: every module compiled in

src/Widgets/Themia.Widget.<Name>/          config, KitSpec, view, settings rows, strings, SPEC.md, Tests/
```

A kit widget's own code is its project: its config, a `KitSpec` (which fields, which actions,
which sentences), a view of about a hundred lines that hands the spec and the source to a
`KitBinding`, and properties-menu lines made of `KitMenuLines`. What it shows comes from a host service
behind `IWidgetHost` (mail, tasks, feeds, quotes), never from a request of its own.

## 4. Modules: widgets and providers as projects

### 4.1 The rule

A new provider is a new project; a widget is a project that implements a module contract. Adding
a sign-in provider (`src/Providers/Themia.Provider.<Name>/`) or `src/Widgets/Themia.Widget.<Name>/` (the folder, its
csproj and its code, written by the scaffolder, section 8) is the whole change: no file outside
the folder is edited, not in the app, not in Core, not in the SDK, not `SPEC.md`, not a locale file,
not `Glyphs`. When a module needs something the SDK does not offer (a UI part, a
host service), that is an SDK change first, in its own commit with tests; the module then uses it. Section 4.12 lists, honestly, what is left
outside the folder.

### 4.2 Assemblies and dependencies

```
 build time only:   Themia.Localization.Generator        Themia.Modules.Generator
                    (Locales/*.json -> <Name>Str)        ([assembly: ThemiaWidget/Provider] -> ModuleRegistry)

                  +------------------------------------------------------------------+
                  | Themia.Sdk  (net10.0, pure, AOT/trim-compatible)                  |
                  |  module contracts, ids, WidgetConfig base, IStyled, setup/liveness/|
                  |  interest contracts, Kit core (5.1-5.6),                           |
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
                      ^                         accounts and sync,
                      |                         generated ModuleRegistry
                      +-- glob ProjectReference -----+
```

- **`Themia.Sdk`** references nothing of ours. It is the surface a module may use: the module contracts and ids (4.3,
  4.5), `WidgetConfig` and the config contracts (`IStyled`, `IShownSettings<T>`, `IKitConfig`, `ISetupRule`,
  `IInterests`), the Kit core of sections 5.1..5.6 and the shared pure rules
  modules call today from Core (`Strings`/`Locale`/`LocaleFormat`, `Log`, `WidgetArea`, `LayoutMath`, `ListKeys`,
  `TypeAhead`, `FetchState`, `LaunchTargets`, ...).
- **`Themia.Core`** becomes host-only: `AppState`, the atomic store and load validation, the shell
  and view rules, the account and offline stores, the sync host's rules. It references the SDK.
  **Modules never reference Core**, so a module cannot reach a host internal; a conformance test
  reads every module csproj.
- **`Themia.Sdk.WinUI`** holds the view contracts (`IWidgetView`, `IWidgetSurface`, `IWidgetSizeAware`, `IWidgetKeys`,
  `IWidgetContextActions`, `IWidgetAligned`, `IWidgetPreviewState`), `IWidgetModule`, `IWidgetHost`, `Ticker`, and the
  UI parts every widget uses (`Fluent`, `Glyphs`, `ItemFill`, `ItemMenu`, `ScrollFade`, the `Kit*` parts of section 6).
- **Providers** reference the SDK only: a provider has no UI, so it builds and tests
  as plain `net10.0`.
- **Widgets** reference the SDK and `Themia.Sdk.WinUI`. A widget never references another widget.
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
    WidgetTraits Traits,                       // HasItems, OneReadout, StartsTransparent, NeverJoins, Experimental, FileIcons (flags)
    Func<WidgetConfig, IReadOnlyList<ColourSlot>> Colours, // the colours the user can change for this widget alone ([S-24915])
    StringTable Strings);                      // its own table: completeness tests, settings search

public interface IProviderModule
{
    ProviderId Id { get; }
    LocalText Label { get; }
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
anything), `Accounts` (a read-only view of signed-in accounts and `ShowAccounts`), `Notices`, `Clipboard`, `PlaceSearch`, `Links` and the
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
- **No enum of kinds.** What the host needs of a kind is its descriptor's data, and the config's discriminator *is* the
  kind. Host code never names a particular widget; a source scan of Core and the app for widget id literals has an
  allow list that ends empty.
- **An unknown id on load** (a settings file exported from a build with a module this one lacks, a
  hand edit) is **dropped** with a logged notice (Q15, decided): the widget leaves its view, the
  rest of the document loads, the log names the id and the view, and the next save no longer holds
  it. No placeholder card, no raw JSON kept. This is a deliberate exception to `PRINCIPLES.md`'s "never
  delete user data on a recoverable error": a widget whose code is not in this build is not a
  recoverable error (nothing this build can do brings it back), so it is treated like any other
  closed-set value the build does not know. `SPEC.md` states it in the store's section when the
  behaviour lands (M2: [S-6908], done). A known id with a broken config is repaired by its module to the default
  and logged, as today. The spike confirmed what has to change for that: System.Text.Json rejects
  an unknown discriminator for the whole document ("Read unrecognized type discriminator id
  'nope'"), so the store reads `widgets[]` element by element.
- **Providers.** An account's provider is a `ProviderId`, its features a set of `FeatureId`: the host's own features
  (`mail`, `calendar`, `contacts`, `tasks`) are SDK constants. The cadences are the providers' `CadenceRow`s (plus the
  host's own rows for weather, markets and feeds), and `AppPreferences.Refresh` a map keyed by `CadenceId`, repaired to
  the row's default when an entry is missing. The Accounts page lists the providers that have sign-in members. Build-time
  secrets are looked up by the provider's `BuildSecret` key in `THEMIA_CLIENT_SECRETS`.
- **The account providers** (Microsoft, Google and the others) are declared in `Core/Accounts/HostProviders.cs`. Their mail, calendar, contacts and tasks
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

The `[JsonDerivedType]` list on `WidgetConfig` and the configs in `AppStateJsonContext` go; every config, built-in ones
included, joins the union this way (one path). Resolver combination, contract modifiers and `JsonDerivedType(Type,
string)` are AOT-safe: the spike's AOT publish had no IL warnings, and the AOT executable round-tripped a built-in
`ClockConfig` and a module's config through these options. One trap the spike hit: a module config's `Kind` override
without `[JsonIgnore]` fails at run time ("contains property 'kind' that conflicts with an existing metadata property
name"); the SDK base class seals the id property as ignored so no module can repeat it. Whatever else a module persists
(a provider's replica in its service shelf, a module store) goes through the module's own context; the host serialises
a module type only through the combined options.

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
- **XAML in a module** works too: a `UserControl` compiled in a module library landed as an `.xbf` of its own, the
  existing `PublishCompiledXaml` glob copied it, and it drew in Debug and from the AOT executable. The MSIX package
  builds with a module library in it (M3: `package.ps1` puts a module's `.pri` (then Year progress's, since removed)
  beside `resources.pri`, as it does the toolkit's); installing it and a XAML module in it are a manual pass. Clock can
  move as it is.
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

Every module carries `SPEC.md` in its folder: its section, its own tag block (`[S-7100]..[S-7199]`,
and so on), its owning files, its tests and what needs a manual pass. The root
`SPEC.md` keeps the host's sections and says once that module sections live in
`src/Widgets/*/SPEC.md` and `src/Providers/*/SPEC.md`. A test fails on a tag used twice across all
SPEC files and on a module without a `SPEC.md`. The scaffolder picks the next free hundred across
all files.

### 4.12 What "no change to main code" means

Adding a widget or a provider is creating its folder; the build, the registry, the JSON union,
the catalogue, the add menu, search, settings, ⚙ › Accounts, the cadence rows, the strings,
the tests and the SPEC index all pick it up. What is left outside the folder, and why:

1. **`Themia.slnx`** does not glob. Build, test and publish do not read it; the scaffolder adds one
   line so the project shows in an IDE.
2. **A Windows capability** a module needs that `Package.appxmanifest` lacks (the app is
   full trust) is a host change, reviewed as such.
3. **`THIRD-PARTY-NOTICES.md`** when a module bundles third-party files: the module keeps a
   `NOTICES.md` and the notices test collects the fragments (the root file is generated from them
   in the commit that adds this test).
4. **A build secret** (an entry in `THEMIA_CLIENT_SECRETS`) is build environment, not source.
5. **SDK gaps** by design: a new UI part or host service is an SDK change first.

### 4.13 What stays host code

The shell (surfaces, cards, edit mode, the properties panel, the edit bar's menus, the picker),
the account and offline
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

/// An instant, or a day without a time (a task's due date, an all-day event).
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
language's digits). Markup in titles is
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
}

public sealed record KitAction(
    KitActionKind Kind,
    Str Label,                       // "Open", "Copy address"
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
| Refresh | of every widget shown ([S-23824]), never an item's: in the bar of every menu of the widget, put there by `ItemMenu` ([S-23693]) | yes | none | none |

Menus never change how a widget looks ([S-1746]): there is no `KitActionKind` for a view, sort,
column or "show" switch, so a spec cannot express one. The Menu key and Shift+F10 open the
focused row's menu at the row ([S-1748]); a right-click opens it at the pointer.

Web actions ("open to do X") are how write scope stays out of Themia: the item offers an `OpenTo` line.
The label says where the click goes. The target goes through `ShellLauncher` like every other open,
and only to an https address. App deep links (a scheme of the service's own)
are not offered: a custom scheme opens whatever registered it, and the web page reaches the same
place.

### 5.3 One key map

`KitKeys.Decide(WidgetKey key, int index, int count) -> KitKeyResult` is the one list key map, built on
`ListKeys.Decide` (which already names the commands) with `ItemCursor`'s Left/Right for columns. The two disagree on Up
with no cursor (first or last item); the kit keeps `ListKeys`' answer (the first item), which six widgets already use,
and RSS's keyboard change is a tagged SPEC line of its own when RSS migrates (no pixel changes). Up/Down (and
Left/Right across columns), PgUp/PgDn, Home/End move; Enter runs the primary action; Space a `Toggle`; F2 `Rename`;
Delete `Delete`; Ctrl+C the first copy; Menu opens the menu; Escape drops the cursor ([S-813]). With `Overflow = Page`,
Left/Right and PgUp/PgDn page instead ([S-3624]). Optional type-ahead goes through the existing `TypeAhead`.

### 5.4 The plan

A list on the item base is laid by `ItemLayout` ([S-16940]..[S-16945]) in the density and arrangement its config states
(`IListLayout`). A check list states its rows (`IKitRows`, section 17.3) and is planned by `KitChecks.Plan(area, spec, choices)`: one
`KitPlan` (its columns, lines, subtitle, time, add row), the same at every size of the list's range. Concise first ([S-666]): no field
adds a control, a detail pane, a counts footer or another widget's job.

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

One decision for every kit widget, so "no account at all" (the card's Set up, [S-1861]), "account gone", "sign in
again", loading, offline, rate limited (with the time it will ask again) and empty each have exactly one look and one
sentence. Views never see an `AccountError`, an HTTP status or a GraphQL error code.

**The one failure vocabulary.** `FetchStatus` tells apart `SignInRequired` (401 after the one renewal, a revoked
grant), `Forbidden` (403 that is not a throttle, a missing scope) and `NotFound` (404: gone; not retried on the normal
cadence, held like a refusal). `AccountException.ToFetchStatus` maps to them and `FetchState.Message` has one sentence
each, so nothing downstream knows which service it was. `KitAccountState` is derived from the status (`SignInRequired` and
`Forbidden` name the account; `Gone` comes from the account list, not a reply).

**The one stale rule** (`KitFreshness`): while a stored copy is on screen and the last attempt for some owner failed,
the header shows the problem glyph, and its tooltip has one line per owner and problem, folded as [S-2664] folds them:
`"Work: No network · updated Mon 10:42"`. The card menu's Refresh line says the age ("Refresh · updated 4 min ago", as
Mail does). The age itself is never drawn in the header in the caution colour any more. This is a behaviour change for
Mail, Tasks, RSS, Weather and Stocks.

### 5.6 The config contract

```csharp
/// A widget built on the kit. Implemented by its config, discovered by the shared rules,
/// so a new kit widget adds no line to WidgetSetup, SyncInterests or the settings dispatch.
public interface IKitConfig
{
    /// What it reads: the feature it needs (null for a web source without accounts).
    FeatureId? Needs { get; }

    /// False while it has nothing to read (no feed, no list): the card's Set up ([S-1860]).
    bool Configured { get; }

    /// The chosen accounts; empty is "every account offering Needs" ([S-549]).
    IReadOnlyList<string> AccountIds { get; }

    /// What the background sync keeps fresh for it ([S-2608]); null when not configured.
    KitInterest? Interest(RefreshPreferences refresh);

    /// The fields the user may turn on or off (IShownSettings<KitShow> drives the page's rows).
    KitShow Shows { get; }
}
```

`WidgetSetup.Needed` gains one arm (`IKitConfig kit => !kit.Configured || (kit.Needs is { } need && Lacks(signedIn,
need))`), and `SyncInterests.From` one loop over `IKitConfig` configs that collects what they want; neither grows per
kind again (and with section 4, neither names a kind at all: non-kit widgets answer through `ISetupRule` and
`IInterests` on their configs). Styles stay `IStyled` exactly as [S-6000]..[S-6010] say; a kit style is a different
`KitSpec` (row looks, columns), never a second setting.

## 6. WinUI parts

The UI parts are in `src/Themia.Sdk.WinUI/Kit/`, so widget projects use them.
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
- Focus: one model (the cursor is the item id, so it survives a refresh, a resize and a language change). In a check list a click
  focuses and a double-click or Enter runs the primary action ([S-1288]); in every other list the click runs it ([S-7075]). The card's [S-1751] guard makes it
  inert in edit mode; `KitList` adds no check of its own.
- Menus: `ItemMenu.Attach(row, () => KitMenu.Entries(item, spec.Actions(item)))`, so every row's
  menu is read fresh on each right-tap; the Menu key goes through `ItemMenu.Open`.
- Keys: implements the body of `IWidgetKeys.HandleKey`/`HandleText` through `KitKeys`; the view
  forwards to it (one line each).
- Rows: the item base's ([S-16958]); a row has no controls of its own but an item's one action.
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

The list's own rows kept as placeholders from the top of the content (`EmptyRows`, at the list's pitch, as many as the
card reaches), the state inside the first (2026-12-10, WR-41: "Inside first item"; [S-16959]; no Status block row of
its own in a list): the widget's glyph in its lead (in the caution role for a problem: `Show(..., problem: true)`, or a
`KitScreen` of a problem kind), "--" its name, one sentence its detail line (several sources' failures in one,
`KitScreen.Details` in its tooltip) and at its end one button, where an item's action stands: Accounts when
`OffersAccounts`, else the grant page, else the widget's own action; else "--". A kit list on the item base
([S-16958]) draws the same state in its own first item (`ItemKit.ShowState`, `Stated(KitScreen)`). A face
that is no list (the calendar's month) says the state worked out here as the message in its place
(`MessageView.Show(ItemListState)`). The Set up state is not here: the card owns it, with the config's
`ISetupRule.SetupSentence` ([S-1862]), the panel's plain rows under it (`ShowFace`).

### 6.4 `KitBinding` and the view

The reference is `src/Widgets/Themia.Widget.Rss`: `RssModule` (the descriptor and the menu lines), `RssSpec` (its `KitSpec`,
the mapping to `KitItem`s and the actions) and `RssView`, which makes one `KitBinding`, puts its `List` in the head's frame,
its `State` in the frame's message and its `Status` last (`Status.Place(this)`), and forwards `Attach`, `ApplyConfig`,
`ApplySize`, `HandleKey`, `ContextActions` and `Detach` to it.

`KitBinding` subscribes to the source in `Attach`, unsubscribes in `Detach`, re-renders on
`Strings.Changed` and on its source's `Updated` for its own keys only, asks the shared ticker for
a one-minute tick only while the list shows ages, shows the sources' state on `KitStatus`
([S-12481]), and builds the card actions (Refresh with its age, plus any spec card actions such as Mail's Write email, [S-1758]).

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

### 6.7 Preview states

A kit view's states are in its `Preview/` folder (section 6.8): `items`, `many` (more than fit), `loading`, `empty`, `stale`
(items with an offline problem), `signin`, `ratelimited`, `problem`, `hovered`, `focused`, those that apply to its source.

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

## 8. The scaffolder

`scripts/new-module.ps1 (-Widget <Name> [-Provider <Service>] [-Shape List|Stat|Custom] [-Glyph <name>] [-Shelf
<AddShelf>] | -Provider <Service>)`. PowerShell, idempotent (refuses to run when the folder or the id exists), and it
writes **only inside the new folder**, plus one line in `Themia.slnx` for IDEs (section 4.12). There are no anchors to
edit in shared files: every registration point is a member of the module.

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
| `Preview/` | render-only preview states when the widget is not a kit list, Debug only |
| `Tests/<Name>Tests.cs` | one failing test per skeleton tag |
| `SPEC.md` | the section skeleton, the next free tag block, "Needs a manual pass" |

A provider module: `Themia.Provider.<Service>.csproj`, `<Service>Provider.cs` (module entry), `Tests/`,
`Localization/Locales/en.json` and `SPEC.md`.

## 9. Conformance checks

Two homes: checks over **source** (scans) in `tests/Themia.Core.Tests/KitConformanceTests.cs`, and checks over the
**registry** (every compiled-in module, section 4.9) in `tests/Themia.Modules.Tests/ModuleConformanceTests.cs`. The
scans share one `RepoFiles` helper that replaces the seven copies of `FindRoot()` (a refactor commit of its own).
Comments are not code (lines starting `//` are skipped, as `ItemKindsHostTests` does). Each check starts with an
explicit allow list of today's offenders, named with the reason, and the list only shrinks.

| Check | Rule | Offenders today |
|---|---|---|
| Menus | no `new MenuFlyout`, `MenuFlyoutItem` or `CommandBarFlyout` under `App/Widgets/` except `ItemMenu.cs` ([S-1740]) | none in Widgets; Shell drop-downs (`EditBar`, `ViewBar`) are not context menus and are out of scope |
| One launcher | no `Process.Start`/`UseShellExecute` outside `Services/ShellLauncher.cs` | `RssView.cs`; allowed with reasons: `DataPurge`, `Files/GitStatus`, `Files/ShellFileOps` |
| Colours | under `App/Widgets/`, a `Colors.X` or `Color.FromArgb` only as the fallback argument of `ThemeBrush.Of(...)`; none at all in `Widgets/Kit/` | to be listed when the test is written (Contacts' initials palette, chart washes) |
| Type | no `FontSize =` literal and no `new FontFamily(` in views; sizes come from `FluentType`/`Fluent.Apply` | `HabitTrackerView.Rows.cs` |
| Text | no user-visible string literal (`Text = "`, `Content = "`, `PlaceholderText = "`, a literal tooltip) in `App/Widgets/` and `App/Shell/Config/` | example URLs in placeholders (allowed by pattern: a literal that parses as an https URL) |
| Kit views stay thin | a view whose config implements `IKitConfig` may not mention `ScrollViewer`, `ItemMenu`, `ProgressRing`, `Fluent.EmptyState`, `ItemCursor`, `ListKeys` or `Process` | none (no kit widget yet) |
| Kit actions | no `ItemMenuEntry` constructed in a kit view; every `KitActionKind` and `KitIcon` member has its mapping in `KitMenu`/`KitIcons` | |
| Registration | over the registry: every module has a label and description in English, a glyph, an add-menu shelf that exists, a default config of its `ConfigType` that round-trips through the state options with its id as discriminator, and its declared providers registered; the generator already rejects bad, duplicate and mismatched ids at build time (THEMIAMOD001..004) | none |
| SPEC per module | every module folder has a `SPEC.md`; no tag is used twice across all SPEC files; every non-retired tag of a module's section has a test named `S<tag>_…` or is listed under "Needs a manual pass" | modules only; the root SPEC's host sections keep today's rules |
| Strings | per string table (the host's `Str` and every module's): every key in all 40 languages or `$englishOnly`, placeholders and plurals match ([S-1105], [S-1106], [S-1112]); a kit widget's table holds every key its spec uses | |
| Generic kit | the kit's shared code names no service, header or error code | none |
| Module boundaries | every module csproj references only `Themia.Sdk`, `Themia.Sdk.WinUI` and provider projects (never Core, the app or another widget); module JSON contexts use the host's options; no Core or app file names a widget id (allow list ends empty) | none |

Behaviour the checks cannot see stays in the render checklist and the manual pass.

## 10. Render checklist and review rubric

For every kit widget, before calling it done (outputs outside `artifacts/`, e.g.
`TestResults/render/<kind>/`):

- `--render widget <id> <out.png>` (its min, natural and max on one page) × `--theme light` and `dark` × `--lang en`,
  `de` (longest words), `ar` (right to left, own digits), `ja` (no spaces to wrap at).
- The same at `--state` `items`, `many`, `loading`, `empty`, `stale`, `signin`, `ratelimited`, `hovered`, `focused`.
- Each style (`--style`) when the kind has styles; `--header left` and `--header hidden` once.
- `--render editbar` with the widget selected and its submenus open, in both themes and in `de`.
- `--render menu` showing the item menu (a bar in every one, [S-23690]).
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

## 15. A widget's options: the selection's page

User decision 2026-10-19: a widget's options live on the selection in edit mode, never on a settings page: there are no
widget pages ([S-6536]). The desktop icon (an own icon's lines, `src/Widgets/Themia.Widget.DesktopItem/OwnIconMenu.cs`)
and Clock (`src/Widgets/Themia.Widget.Clock/ClockMenu.cs`) are the references.

Since 2026-11-12 (SPEC "EDITBAR-PAGES", [S-2300]..[S-2343]) the selection is an entry on the edit bar,
Karpo's command bar, and its options its **page**: a flyout hung from that entry, drawn as Windows'
settings cards by the one page view (`src/Themia.App/Shell/Pages/`) that draws the app's own pages
(General, Accounts, Display, Views, Appearance). The page is a header card (the kind's tile, the name,
Cut / Copy / Remove), then three tabs ([S-19920]): **Content** (What it shows: the widget's `Lines`), **Layout**, second, where there is anything on it
([S-2378]..[S-2380], [S-25136]), and **Appearance** (the card's
own look: **Background**, Card or Transparent, first, then what that leaves something to do, [S-25135]). The Layout tab, from its top: a list config (`IListLayout`) with two kinds of list or more has the dropdown
**List type** (`SelectionPage.ListType`, [S-19926]); any other kind with looks to choose (an `IStyled` config with two styles
or more) has every look pictured as this widget's own card in it, the held
one marked, a click picks it; then the widget's `StyleLines` (a list's from `ListLayoutLines.Add`, [S-19927], its own layout
lines after them). The host draws List type, the pictures and
Background from the config alone: a module adds no style line. A row is 48 tall (60 with a caption); a
card opens one level inside it (a choice, a colour, a lookup, a group of lines), never a third; a line
of text asked opens in place in its own card, never a page of its own ([S-2351]); an "are you sure?" is Windows' dialog ([S-3727]). A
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
| a day, a time of day, both | `menu.Date(glyph, text, day, set)`, `menu.Time(…)`, `menu.Moment(…)` | a box typed into, with a button that opens the calendar (days, months, years) and the clock dial in the row's card ([S-20124], [S-23310], [S-23312]) |
| a part of the day, from one time to another | `menu.Span(start, end, read, from, to, restore, step)` | two such rows, one an end; an end may take the other along ([S-24011]); the calendar's week is the reference. Times and dates are never a list ([S-24010]) |
| a free length of time | `menu.Duration(glyph, text, value, min, max, step, DurationUnit.Minutes, set)` | the number box with its unit ([S-20125]) |
| a path, an address | `menu.Path(glyph, text, current, set, placeholder?, refuse?, browse?)` | the text box with its check and a Browse button ([S-20126]) |
| number without a natural range (a port, shares) | `menu.Number(glyph, text, value, min, max, step, format, set)` (any `INumber<T>`) | the page's number box, 240 × 32 with − and + inside, its value in its unit; a typed number held to the range and rounded to a step ([S-2370]), or to a finer `grain`; `read` its own reading of what is typed ([S-20466]) |
| number with a natural range (a volume, a size) | `menu.Slider(glyph, text, value, min, max, step, format, set)` (any `INumber<T>`) | a slider, its value in a box at the end; a typed value is read in the box's units and held to the range and step ([S-20123], [S-2309]) |
| colour `#RRGGBB` or empty | `menu.Colour(text, current, set, options?)` (`ColorChoiceOptions`: `DefaultLabel` null when a colour is required, `Presets` `ColorPresets.Surfaces` by default or `ColorPresets.Windows`, `AllowCustom`) | the one inline colour picker, as Appearance's Item text: swatches, the custom picker, the eyedropper; the head shows the swatch and its words |
| `FillChoice` | `menu.Fill(text, current, set, options?)` (`FillChoiceOptions`) | the same level as Appearance › More › Item background |
| text the widget holds (a title, an address) | `menu.Text(glyph, text, current, set, placeholder?, refuse?, allowEmpty:)` | its box at the line's end, typed in place ([S-2332]) |
| text asked once (Rename…, Add…, a path typed) | `WidgetMenuLines.Ask(glyph, text, new WidgetTextAsk(title, placeholder, accept, refuse, done, Initial:, AllowEmpty:), value?, disabled:)` | a section in its own card ([S-2351]): the row says what it holds and the expand chevron; opened, the field (selected), why it is refused under it, `accept`'s button greyed while refused; Enter gives it, Escape or a press elsewhere closes it; `refuse` is the trust boundary (validate as typed) |
| a place, a zone, anything searched | `WidgetMenuLines.Search(glyph, text, value, …)` with its placeholder, find, fixed lines and settle | an inline lookup: the box over at most eight answers and a status line, fixed rows under them ([S-2308]) |
| a folder | `menu.PickFolder(glyph, text, path, set)` | Windows' folder picker; the folder's name at the end |
| the accounts a widget reads | `AccountMenuLines.Block(…)` / `.Of(…)` / `OfficeMenuLines.CalendarAccounts` | All accounts, a switch each with its calendars or lists under it, Manage accounts (`menu.AccountsLine`: a link row to ⚙ › Accounts, [S-3745], [S-3749]) |
| something read asynchronously (an account's calendars, its lists) | a static `MenuLoads<T>` keyed per source, `Read(key, menu, read)` | what is held now ("Looking…" note until it comes); an answer that differs outdates the menu (`WidgetMenuLines.Outdated`) and the host builds it again ([S-3746]) |
| a list (feeds, symbols, hosts) | `menu.List(glyph, text, items, new MenuList<T>(name, emptySentence) { Rename, Extra, Add, AddLines, Max, Reorder, Glyph, IconFile })` | a level of items (each a level: Rename…, own lines, Remove greyed at `Min`), Add…; the item rows are dragged up and down to reorder, or Ctrl+Up / Down (`ItemMenuEntry.Order`, [S-3732], [S-3748]) |
| a destructive command | `menu.Confirm(glyph, text, question, confirmWords, action, danger: true, disabled:, detail:)` | its "are you sure?" first, in Windows' dialog ([S-3727]): the question, `detail`, the action and Cancel; danger rows in the critical colour |
| a change, a command | `menu.Command(glyph, text, change, disabled:)` or a plain `new ItemMenuEntry(glyph, text, action)` | runs on a click (a plain command does not save) |
| words only | `WidgetMenuLines.Note(text)` | greyed, never clickable (what a list holds; never a data source: `WidgetDescriptor.Sources`, [S-23849]) |
| where setup happens | `WidgetMenuLines.SetsUp(line)` around the line that sets what the widget waits for (`ISetupRule`) | the card's Set up button opens the menu at it, as a click would ([S-1862]); one per widget |
| a group | `WidgetMenuLines.Submenu(glyph, text, lines)`, `ItemMenuEntry.Separator` | an expander card (its lines inside it); a separator ends a card |
| the accounts it reads (add or manage one) | `menu.AccountsLine(glyph, text)` | a link row: its icon and words, "open in new window" after it, no chevron; a pick closes the menu and opens ⚙ › Accounts ([S-3749]); it changes and saves nothing. A setting the widget merely follows gets no line and no link ([S-3590]) |
| a time, a week's first day or a temperature it writes | `IShowsFormats.Formats` on the config ([S-24370]) | the host adds the format's line, marked "All widgets" ([S-24372]); the widget writes none. A test holds what it says against what its code reads ([S-24371]) |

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
  module SPEC; no reader for the old key, unless a release wrote it: then a line in `StateUpgrade` ([S-1050], [S-24055]).

## 16. One family: tokens, blocks and the guard

*Added 2026-10-29 (phase A of "make every widget look like it belongs to one family"; SPEC "The widget
family: tokens and blocks (FAMILY)", [S-6700]..[S-6732]).* A widget is drawn from a handful of sizes,
colours and parts. This section is what a module author uses; the reasons are in the SPEC lines.

### 16.1 The tokens (`Themia.Sdk.Kit`, pure; `Themia.Sdk.WinUI.Kit`, WinUI; each in a `Kit/Family/` folder)

| what | token | values |
|---|---|---|
| type | `FamilyType.Caption`, `Body`, `BodyStrong`, `Title`; `Big28`/`Big40` (`Big`: a data widget's number, 40 only once expanded both ways); `Hero68`/`Hero96`/`Hero136`/`Hero192` (`Hero`, one-readout widgets only) | 12/16, 14/20, 14/20 600, 20/28 600; 28/36, 40/52 600; 68/92, 96/128, 136/180, 192/252 600 |
| the user's text size | `FamilyType.TextScale` (every step is its base times this) | 0.5 to 2 |
| a value's unit, its line under | `FamilyType.Unit(step)`, `FamilyType.Under(step)` | 28→14 / Caption, 40→20 / Body, 68→28 / Body, 96 and 136→40 / Title, 192→68 / Title |
| space | `FamilySpace.S1`, `S2`, `S3`, `S4`, `S6`; `Inset`, `HeaderLine`, `HeaderGap`, `ContentTop`, `GlyphGap`, `ColumnGap`, `TextEdge` | 4, 8, 12, 16, 24; 12, 20, 4, 12 (the inset), 8, 12, 36 |
| shapes | `FamilyShape.Row1`/`Row2`/`Row3` (`RowHeight(lines)`), `Icon`/`IconLarge`/`IconHuge`, `Radius`, `Round(w, h)`, `Stroke`, `Track`, `Hairline`, `Wash`, `Button`, `ButtonPadding`, `IconButton` | 28/40/56, 16/32/48, 4, half the short side, 2, 4, 1, 0.16, 28, 12, 28 |
| colour | `ColourRole` (`ColourRoles.Key`): `TextPrimary`, `TextSecondary`, `TextTertiary`, `TextDisabled`, `Accent`, `TextOnAccent`, `TextOnAccentSecondary`, `Caution`, `Critical`, `Track`, `Solid`, `Subtle`, `SubtlePressed`, `Clear`, `Control`, `ControlStroke`, `ControlStrongStroke` | the theme's brushes |

In WinUI: `Family.Text(step, role, text)` (a one-line text, its line exact), `Family.Step(block, step)`,
`Family.Run(step, role, text)`, `Family.Glyph(glyph, size, role)`, `Family.Brush(role)`, `Family.Inset`/`SideInset`,
`Family.Radius`, `Family.Round(w, h)`, and `Family.Data(hex)`, the one way to draw a data colour (a calendar's, an
app's, a pen). The older `Fluent.Space1..4`, `Space6`, `ControlRadius`, `IconSize` are these same values; new code
names the family's. The shell's own sizes (the menus' rows, the picker's rows, the layout editor's buttons) are
`ShellMetrics`, never a widget's token ([S-2221]). The family's type is the only type: there is no second ramp
(`FluentType` is folded into `FamilyType`, [S-6748]).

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
| Row | `RowBlock(kind, lead)` | `Show(name, value, second, third)`, `Lines`, `Strong`, `LeadGlyph`/`Lead`, `Meter(bar, width)` (`double.NaN`: the meter takes the room between name and value), `Available`, `Focused`, `Interactive`, `Detach` | `RowRules.Roles(kind)`, `Fit(height, lines)`, `Cells`, `CellHeight` |
| Readout | none: a reading is the meters' card (`MeterFrame` over `MeterFacts`, 20.12) | | `ReadoutRules.Split` |
| Chart | `Chart`, `ChartBar` (`vertical`: a column) | `Show(size => ChartModel)` / `Show(to, from)`, `Role(role)` | `ChartRules`, `ChartPlot` |
| Message (a base, [S-18670]; was the Status block) | `MessageView` (`Themia.Sdk.WinUI.Bases.Message`) | `Show(ItemListState)` or `Show(kind, glyph, sentence, action, run)`, `Hide`; in place of the face, laid in the card's whole box | `MessageLayout.Lay` (stack, line, words, mark; `Shorter`: the sentence said shorter for a small card, [S-22523]), `MessageRules.Of` (the one data rule), `StatusRules.Look(kind)` |
| Tile | `PressFace` (a pressed card, 20.12) | `Show(layout, ink)` | `PressLayout`, `PressPlan` ([S-21050]) |
| Controls | `ControlsBlock` | `Main(label, run)` or `MainIcon(glyph, tooltip, run)` (a transport's Play), `Button(label, run)`, `Icon(glyph, tooltip, run)`, `Slider(min, max, value, changed)`, `Switch(on, name, changed)` (and `Set` to show a state read back); `Relabel`/`Reglyph` (Start → Pause); `ControlsBlock.TextButton`/`IconButton`/`RailSlider` alone (a control in a row's meter place) | `ControlsRules.Check` (one main action), `Shown` (the main action and the switch stay) |

Layout around them is the family's too: content from the card's inset (12, joined to another card or not, [S-12483]);
rows, the status and a band full width (they carry their own inset); everything else inside the 12 inset; Controls at
the bottom inset. A block is looked at in its widgets' renders (`--render widget`, `--tree` for the visual tree).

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

With no answer the view shows `OnlineParts`' fault as the message in place of the face: a problem with Retry where
asking again helps ([S-6734]); an answer kept through a failure stays on screen and the header's problem glyph
(`OnlineParts.Problems`) says so.

### 16.2c The Tile, for a one-readout widget (G4, 2026-10-29)

*2026-12-23, WR-171: superseded for every kind that is not a list; see section 20. The press
face (20.12) takes its place for the quick settings and the power buttons.*

A widget that is one glyph and its name (the quick toggles, the power buttons) keeps the whole slot as its hit target
(its background `Family.Brush(ColourRole.Clear)`) and takes the card's corners for its fill (`IWidgetCorners`). Its
module declares `WidgetTraits.OneReadout` ([S-6737]): the only widgets whose glyph or readout may climb the Hero steps
(`ReadoutRules.OneReadout`); the render walk reads the same trait.

### 16.2d Files, stores and special widgets (G6, 2026-10-29)

*2026-12-23, WR-171: the Readout as the face of the Recycle Bin and a drive is superseded; see section 20.*

A grid of items (a folder's Grid and Icons) stands desktop icon cells (`DesktopCell`, SPEC [S-19900]), each cell's
selection mark `SelectionChrome`'s, its look `SelectionLook`'s. A list or a table of files is the Row block (a table's
columns on `RowBlock.Cells`, the titles a Caption line at the text edge), the mark behind the row over its full width.
The one thing a person does to a thing (the Recycle Bin's Empty) is the Controls row's main action at the bottom inset.
A colour that is the data's (an app's in the screen-time widgets, a pen, the selection's marks from Windows' highlight,
the item palette's) goes through `Family.Data`/`HexBrush` and is drawn as a bar, a dot, a series or a wedge of the
family's stroke; a part not in focus is drawn at the wash, never at an opacity of its own. A picture, a stream or ink
is content: only the header, the Status row (a missing folder, a stream that dropped: one row at the top, Retry where
reading again helps) and the overlays over it (the Solid role, radius 4, 28 icon buttons) follow the family.
`UnavailableLook` is the disabled role ([S-1940]).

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

- **Source** (`FamilyGuardTests`, in the Modules tests): a number given for a type size, weight, spacing, thickness,
  radius, size, stroke or opacity; a second ramp or an old helper (`FluentType.*`, `HeroFit.*` but `Ems`,
  `Fluent.Space5`, `OverlayRadius`, `RowHeight`, `EmptyState`); a colour made from numbers outside `HexBrush` and
  `ShellColours`, a `Colors.*` that is not a fallback, a `#RRGGBB` string; a theme brush outside the roles; and in a
  module or a block, the shell's own tokens (16.4). Each fails: there is no list of exceptions any more (it held 505
  entries on 2026-10-29 and every phase shrank it; the shell sweep emptied it and it is gone).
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
| colours | `ShellRole` (`ShellRoles.Key`, drawn by `ShellBrush.Of`): `Flyout`, `FlyoutStroke`, `Raised`, `Layer`, `CardBase`, `CardFill`, `CardStroke`, `AccentText`, `AccentHover`, `AccentPressed`, `AccentDisabled`, `TextOnAccentDisabled`, `ControlHover`, `ControlStrokeHover`, `SwitchTrack`(`Disabled`), `SwitchRimDisabled`, `StrongFill` | the chrome's sheets, the card's own brushes, the accent's states, a drawn switch |
| fixed colours | `ShellColours`: `Shadow`, `None`, `WindowsAccent`, the motion palettes (`Phosphor`, `Space`, `Star`) | colours no role or data gives; with `HexBrush` (data, the user's design, `Wash`, `Ink`) the only places a colour is made from numbers |

The card's fault and waiting states and the Set up row are the Status block ([S-6714]); a notice's
severity is the accent, Caution or Critical (never `Gain`, which is a price's only, [S-20691]).

## 17. Sizing: every size, a few forms

Owner's order 2026-12-23 (docs/WIDGET-RULES.md WR-156, WR-157): every widget is resizable in every direction; "the
layout does not set the size now, the layout just gives a few different options of how a widget can look like, you may
add / remove details depending on size, but try to keep it to a minimum"; "design them in a way that they still show
useful information even when they are very very small. try to minimize empty spaces as well when they are big." SPEC
"Widget sizing (SIZE)", [S-20600]..[S-20606]. There is one path.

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

1. **List its forms in a pure class beside its layout** (`RowForms` is the model): an enum, and a function from the
   measured parts to a `FormNeed` or null (this item has nothing for that form). Three to five are enough: everything;
   without the second line; icon and value; the value; and a stacked variant where the box can be far from the natural
   shape. Drop in this order: what decorates (a bar beside a number, a second line), names, icons; the value goes last.
2. **Measure widths on the widest value the kind states** (WR-15), not the reading of the moment, so nothing jumps as it runs.
3. **At the natural size the first form must come out at scale 1.** State its height as `FamilySpace.Within(natural height)`.
4. **In the view**: fit in the measure pass, show the parts of the form, lay them in `card / scale` and draw them under
   a `ScaleTransform` (`ItemView.FitRow` and `ArrangeRow`). Never compare a width with a number, never pick a type step
   by size, never clip.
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
| Calendar month | a grid of the card: its cells fill it ([S-24640], WR-9) | none |
| Readout, single item, tile, gauge, clock | its form at its form's scale | shared evenly round it |
| Chart, picture | the box | none |

*2026-12-23, WR-171: the line of the readout, single item, tile, gauge and clock is superseded; see sections 20.2 (D2, D5) and 20.4.*

**A list**: on the kit, implement `IKitRows` on the config (`Rows`, how many a new card stands: the kind's
own number, get-only, never stored and never a line, SPEC [S-19929]; `Lines` 1 or 2, copied in `Clone`, held to range in
`Repair` where they are the user's) and `IListLayout` for its Layout tab, state
`Sizing = c => KitSizing.Sizing(choice, addFooter)` (its natural) where `choice` is the rows as
drawn (a one-line style has one line). The list then stands at every size; the rows keep their one size, the last one the card reaches cut by its foot; more items scroll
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

What a user points at in one widget is marked in the others, on every display (SPEC "View
links (VIEW-LINKS)", [S-3300]..[S-3311], [S-11900]..[S-11966], [S-24530]..[S-24557]; Karpo's channels, `docs/widgets.md` §9).
A kind takes part in four moves:

1. **Declare it.** The descriptor says what the kind publishes and follows:
   `Links = LinkUse.Of([LinkTopicId.HoveredFile], [LinkTopicId.HoveredFile])`. There is no per-widget
   opt-out. The kind's code must name exactly those topics (`LinkTopics.X`, the conformance test
   `S11906_`), so a shared part takes its topics as arguments (`ScreenTimeLinks`, `LinkLights`,
   `MeterSource.Instant`, `MeterSource.Drive`). SPEC's topic table is made from the declarations
   (`S11907_` prints the table it wants).
2. **Key it through `LinkKeys`.** An app is its lower-case executable stem, a person the address
   lower-cased else the name folded, a file its full path case-folded, a drive "C:", a device its twelve hex
   digits. Never a key of a kind's own: two kinds that show the same thing must publish the same value.
3. **Join the board.** Hold a `WidgetLinks`: `Follow(topic, handler)` once (it is told the value at once on
   every join), `Join(surface.Links)` in Attach (Bind runs first), `Leave()` in Detach,
   Edit mode, menus and the rest before others hear a hover are handled for you.
4. **Say what each part is, and let the look be drawn.** A part has ties (`LinkTie`): `It` for what it is, `Of` for what it belongs to
   (an event of its day, a mail of its sender). A card of now says no day. `LinkLights` registers the parts as they are drawn (`Row` where the hover fill is its own, `Mark` for a part with a face or a
   hover of its own, `Echo` for what is drawn beside it, `Point` for the keyboard cursor; `Clear` before a redraw) and repaints only fills and
   strengths. While another widget points at something here, the parts meant stay and the others step back a little; never a fill or a mark. A card that
   is one thing uses `CardLinks` (or `LinkCard`): it says what it is and shows nothing for another widget. A pick turns what a widget shows ([S-24696]);
   one that would only mark it does not follow it. A kit list registers its rows through the binding's `Decorate`/`Redrawing` hooks.
   A view that sets the opacity of a part itself does so through `LinkShade.Own`.

Never: scroll, page or resize for a hover (a selection may page); rebuild rows to mark one; a look, a delay or a fade of a kind's own.
A widget with days takes part in the day, or stands in `ViewLinksConformanceTests.NoDay` with its reason. A store scene can set links
(`"links": { "hoveredDate": "today+1", ... }`, [S-11909]) to picture the effect; `--check links` puts a pointer on real cards ([S-24557]).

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
  ([S-21211]), so that a very small card still says its figure; nothing is drawn under 9, and nothing between the steps above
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
- **Tests** walk every 10 from 20 to 800 both ways, in every style and state, and skip nothing: never less said, every
  size a step, whole DIPs, no part over another or past the card, left equal to right. `BoxWalk` (`tests/Shared`)
  is the shared walk.
- **Guards to run for a changed kind**: `WidgetStylesTests.S6001_`; `EveryKindTests` (its default config loads and writes
  back); `FamilyGuardTests.S6730_`; `ModuleConformanceTests.S6570_` (`HasItems` exactly when the view paints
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

**Over and under the list.** A block stands over it only where the answer is none of its items and not one line, which the title bar's end says (the forecast's sentence): the
bin's size (`HeadFrame.Block`). No graph stands under a list (WR-193): a list whose figures have a course
draws each item's own (`ItemStyle.ChartRows`, `ItemStyle.ChartColumns`, `Item.Course`, [S-22700]).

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

The agenda has one size: an event is its name over its time and place, its calendar's colour before them (20.12).

### 20.11 The one-fact card

Every kind of one reading (the facts of the CPU, the graphics card, memory, battery, drives, network, ping, weather, air, sun
and moon) gives one record, `FactCard` (SPEC METRICS, [S-21960]..[S-21979]). `FactMeter.Of` puts it on the meters' card (SPEC
[S-22611], [S-22958]): name, figure and one line, or under a title bar the one graph of the fact itself. A family writes no
layout, no drawing and no light of its own. No glyph before the name at any size: the first line names the fact and its
subject ("Free on System (C:)"). The forms by box, the type and the title bar are the meters' card's (SPEC [S-22602]).

- **The record holds what is read**: a field that neither the card nor the pointer's words say does not belong in it.
- **Three classes** (`FactClass`), each with its natural size (`FactSizes.Natural`). **Live**, a reading that moves: 300 x 60.
  **Moment**, fixed for the day (a time, a date, a single pollen): 300 x 30. **Constant**, what nobody waits to see change (a
  core count, a maker): 300 x 30, never a picture, graph or colour.
- **The one line** is the first there is of: the card's own (`Says`), the level's word, the note, the limit ("of 931 GB"), the
  first piece of the context. A word the figure holds already ("Fair 25") is not said again.
- **Pictures are records** (`FactPictures.cs`): `FactSteps`, `FactTrack` and `FactCycle` are the card's graph. A picture
  none of these is becomes a record first, and `FactMeter` says how it is drawn. A share of a whole is `FactCard.Share`, the gauge's.
- **One graph at most, of the fact itself**: its history (`FactHistory`) or its forecast (`FactCourse`). A record has no
  other reading's graph, no partner rows and no causes: no card draws them (WR-181).
- **Levels come from one table**, `FactLevels`: every judging word, where it begins, its colour past the level, and why, for the
  whole app. A kind that is not in it says no such word and stands a fact there instead. The level is taken from the number as
  written, so word and figure agree. A long official name has a short one beside it.
- **Reach** (`FactReach.Card`) says what a card asks its feeds for, the same at every size: its line and its own graph. The view
  holds those feeds and no others.
- **Values are handed over as values**, and the card words them: `FactCard.Stale`, `FactFigure.Of` and `.Percent`,
  `FactSay.In`, `.Until`. Names, tags, notes and context are finished texts in every wording
  (`FactWords`). Write the tags first: without them a long name has nothing to give way to on a narrow card.
- **Widest values** (`Held`, `FactHolds.With`): give a live figure and phrase the room of the widest it can get, so nothing
  moves while the value does.
- **Styles**: one, Card. **Gauge** (`FactSizes.Gauge`, 160 x 130) is offered by `driveUsed`, `driveFree` and `batteryHealth`
  only, because an arc shows a share of a whole that is full or empty.
- **Test**: every full record goes through `MeterWalk.Holds` or, with many states, `MeterWalk.Sweep` (`tests/Shared`).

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
  on the same step with the same rows. Natural 300 x 130 with a graph, 300 x 60 as a bar, 160 x 130 as a gauge ([S-24630], [S-24631]). For `cpu`, `gpu`, `memory`, `disk`, `diskRead`,
  `diskWrite`, `network`, `networkDownload`, `networkUpload`, `ping`, `battery`, `drive`.
- **The answer frame** (`AnswerView`, ANSWER [S-21180]..[S-21189]): the forecast's title bar, from 160 x 130, its body and the message in its place. Its
  axis (`AnswerAxis`) and its words are the forecast curve's too.
- **The timers' frame** (`TimeFrameView`, TIME [S-21510]..[S-21517]): the system widgets' card for what runs or is due. The title bar says the name
  and the time, one line with the buttons at its right says what that means, and one thick bar fills the rest: a share, sections or columns
  (`TimeBar`). What must be answered now fills the body as two large buttons. A kind fills `TimeShown`. For `alarm`, `countdown`,
  `stopwatch`, `pomodoro`, `focusSession`.
- **The schedule** (`Themia.Sdk/Schedule`, SCHEDULE [S-21860]..[S-21874]), for the calendars and the meetings. An **event of a list**
  (`EventEntryLayout`, drawn by `EventEntryView`; `Item.Event`) is the calendar's colour as a bar, its name and under it its time and
  place, 50 high in every card. The month's list keeps the **event row** (`EventRow`, `EventRowView`): the time column, the colour, name,
  place, length, Join. All days of a card share one span of hours (`DaySpan`). Booked and free time, overlaps and every wording come from `BusyTime` and `ScheduleWords`.
