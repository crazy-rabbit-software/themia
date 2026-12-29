# Themia (WinUI)

A Windows desktop-widget app by Lometics GmbH: transparent widgets that live on the desktop layer, with no main window and
no tray icon. It is **WinUI 3 / .NET 10, Native AOT** (Windows App SDK 1.8, self-contained). `main` is the one branch
(until 2026-12-29 this app was on `winui`). The original Tauri/SolidJS/Rust app, Themia 1, is the tag `themia-1`: read it with
`git show themia-1:<path>`, never check it out. Source-available under the
Elastic License 2.0 (`LICENSE`). Distributed through the Microsoft Store (MSIX) only; **people use it** (2.0.0 is out).

**Read what your change touches, not everything:**

| For | Read |
| --- | --- |
| What a part does, rule by rule (tags `[S-NN]`) | `SPEC.md` (the index), then the area's file in `docs/spec/`, or the module's own `SPEC.md` |
| How a part is meant to be built, by subject; where things are | `docs/CONVENTIONS.md` |
| A new widget or its parts, sizes, options, design | `docs/WIDGET-KIT.md`; the owner's rules, his words: `docs/WIDGET-RULES.md` |
| Drawing and checking the UI off-screen | `docs/RENDERS.md` |
| The Store package | `docs/STORE.md` |

## Build, test, publish

```powershell
dotnet build src/Themia.App/Themia.App.csproj -c Debug            # Debug builds include the render commands
python scripts/test.py                 # the test classes a change touches, each with why
python scripts/test.py --all           # every test
python scripts/test.py --spec 1480     # or --filter Clock
powershell -ExecutionPolicy Bypass -File scripts/new-module.ps1 -Kind widget -Name <Name> -Label "<English name>"
powershell -ExecutionPolicy Bypass -File scripts/publish.ps1      # Native AOT, unpackaged (-Run to start it; -GalleryEditor: the owner's copy, [S-24000])
powershell -ExecutionPolicy Bypass -File scripts/package.ps1      # unsigned Store .msixupload
```

- Several builds at once: give each its own `--artifacts-path <folder>` (`scripts/test.py --artifacts <folder>`).
- Never `dotnet test`: its test host needs a loopback socket and hangs on this PC. `scripts/test.py` runs the repo's own runner.
- Run `publish.ps1` after touching a csproj, XAML, interop or anything reflection-adjacent: a build that passes in Debug can
  still fail or misbehave only when published.
- Official builds read `THEMIA_CLIENT_SECRETS` at build time; it is never in source.

**Looking at the UI:** `Themia.exe --render <name> …` draws PNGs, `Themia.exe --check <name> …` says PASS or FAIL;
`--render list` prints every command with its usage. Most used: `--render widget <Kind> <out.png> [--sizes matrix] [--theme
dark] [--state name] [--style name]`. Look at the PNGs; that is how UI work is verified. `python scripts/pngdiff.py <before>
<after>` compares two sets; `python scripts/own-desktop.py` runs a check on a desktop nobody sees. Write PNGs outside
`artifacts/`, `bin/` and `obj/`, which agents cannot read.

**Never start `Themia.exe` without `--render` or `--check` as the first argument**: a bare start toggles the running copy's
edit mode. Do not drive the user's running windows, and do not touch `%APPDATA%\Themia 2` or `%LOCALAPPDATA%\Themia 2`.

## Layout

```
src/Themia.Sdk/          the widget SDK, pure: data, rules, sizing, texts; no assembly of ours
src/Themia.Core/         the host's logic, pure: state, storage, layout, settings, accounts, sync rules
src/Themia.Sdk.WinUI/    the widget SDK's UI: contracts (IWidgetModule, IWidgetHost), bases, the kit; never references Core
src/Themia.App/          the WinUI shell: Interop/ (Win32), Services/, Shell/ (surfaces, cards, pages, galleries); no widget of its own
src/Widgets/Themia.Widget.<Name>/   a widget: module, config, view, Samples/, Preview/ (Debug), Localization/, SPEC.md, Tests/
src/Themia.*.Generator/  build-time: locale JSON -> `Str`; [assembly: ThemiaWidget] -> the registry
tests/                   Themia.Core.Tests (Core and the SDK), Themia.Modules.Tests (every module)
docs/spec/               the behaviour, one file per area      scripts/   build, package, tests, checks
```

- One window per display: every widget on a screen shares one transparent surface that is the desktop itself.
- A widget module builds on `Themia.Sdk`, `Themia.Sdk.WinUI` and provider projects only. Something it needs from the host is
  an SDK change first, in its own commit. A view asks the host through its `IWidgetHost`, never a host class.
- Adding a widget is creating its folder with `scripts/new-module.ps1`: nothing in the app, Core or the SDK is edited. Small
  widgets that share their code are one project marked `[assembly: ThemiaWidgetFamily]`.
- Files moved into the SDKs keep their `Themia.Core.*` / `Themia.App.*` namespaces.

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
- **No backwards-compatibility code, but for what a release wrote.** A saved shape a released version wrote gets one
  upgrade step, tested against a frozen file that release wrote (`StateUpgrade`, 1.0.1; [S-1050], [S-24050]). A shape no
  release wrote changes in place: no migrations, legacy-key readers, "old shape" repairs or tests for loading it.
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

- Read the rule before changing the behaviour; new behaviour gets a tagged line in the right file. A rule that no longer holds
  is deleted and its number put in `docs/spec/RETIRED.md`; numbers are never used again.
- Mirror tags in test names: `S512_rejects_a_secret_without_its_envelope`.
- Separate refactor commits from behaviour changes. A refactor leaves tests green without editing them; a behaviour change
  edits the test first.
- Write-ups belong in the spec or a code comment. New `.md` files are only for docs a user or contributor reads.
- **No test for something that is gone** (a removed setting, name or menu line): delete the test with the thing. One test
  over all kinds in `Themia.Modules.Tests` instead of the same test in every module; a config's copy is held for every
  setting of every kind by `ConfigCloneTests`.

## Working conventions

One line each; the long form is in `docs/CONVENTIONS.md` under the same subject. Read it before changing that subject.

**Widgets**
- **Sizing, one path**: a kind states its natural size, the user makes it any other. What shows at a size is a short list of
  forms in pure SDK code with tests; never an `if (width < 120)` in a view, never a range or a kept shape.
- **Items keep their size**: a list shows as many as fit, the last cut; no count and no size setting for them.
- **No header, no context, no extra band**: a card draws its view alone. A title is the Header widget's or the head base's.
- **Design rules** (WIDGET-KIT 20): a single item has a layout of its own on the shared frames; type and icons stand on
  steps, a larger box adds facts. Lists and the error, set-up and empty states (the message base) are bases.
- **Concise first**: a setting adds more of the widget's own items or one close detail; never another widget's job.
- **One family**: the look comes from the tokens (`FamilyType`, `FamilySpace`, `FamilyShape`, `ColourRole`) and the blocks;
  never a literal colour, font size or margin.
- **List widgets are built on the kit** (Rss is the reference). What the kit lacks is a kit change first, in its own commit.
- **One-reading widgets** are single metrics (`MetricKind` data), a line of text a text kind, one icon an icon kind.
- **Styles** exist only where a kind shows its data differently (`IStyled`). **Samples** ship (`Samples/`), render-only states
  do not (`Preview/`).
- **An on/off control** goes through one `SwitchDriver`; one click is one change. **Outside data** names its source in the
  descriptor (`Sources`), never on the widget.
- **View links**: a kind declares what it publishes and follows; keys through `LinkKeys`, what a part is or belongs to as `LinkTie`s, the look through `LinkLights`/`LinkCard`.

**The shell**
- **No settings window.** The app's settings are the edit bar's pages; a widget's are the tabs of the selection's page (its
  module's `MenuLines`). One setting has one page; no second place and no link to it. No page for one input; "are you sure?" is
  Windows' own dialog.
- **One colour picker, one icon picker, one placement session, one menu structure** (`ShellMenus.ForCard`, `ItemMenu`,
  `ContextMenuLayout.Split`), one selection look for files (`ItemSelection`, `SelectionChrome`). Never a second one.
- **No groups**: widgets are selected and moved together; cards whose cells meet join.
- **The locked desktop**: outside edit mode only desktop icons move. `WidgetLock` is the one rule; never a setting.
- **Fences** are a region of the desktop's grid: their icons are the desktop's own. Never a second layout, drop rule or drag.
- **Keyboard**: the surface takes no keys outside edit mode; a widget that needs them implements `IWidgetKeys` or asks
  through `RequestTextInput`.

**Always**
- **Text** goes through the `Str` layer (`Str.X.Text()`); a new key goes into `en.json` and its `$englishOnly` list. Dates and
  numbers through `LocaleFormat`. Icons through `Glyphs`.
- **A change a user sees adds its line** to `CHANGELOG.md` under Unreleased, in plain words.
- **Out of scope by decision:** tray icon, always-on-top pin, pop-out windows, Lemon Squeezy, an updater of our own
  (the Store's updates go in through `StoreUpdates`, [S-24710]), telemetry.
- Match the surrounding style: `sealed partial` views, file-scoped namespaces, `///` comments that say why. No AI attribution
  lines in commits or PRs. Do not create branches unless told to.

## Definition of done

1. `dotnet build` (Debug) is green with warnings as errors, and the tests pass at the tier below.
2. New behaviour has a test; a fixed bug has a regression test.
3. UI work: rendered through `--render editbar`, `--render widget` (and the other render commands) and looked at. Widget layout is
   checked at its min, natural and max on the showcase views (`--render showcase-views`) on the live desktop: a manual pass, say so.
   **Any change to a widget, the kit, widget layout or the gap check ends with the widget audit** (the saved workflow
   `.claude/workflows/widget-audit.js`, linked in from the private `lometics/lometics-automation` by its `skills/link.mjs`; args `{repo, out, exe?, kinds?}`): every kind it audits × every owner rule in
   `docs/WIDGET-RULES.md` gets a verdict from a reviewer who did not build the change, failures are re-measured by a
   skeptic, and a critic lists exemptions the owner never granted. Not done until it returns `pass: true`; report its
   verdict, not "looked fine". The rules file is the owner's words only; a check script or SPEC entry that allows less is the bug.
4. **Check tiers** (owner, 2026-11-20: "you dont have to test everything everytime"; [S-14344]). The checks
   (`scripts/item-check.py`, `scripts/gap-check.py`, `scripts/size-check.py`, the audit; the stretch check went 2026-12-16 with the stretch:
   nothing is drawn on stretched cells, so WR-88 holds by construction, [S-19602]) share one cached render pass a build ([S-14341]: a second
   check on the same build draws nothing) and take `--changed [range]` (the default: the branch against main, uncommitted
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
