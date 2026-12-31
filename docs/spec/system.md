# System widgets

The data hub, the samplers and what the system widgets share. How the tags work: [SPEC.md](../../SPEC.md).

## System meters

- **[S-80]** CPU, memory, disk and battery read straight from Win32 (`GetSystemTimes`,
  `GlobalMemoryStatusEx`, `GetDiskFreeSpaceEx`, `GetSystemPowerStatus`), not from
  `PerformanceCounter`: that pulls in the whole perf-counter stack, is slow to its first value and is
  not trim-safe, none of which a widget sampling one number a second can justify.
- **[S-81]** CPU load is a **delta** between two samples of the system's cumulative timers, so the
  first tick has nothing to subtract and reports 0 rather than inventing a figure. `GetSystemTimes`
  already counts idle inside its kernel total, so busy is `(kernel + user) - idle`.
- **[S-82]** A meter that cannot be read says so (`--`, dimmed) rather than showing 0%. A machine
  with no battery reports 255 for the charge, which is "unknown", not "empty".
- **[S-82a]** "Not present on this machine" and "present but unreadable right now" are different
  states and look different: the first is the meter drawn in the disabled look at the middle
  ([S-1940], [S-1941]; it was an empty state until 2026-10-19), the second a dimmed `--`. A desktop
  with no battery is not a battery meter that failed. The reading carries a flag saying which;
  matching on the caption text, as a first attempt did, made a display decision depend on the exact
  wording of a string in another file.
- **[S-83]** *(Superseded by S-1120/S-1126: the cadence is a setting with per-kind defaults, and
  the battery draws its history.)* Cadence follows what the number actually does: CPU and memory once a second, disk and
  battery once a minute. Battery draws no history - at a one-minute cadence a flat line reads as a
  broken graph rather than a stable charge.
- **[S-84]** Byte sizes use **binary** units, because that is what Windows reports; a widget
  disagreeing with File Explorer about the size of the same drive reads as a bug. A percentage never
  rounds a non-zero load down to 0% nor an incomplete one up to 100%, because both read as "nothing
  is happening" when something is.

## Network and ping

- **[S-106]** Ping is sampled asynchronously and never blocked on from the tick. One probe is in
  flight at a time; a probe that overruns its interval delays the next reading rather than stacking
  up.
- **[S-107]** A late ping completion is discarded once its prober is closed ([S-2507]); a host change is another prober ([S-2508]).
  Changing the host cancels the in-flight probe, clears the sparkline and re-probes at once.
- **[S-108]** A timeout or an unreachable host is a displayed state, not an error: logged once per
  transition, never once per tick, and the reading's tooltip names the host so `--` says what failed
  ([S-1762]: the tile carries no caption).
- **[S-109]** The ping host is validated at **both** boundaries — the box it is typed in and the probe.
  An implausible value is never persisted (the properties menu's Host question refuses it as typed,
  `PingHostLine.Refuse`, 2026-10-19), and an empty box means the default host, named at the end of
  the Host line, never "probe nothing".
- **[S-111a]** A sparkline's x-axis is a fixed window of slots, not "spread whatever samples are held
  across the full width". The newest sample is pinned to the right edge and each older one steps left
  by exactly one slot, so the trace grows in from the right and reaches the left edge only when the
  window is full. Spreading them instead makes the graph rescale on every sample for the first
  minute of a widget's life, which reads as the data moving when only the buffer is filling. The
  original app carries the same note against the same bug.
- **[S-111b]** The y-axis is the full range, never the range actually observed. A meter rescaled to
  its own recent minimum and maximum turns a steady 47% into a dramatic zigzag of noise, which is the
  opposite of what a glanceable readout is for.

## System widgets: GPU, mixer and screen time

Ported from `widgets/system/{gpu,mixer,screentime}` on `main`. Owning files:
`Themia.Core/Widgets/{GpuRules,MixerRules,AppNames,ScreenTimeTracker,ScreenTimeRules}.cs`,
`Themia.Core/Storage/ScreenTimeStore.cs`,
`Themia.App/Services/{GpuSampler,CoreAudio,ProcessNames,AppIcons,ScreenTimeService}.cs`, each widget in its module
project. Tests mirror the tags (`S433_...`).

### GPU

- **[S-430]** The GPU tile reads like the other meters ([S-1762]): the load as the number, its history as the graph.
  The adapter is the header's label beside "GPU" ([S-2260]), without vendor and trademark noise (`GpuRules.ShortName`:
  "RTX 4060 Ti"); its whole name is the tooltip. Load reads `--` for the first sample: it is a rate and needs two
  readings.
- **[S-431]** Data comes from DXGI (which adapters exist: name, LUID) and the PDH GPU counters
  (`\GPU Engine(*)\Utilization Percentage`), all through `LibraryImport` and vtable calls, so
  AOT-clean. The original's registry enumeration is replaced: its numbered class subkeys include
  adapters that are gone and stop at the first gap, while DXGI hands over the LUID the counters are
  filed under. One sampler is shared by every GPU widget: opened by the first, closed by the last,
  sampled on the pool, single-flight, read by the hub once per due tick ([S-2501], [S-2507]).
- **[S-21385]** **A part of a whole is written in the whole's unit**, once (`Formatting.BytesOf`): "2.2 of 8 GB", "0.21 of 16 GB",
  one decimal under 10, two under 0.95 of the unit and none from 10, the whole without a decimal that says nothing; a part that is
  something never reads "0", and "0.0" only under 0.005. The words round the two are the widget's. Tests `FormattingTests.S21385_`.
- **[S-21400]** **The GPU and the ping card have one design, no styles** (owner, 2026-12-23: "you can leave out types / styles as
  you may"): Value, Gauge, Graph behind, Graph below and Gauge, graph behind are gone, the graph's type with them. A widget
  saved in one loads as the one design: its `style` and `chart` are unknown keys, dropped and logged ([S-1050]). Tests
  `OneDesignMetersTests.S21400_`.
- [S-432], [S-433], [S-436]: moved with the GPU widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Gpu/`).
- **[S-434]** A counter instance belongs to the adapter whose `luid_...` token it carries, found
  anywhere in the name (engine instances start with `pid_...`, which the original's "starts with"
  match missed). Load is the **busiest engine**: per-engine sums across processes, then the
  maximum, which is Task Manager's figure. The original summed the 3D engine only and read near zero
  during video decode or compute.
- **[S-435]** On NVIDIA cards the driver's management library (`nvml.dll`, loaded with
  `NativeLibrary`, called through function pointers) is asked for the load too, and it wins over the
  counters (a borderless full-screen game collapses the 3D counter). Matched to the DXGI adapter by
  name (the n-th of identical cards), never guessed among several. Held only while a GPU widget is
  shown ([S-437]); any failure leaves the counters' figure.
- **[S-437]** The NVIDIA library is opened only while a GPU widget is **on screen**: a watch holds the
  hub's GPU feed (a widget on a view a display shows, or a render; `HubSource.Held`), not merely the
  state's want ([S-2513] still samples a GPU widget in a hidden view, with the counters' figure). The
  sampler's next sample opens it (`GpuDriverDemand`, on the sample's single flight, so it is never
  opened or freed under a call): a widget coming on screen reads the driver's figure from that sample,
  a second at most after it appears, the counters' until then. The sample after the last one leaves
  the screen shuts it down and unloads it; so does the sampler closing. A library that would not
  open is tried again only on a later showing, not every second. It is loaded from the driver's own
  folder, which the graphics kernel names for the adapter (`D3DKMTQueryAdapterInfo`,
  `D3DDDI_QUERYREGISTRY_DRIVERSTOREPATH`, `GpuDriverLibrary`): System32's `nvml.dll` is, with a DCH
  driver, a loader that loads that copy and never lets go of it or itself, so freeing it after
  `nvmlShutdown` left about 16 of the 18 MB initialising costs. System32's loader and the old NVSMI
  folder remain the fallbacks (the loader then stays loaded, logged). Switch check over a state whose
  GPU widgets are only in hidden views ([S-1883], Debug AOT): 125 MB private at start, now 106 MB,
  and no `nvml.dll` loaded; with the GPU details view shown and emptied again, 147 MB, now 127 MB,
  and the module gone.

- **[S-6322]** **Engines**: a row per engine type ([S-6304]) in the order 3D, Copy, Video encode,
  Video decode, for the types the adapter's counters list (an engine at 0 % is still listed; other
  types, compute or a vendor's own, are not drawn). A type's load is its busiest engine, summed
  across processes as the adapter's load is ([S-434]); always the counters' figure (`nvml` gives one
  number only). Empty until the counters have a rate: the load alone. *(The engines' rows went with the GPU engines widget, [S-17471]: the counters' figures are read, no widget draws them.)*

Not ported: the widget's own `label` (the card's label is the instance's); video memory, the
driver's sensors and the processes ([S-1762]).

### Mixer

- **[S-440]** Per-app volume for the default output device (render, console role), through Core
  Audio's session API. **No polling**: one MTA worker thread owns every COM call, registers for the
  default device changing (`IMMNotificationClient`), sessions appearing
  (`IAudioSessionNotification`), each session's volume, state and disconnect
  (`IAudioSessionEvents`) and the master volume (`IAudioEndpointVolumeCallback`), and sleeps until
  one of them or a write wakes it; a wake reads once and publishes one snapshot. The four callback
  objects are immortal native vtables of `[UnmanagedCallersOnly]` methods that only set a flag and
  wake the worker; no exception escapes them. Started by the first mixer, stopped (everything
  unregistered and released) by the last.
- **[S-441]** A row's name: the executable's description (cleaned per [S-458]), then its file name,
  then the session's display name unless it is an unexpanded `@...` resource. Names are read from
  disk once per path; icons are extracted once per path off the UI thread (`AppIcons`), with a glyph
  fallback (bell for system sounds, a window for an app).
- **[S-442]** `GroupByApp` (default on) makes every session of one executable one row: the loudest
  level, muted only when all are, active when any is (no session count is drawn, [S-2771]). Off: one
  row per session, keyed by its instance identifier.
- **[S-443]** Rows are ordered by name, case-insensitively, system sounds last; never by activity, so
  a row never slides out from under a dragged slider. The mixer's list puts the apps that are heard first and keeps its rows still under a hand
  ([S-21023]).
- **[S-445]** `ShowSystemSounds` (default off) adds the system-sounds row; `OnlyActive` (default off)
  hides apps that hold a session but are silent, never system sounds.
- **[S-446]** Writes go through a newest-value-per-key queue drained by the worker when it is free:
  single-flight, no throttle interval. A dragged level is held on screen until a snapshot reports it
  or its row is gone. A write whose key matches nothing is a no-op; a session failing
  mid-enumeration is skipped; expired sessions are dropped.
- **[S-447]** A muted row's slider sits at 0 but the row keeps its level; dragging a muted row above zero unmutes it.
  The mute button toggles a row (all of a group's sessions); right-click offers Mute/Unmute and
  Reset to 100% (the kit's row menu, [S-7074]: Mute or Unmute, then Reset). Rows are rewritten in place
  (`IKitLook.Update`) so a snapshot never rebuilds the slider under the pointer.
- [S-448], [S-449]: moved with the Mixer widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Mixer/`).

Not ported: the poll `interval` setting (there is no poll).

### Screen time

Screen time is two widgets, `screenTime` and `screenTimeApps` ([S-3320]); the rules below hold for both, the ones that
went are marked.

- **[S-450]** The widget draws the app's one tracker ([S-458]) through `IWidgetHost.ScreenTime`; it
  has no timer of its own and redraws when the tracker says something changed.
- **[S-452]** Durations are the app's one wording ([S-22030], `ScreenTimeRules.Length`): `3h 24m`, `3h`, `12m`, and `0m` for none, a reading here. *(The ring, its wedges and "Other" as one of them went with
  the Donut, 2026-12-11.)*
- **[S-1989]** *(Superseded by [S-3307]/[S-3334]/[S-3344]/[S-3354]: the same keys in each of the three,
  Enter/Space select, and the cursor is the linked hover.)* Screen time keys: Up/Down, Page Up/Down, Home/End light one legend app the way
  hovering does (the rest dim, the headline names it); the Menu key opens its Hide menu (not on
  Other); Left / Right step the day as the header arrows do, Day period only and never past today;
  Escape lets the app go. Hiding is never a bare key: it has no undo.
- **[S-453]** A switch is counted for a real change of the app in front while recording; the first app of a session is a start, not a switch. *(An app's share and a window's average retired 2026-12-25, WR-210.)*
- **[S-454]** Day navigation (`ScreenTimeDayNav`): Left and Right step the day, a click on a day's bar shows it ([S-22652]), no title bar has buttons for it (WR-210); back to today is the card menu's
  "Back to today" while a past day is pinned. Today plus
  89 days back. A pinned date stays that date across midnight, and returning to
  today unpins. A window has no steps. Reading a day includes the
  interval still open, unless paused or older than a suspend leaves it; a range has one entry per
  calendar day, oldest first, gap days as zeros, clamped to retention. Executable paths are kept per
  app so past days have icons; at start, apps in the history with no path or name are filled from
  running processes.
- **[S-455]** *(The list moved out of the config into the shared preferences, [S-3322].)*
  Right-click "Hide from list" adds an app key to `Hidden`; hidden apps leave every
  view and the totals re-base. The page lists every app with its tick while it is shown ([S-3323]).
- **[S-456]** A window of Bars: one column per day on the one chart, scaled to the busiest day, its two ends labelled
  ([S-3331]; the stacks by app went 2026-12-11). *(The Calendar is retired with its style, [S-17410]:)* Calendar: seven columns, padded so the window ends on the
  last cell, each day a ring of its share of the busiest day (the Chart block's ring, [S-6717]; a dot
  under 16), today's weekday letter primary (the quartile shades and today's outline went: an opacity per
  level is not a token).
- **[S-458]** Tracking: `SetWinEventHook(EVENT_SYSTEM_FOREGROUND)` (out of context, skipping
  Themia's own process) names the app (the lower-case executable stem), and a 30 s sampling tick of
  the service's own timer accrues it (not the shared widget ticker, which may pause while widgets are
  hidden). Session lock (`WTSRegisterSessionNotification` on a message-only window) pauses until
  unlock; input idle of 5 minutes (`GetLastInputInfo`) pauses until input returns; Themia's own
  foreground closes the interval. An interval across midnight is split; a gap longer than two ticks
  (suspend, clock jump) is never credited. A switch counts only between different apps while
  accruing. Display names come from the version resource, off the hook's thread, cut at the first
  control character, with an entry-point tail (`WhatsApp.Root`) stripped and the product name
  preferred when the description is identifier-shaped. A loaded history is merged into the live one.
- **[S-459]** The history lives in `usage_stats.json` beside the state file, never in a widget's
  config, so it is never copied, pasted or exported. `{schemaVersion, days, names, paths?,
  switches?, hidden?}` ([S-3322]), the optional parts omitted when empty (bytes pinned by a characterization test). Saved
  atomically (unique temp file and rename), one writer, in order, at most once a minute while dirty,
  on lock, and synchronously at exit; only the newest 90 dates are kept. A corrupt or
  version-mismatched file is moved to `.corrupt` and an empty history started; junk keys are dropped
  on load. The tracker is started by the app host only: a debug render never hooks the
  foreground or writes a file.
- **[S-24323]** **The history is never written over unread.** The file is read off the UI thread after the start, so the ledger may not be saved
  until its history is in it (an exit in the first moments wrote a few seconds over months), and never in a run that could not read it
  (`ScreenTimeLoadOutcome.Unread`: the file is held by another program; it stays, and this run's time is not kept). Read as [S-24322] reads.
  Tests `ScreenTimeStoreTests.S24323_`.

Not ported: the original's config migrations (`migrateMetrics`, `applyLegacyMetrics`, the pre-period
`displayStyle` values; [S-1050]); the retired `list` style; invisible
filler rows under a short legend, since the drawing here is sized from the tile rather than pushed
by the list.

## Screen time: the day and its apps (SCREENTIME-SPLIT)

Screen time is two widgets on the one tracker, `screenTime` and `screenTimeApps`, each a module of its own with its own
`SPEC.md`; side by side on a view they light the same app together. What every view holds alike (the tracker, the day, the links) is made and joined once
(`ScreenTimeWiring`). What they share stays here: the SDK's `Widgets/{ScreenTimeRules, ScreenTimeRules.Compare,
ScreenTimePreferences,ScreenTimeDay}.cs`, `Model/Configs/ScreenTimeSettings.cs` (the period), Themia.Sdk.WinUI's `Widgets/ScreenTimeShared.cs`
(data, links, the share's words and the one way to hide an app, `ScreenTimeLook`, the day navigation, an app's icon), `Samples/ScreenTimeSample.cs` (the previews' fixture) and
`Shell/ScreenTimeMenuLines.cs` (the menus' shared lines), the `IScreenTimeSource` contract; Core's
`Widgets/ScreenTimeTracker.cs` and `Storage/ScreenTimeStore.cs`; the host's `Services/ScreenTimeService.cs`.
Tests `ScreenTimeRulesTests`, `ScreenTimeStoreTests`, `LocalStoreFixtureTests`, the module host's
`OfficeRecipesTests` (the group, [S-11520]).

- **[S-21140]** **What is usual for a day** (`ScreenTimeRules.Usual`) is the average of the same weekday in the four weeks before it, over the
  weeks something was recorded; with fewer than two of those, the average of every finished recorded day in the four weeks before today but the day
  itself; none at all on a first day. Today is not finished and never counts. An app's usual time counts a recorded day without it as
  none. Hidden apps never count. Tests `ScreenTimeRulesTests.S21140_`.
- **[S-21142]** **The days shown for a day** (`ScreenTimeRules.Window`) are the last seven while they hold it, else the seven that end
  with it. Tests `ScreenTimeRulesTests.S21142_`.
- **[S-3320]** Two kinds read the one tracker ([S-450], [S-458]) without a timer of their own: `screenTime` judges an amount (the day against
  what is usual, its days) and `screenTimeApps` splits it by app ([S-7400]). *(The chart and donut kinds of the split, `screenTimeChart` and
  `screenTimeDonut`, are no longer read, [S-17411].)*
- **[S-3321]** Each widget has its own `Period` (Day, Week = last 7 days, Month = last 30 days, rolling
  and ending today; an unknown value reads as Day). A day period has the day navigation of [S-454], each widget its own pinned day.
- **[S-3322]** The hidden apps ([S-455]) are **shared**: one set for the
  machine, `ScreenTimePreferences`, kept in `usage_stats.json` with the history (`hidden`, omitted when empty) and saved
  by the tracker on its flush ([S-459]). So every face always adds up to the same figures, and app keys never travel with
  a layout or an export. Every screen-time widget's page shows them ([S-3323]) and
  writes them through `IScreenTimeSource.SetPreferences`, which replaces the whole set and redraws
  every widget; the line is marked **All screen time widgets** ([S-20661]). On load, blank keys are dropped and a key the file holds that this build does not know (the retired
  limits, [S-457]) is dropped, named in the log, and the file saved again without it; preferences changed
  before the file was read win the merge. Right-click "Hide from list" works on an app's item.
- **[S-3323]** The shared lines (`ScreenTimeMenuLines`, user request 2026-10-19: no settings page),
  after each widget's own on its properties menu ([S-3719]) and apart from them under a divider
  (they change every screen-time widget, user request 2026-10-19): **Hidden apps** (owner, 2026-12-11: "hidden apps
  should just be a searchable list with a tick mark when the app is shown"), one searchable list of ticked lines
  ([S-2352]): every app of the last month's history and every hidden app it no longer knows, by name
  (`ScreenTimeRules.ShownApps`), each ticked while it is shown; a click hides it or shows it again; the box finds one by
  its name; at the card's end how many are hidden. Nothing else (the Limits went, [S-457]; no Show again, no "No hidden
  apps" note; whom it is for is its mark, [S-20661]). Last, under another divider, the privacy note. Without a tracker the lines are the
  not-recording and privacy notes alone. Every change replaces the whole set through the tracker. Tests
  `ScreenTimeAppsMenuTests.S455_`, `ScreenTimeRulesTests.S455_`.
- **[S-3324]** The tracker tells its widgets only what changed (CPU audit 2026-10-26: it said "changed"
  every 30 s for as long as Themia ran). `ScreenTimeTracker.Revision` moves on with every change a
  read can see (seconds credited, a switch, a name, a path, the preferences, a merge or a prune,
  accrual pausing or resuming); a flush does not reset it. The sampling tick raises `Changed` only
  when the revision moved since the widgets last heard, or the day did (`ScreenTimeTracker.Tells`: a
  day period's today turns over at midnight while nothing accrues). Idle, locked or with Themia in
  front, the history stands still and nothing redraws. A lock, an unlock, the preferences, the
  history loaded and the icons filled in still tell them at once.
- **[S-3325]** A screen-time card that would draw what it draws already draws nothing (the frame compares what it is told), and an app's item is kept while the app is
  listed, so a tick of the tracker changes only the words that changed.

### Apps

- **[S-3960]** A packaged (Store / MSIX) app's icon is its package's logo, as Start shows it: its
  executable (under `WindowsApps\<package full name>\`) is asked for as the Apps-folder item
  `shell:AppsFolder\<family>!<app id>` (`PackagedApps.AppsFolderTarget`: the manifest's
  `Application` whose `Executable` is the file, else the package's only app; a manifest that is
  absent, not XML, has a DTD or does not say gives the file's own icon). WhatsApp's
  `WhatsApp.Root.exe` has no icon resource, so the file's icon was Windows' blank program icon. One
  path for every icon of a program (`AppIcons`: screen time, the mixer, the layout editor), cached per
  (path, size); the manifest is read once per entry, off the UI thread, and a read failure is logged.
- **[S-3965]** The logo follows the card's theme. The Apps-folder item always draws the dark-theme
  asset, so Codex's white logo vanished on a light card. `PackagedApps.Logo` picks the file itself from
  the app's `Square44x44Logo` and the qualifiers of the files beside it: on a light card
  `altform-lightunplated` (or `altform-unplated` with `theme-light`), on a dark card
  `altform-unplated`; else the plated logo, drawn on the manifest's `BackgroundColor` (`#RRGGBB`;
  `transparent` or a named colour is no plate); else the other theme's unplated one. High-contrast and
  other alternate forms are never picked; within a kind the smallest size not under the drawn one,
  else the largest. No asset (or one that will not decode, logged) leaves the icon to [S-3960]'s path.
  The theme is in the cache key of a packaged icon only; the screen-time, mixer and process rows ask
  again when their theme changes.
- **[S-3355]** Debug renders: `--render widget screenTime` and `--render widget screenTimeApps`, each `--state sample|hovered|selected|empty|off`, draw a fixed month of sample use (ten apps, quieter weekends; Google is named nowhere Themia shows of itself, [S-3562]) through
  `SampleScreenTime`; `hovered` lights Code and `selected` selects Edge through the render's one board, so every card on the page shows it.
  `packaged` lists the packaged apps running on the machine by their real executables, and
  Explorer, so their icons go through [S-3960]'s path.

## Screen time, habits and the calendar as atoms (ATOMS-OFFICE)

Owner's decision 2026-11-12 (Widget sizing (SIZE), [S-2438]): the last of the lists' and the office's
kinds state their sizes and show what their config says at every size. Screen time is its day and its apps (`screenTime`, [S-11500]; `screenTimeApps`, [S-7400]; each in its
module's `SPEC.md`), the habit tracker one ([S-20015], [S-22680]; its grid of weeks the habit history's, [S-21171]), the calendar one
with five styles, each its own sizes ([S-11540], [S-11542]..[S-11547]). Tests: each module's, `OfficeRecipesTests` (the groups).

- **[S-11520]** **Screen time**, a ready-made group (`ReadyMadeGroups.ScreenTime`, home System): `screenTime` (300 × 130) over
  `screenTimeApps` for the week (`{ "period": "Week" }`, 300 × 220), one column, one panel. Each box is its widget's natural.

## Meter framework and memory

*Split into atoms (2026-11-12, SYS-ATOMS [S-11000]..[S-11009]): every meter is now its reading, its history
and, for the CPU and the GPU, its items, each a widget of its own with its sizes; where a line below
speaks of the reading over its history in one card, or of a size ladder, it is the atoms' now.*

The six meters (CPU, memory, disk, battery, network, ping) each have a card of their own over one plumbing ([S-17862]),
and differ in a `MeterSource` per kind, each in its module project (`src/Widgets/Themia.Widget.<Kind>/<Kind>Meter.cs`):
where the number comes from, what the chart plots and how it is coloured. Layout is the SDK's `MeterLayout` (tests
`MeterLayoutTests`).

- **[S-1120]** Every meter reads on the system hub's one cadence ([S-2503]): every second or as set for all of them ([S-24830]), a ping every
  five at the most often ([S-2512]). It is no config field; a stored `intervalSeconds` is
  not read. CPU, memory, disk, network, battery and GPU tiles side by side move on the same second.
- **[S-1121]** Every meter has one timing setting, its history length (`MeterConfig.TimeSpanSeconds`, [S-20965]: Automatic, or half a minute
  to an hour; load snaps anything else to the nearest). The chart holds span / spacing points
  (`MeterTiming.Points`; 3600 for an hour, 720 for an hour of probes). A chart with fewer 2-DIP slots than that folds
  neighbouring points into one slot (`MeterTiming.BucketSize`, `Fold`): the mean on a share chart, the peak on a rate
  or latency chart, so the whole span is always on screen and a burst is not averaged away. Slots are fixed by each
  point's absolute position (`SampleRing.Added`), so only the newest slot moves as points arrive.
- **[S-1122]** A meter's history lines are shared (`MeterMenuLines`): the graph's type while the style draws one
  ([S-22966]), and the time span it is of ([S-20965], [S-24223]); and the metrics, on the card and in its title bar ([S-24835], [S-24888]); no Show history. Refresh, the one of
  all system widgets ([S-24830]), is the host's line. The kind's own lines
  (a drive, a host, adapters) stand on the first level, after Appearance; CPU, memory, battery and network have none.
- **[S-1123]** Pressure colours, as the original: usage accent < 70 %, caution 70–89 %, critical
  ≥ 90 % (CPU, memory); a battery accent > 50 %, caution 21–50 %, critical ≤ 20 %, accent while
  charging (no success green, [S-6706]; `MeterPlan.Role`). Compared in whole percent. They colour the
  chart (and the battery glyph before the reading: Caution or Critical, else secondary) — never the
  reading, which stays primary text.
- **[S-1124]** A share is charted against 100 %. A rate (network) is charted against the peak of
  the samples on screen, floor 1 KB/s — not the session's all-time peak, which let one burst
  flatten the trace for the rest of the session. Disk throughput rounds that top up ([S-1821]).
- **[S-1125]** Performance counters go through one AOT-safe `PdhQuery` (English counter paths,
  `SafeHandle`-owned query, every counter closed with it). The GPU sampler uses it too.
- **[S-1126]** A meter's chart draws one or two series (a reading's second: upload, writes, kernel time).
- [S-1130], [S-6315], [S-6316]: moved with the Memory widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Memory/`).
- **[S-1762]** **A system meter shows its label, its reading and its history — nothing else** (user requirement): the
  card's header is the label (a drive's, a host's or an adapter's name where the kind knows one), the reading is the
  number (the battery's glyph before it, [S-1187]), the history is the chart. No caption, detail lines, stat tiles,
  scale line, usage / composition bar, per-core strip or breakdown list. Why a reading is unavailable is its tooltip. A
  larger tile is a longer chart, never a bigger number ([S-666]).
- **[S-1824]** The history is the card's bottom band, edge to edge (user decision 2026-10-11): no
  inset at its left, right or under it, from 8 under the reading to the card's foot
  (`MeterPlan.Band`). Only the reading keeps the content inset (16). The card's rounded corners clip
  the band. A history alone (no reading, [S-11002]) owns the card's top edge too ([S-6754]). The trace is kept half a stroke inside the band's width and height (`ChartRules.Y`), so
  the newest sample's stroke is not cut in half at an edge.
- **[S-1825]** A window still filling stays right-aligned, as Task Manager draws it: the trace grows
  in from the right, one slot per sample. The shared ticker keeps whole-second cadences under a
  minute (`TickSchedule.Normalise`; it used to collapse them all to one second), so a meter set to
  5 s samples every 5 s and its chart spans its configured span.
- **[S-1829]** A folded slot ([S-1121]) stands at the time of its last member and is **drawn only once
  that member has arrived**: a slot still taking points changes value with each one, and the segment
  into it would show that at the right edge. So nothing on screen changes value as points arrive, and
  a folded chart steps one slot each time a slot finishes ([S-6331]). The traces sit in a `Canvas`,
  not a `Grid`, so the shapes keep their own coordinates and the band's own clip is the only edge. A
  rate chart's top is the drawn slots' peak ([S-1124]). Debug: `--render widget <Kind> --machine sample
  [--span s]` draws the sample machine's full history at a span ([S-1932]) (an hour folds on any tile). *(Its slide, its lag of
  a slot less one sample and `--progress` are retired by [S-6330].)*
- **[S-6330]** **Live values step once per sample, they never animate** (user request 2026-10-26:
  the smooth motion cost too much CPU; it reverses [S-1826] and [S-6323]). Every history chart (the
  meters', every GPU panel's, the CPU's core graphs) and every readout that moves with the hub's
  reads — a meter's number in every style, the faces' figures, the network's two numbers, a core's
  figure, the gauge's and the ring's sweep, a bar's fill (cores, memory, disk, GPU engines), the
  battery's fill, a core tile's shade and every pressure colour — shows each reading **at once, when
  it arrives**, and stands still until the next: on the hub's one cadence ([S-2503]: every second; a
  ping every five, [S-2512]), or as the user set it for all of them ([S-24830]). Nothing runs between two readings:
  no frame callback, no timer, no storyboard or compositor animation (but a live line's glide where the user
  turned Smooth graphs on, [S-6334]), no setting to turn any of it
  on. The reading and its point are never delayed. Not the clock's flip, the intros or the menus'
  motion: those are a style's or a moment's, not a value's.
- **[S-6334]** **Smooth graphs** (WR-72, owner 2026-12-11: "for the whole application there should be a smooth mode
  that can be enabled that smoothens out the graph movements over time. so that they dont jitter every second."): one
  switch for the whole app, Appearance › More › Smooth graphs (`DesignState.SmoothGraphs`, off by default, never a
  style preset's; in force through `FamilyMotion`). On, a live history's line (a chart that states its `ChartLive`:
  the meters' bars, area and line, [S-23522], and the graph of an item) that moved one
  or two slots on is drawn where it stood and glides to where it stands at the history's pace ([S-24108]), so
  the window scrolls instead of stepping; the slots that left the window are drawn
  before its first so the line reaches the plot's left edge all the way (`ChartGlide`: `Moved`, `Over`, `Lead`), the series a
  layer of its own cut at the plot. It amends [S-6330] in one point only: the chart is still drawn once a reading and
  nothing of ours runs between two (no frame callback, no timer); the one thing that moves is that layer, on the
  compositor. The first move of a history, an unsteady pace (under 0.2 s or over 15 s between slots), a resize, another
  history, a written (Detailed) chart, candles, the vertical scale, every number, bar, gauge and ring step as
  ever, and so does everything while the switch or Windows' animation effects are off: then a chart is drawn exactly as
  without it.
- **[S-24108]** **A glide has one speed** (owner, 2026-12-26: "with smooth graphs the graphs should always have the same speed, right now they sometimes stop a little"):
  it runs at the history's usual pace (`ChartGlide.Pace`, the mean of about twenty readings' intervals), never at the last interval's, goes on from wherever it stands as a reading comes, and stays half a slot
  behind (`Reserve`), so a reading that late still finds it moving; back to that reserve it goes a few hundredths faster or slower (`Haste`). An interval twice as long or as short is
  another cadence, taken at once; more than three slots behind it starts at its last move again. Tests `SmoothLineTests.S24108_`, `ChartGlideTests.S24108_`.
- **[S-23520]** **With Smooth graphs on a line is a curve** (owner, 2026-12-24: "smooth graphs toggle does not work"; `SmoothLine`, the one
  rule): through every value, level at every high and low, never past one (a monotone cubic), so nothing is drawn that was not read. Every
  line and what is filled under it: the meters' area and line with their regions' colours and the second direction on the first
  (`MeterTraces`), a forecast's hours, a stock's period (`MeterTrendView`), the forecast's highs and lows (`AnswerGraph`), an item's graph
  (`Chart`). A gap stays a gap. Bars and candles have no line and stay as they are.
- **[S-23521]** The switch is seen at once: every graph on screen is drawn again as it is flipped (`FamilyMotion.Changed`,
  `GlideLayer.Follow`), not at a next reading, which a stock or a forecast has minutes later.
- **[S-23522]** Every system meter's history glides ([S-6334]), as bars too, the default: since [S-22604] the meters are drawn by
  `MeterBars` and `MeterTraces`, which said nothing of where their history stands, so the switch had reached the network adapters' graphs
  alone. A span now says how many readings it kept (`MeterSpan.Kept`), `MeterBars.Live` where that stands in the field; one clock
  (`GlideClock`) and one moving layer (`GlideLayer`) serve every graph. While bars glide each stands exactly a slot from the next; at rest on
  whole DIPs as ever. Checked by `--check smooth-graph`.
- **[S-24120]** **Every update moves a live graph** (owner, 2026-12-26: "the cpu graph in the icon does not properly move, generally per
  update i want the graph to move, also for all other system graphs"): a reading comes in at the right edge and everything else goes one step to the
  left, in bars, area and line, on the icons and in the widgets. So a slot is one update, never several: a slot of two stands still every other second
  while its last point alone changes. The meters are drawn so since [S-22604]; an item's live graph (`ItemGraph.Added`: the readings' icons, a
  network's icon, the network adapters) shows as many of the newest updates as have 4 DIPs each (`MeterTiming.Updates`, `UpdateStep`), at most its
  span: 22 seconds on a large icon, 11 on a medium one, a minute from 240 wide on. A series that is handed over whole (a price's day, a
  forecast's hours) folds as before ([S-1121]). An update is a reading: each second, a ping every five; a battery's charge has its bar a minute
  ([S-22604]). A time span the user chose is drawn whole instead, in steps of several updates, and moves on a step at a time ([S-24221]). Tests
  `GraphMovesTests`; `--check graph-moves` draws every such widget and icon update by update and compares the pictures.
- **[S-6331]** A history chart is drawn **settled** (`SparkSlots`): the newest finished slot on the
  right edge, half a stroke inside it ([S-1824]), each older one a whole slot to its left, the oldest
  half a stroke from the left edge once the window is full (a young one grows in from the right,
  [S-1825]). A point that finishes a slot redraws the chart once (a slot is one point unfolded, so
  every sample; folded, every `size` samples, [S-1121]: the only interval the chart's span sets); a
  point that finishes none draws nothing (`SparkSlots.Moves`), and a band not shown draws nothing
  until it is shown again. A history loaded, a clear, a span or scale change and a resize draw it
  the same way. The band holds `SparkSlots.Lead` points beyond its span (the slot still filling and
  the oldest slot's members the span cuts off), so a whole window of finished slots is always on
  screen.
- **[S-6332]** **A read that says what a tile shows touches nothing** (user request 2026-10-26, CPU):
  the hub reads every second whether or not a figure moved, so a view compares before it writes. A
  detail tile whose new sheet says what it shows already (`DetailSheet.SameAs`: its facts and rows by
  value) skips the whole fill; a list row reused by position that shows the same row is not touched;
  a reading's tooltip and an absent tile's reason are set only when they say something else
  (`UnavailableLook.Say`); a GPU tile is laid out again only when its adapter goes or comes back (a
  new engine count lays the engines out itself), not on every snapshot; a meter's number, gauge,
  bars and tiles write only what changed ([S-6330]). The audio visualizer's capture counts a packet
  flagged silent as no sound ([S-3202], `Spectrum.Heard`), so an app holding its stream open while
  paused leaves the worker on the idle wait instead of an analysis every frame.
- **[S-15744]** **A meter's sample state** (WR-10, WR-15: the audit judges a running reading by its pictures): every
  meter (`MeterFeed`) offers the render state `sample` first, drawn on the sample machine ([S-1931]: the render
  installs it for a system kind's `sample` state, as `--machine sample`), so each style is drawn with its readings and
  a hover or pressed render reads the same values as rest.
- **[S-15745]** **A card that opens something lights under the pointer** (WR-13, owner 2026-11-19: "when hovering over
  a widget it also does not show the hover effect"): a meter whose click opens Task Manager (`MeterFeed`) and the drive
  card (its root in Explorer) light as one item, the item layer's hover fill over the card's whole box and its pressed
  fill pressed (`OpensLight`, through `LinkLook.Opens`), registered for the pointer renders; never in edit mode, never
  while the click opens nothing. A meter of one drive still publishes its drive and lights for it elsewhere
  ([S-11953]).
- **[S-20520]** **In a card taller than its item, the item alone is lit and clicked** (WR-13: "Hover lights exactly the item under the
  pointer, edge to edge"; WR-92, WR-113). A card of one item may be left taller than it (WR-153, [S-20191]); the room under the
  item is the card's: the pointer there lights nothing and points at nothing on the view, a click there opens nothing and
  switches nothing, and a press there still moves the card. One answer says where the item ends, read from the item list as it is
  laid (`CardItem`, `ItemLay.Foot`, `ItemPointer.On`), for the card's fill (hover, pressed, a view link), `OpensLight`, `LinkCard`, the
  card's open, the thin rows of the toggles and power buttons and the pointer renders; a lone row or thin row is its
  whole card ([S-20604], 2026-12-23), so no room is left under it. Two items a card lights as one (a price and its holding) end at the second. A tile, a gauge, a graph,
  a picture and a message fill the card and are lit as before. Before, a contact in 300 x 200 lit all 200. Tests `ItemBaseTests.S20520_`.
- **[S-15754]** **The whole view is the item that lights** ([S-15745]; WR-3, WR-13): `OpensLight` gives a view with no
  fill the clear one, so the pointer anywhere on it (not only over its centred block) lights the card; the disk and the
  drive had lit nothing at 172 × 130, 172 × 200 and 200 × 200 with the pointer over the card above their block.
- **[S-15760]** **A core graph's load keeps its % sign in place** (WR-15): its figures are tabular (`Family.Figures`) and it
  stands at the end of its held box (the width of "100%"), so "9%", "31%" and "100%" put the sign in one place.
- **[S-6302]** **Gauge**: an arc of 240 degrees, open 120 at its foot (`GaugeLayout`: from lower left, 150 degrees
  clockwise from three o'clock, over the top to lower right, `GaugeLayout.Start`, `Sweep`, `Angle`; the stroke the
  family's track, 4, `GaugeLayout.Stroke`), the track in the Track role, the arc the reading's share of the 240 in its
  role, round caps (owner, 2026-12-09, WR-36: "i like the 240 deg one").
- Not ported / different: the original's `visibleMetrics` multi-select and everything it switched (removed by
  [S-1762]).

## Power and Bluetooth

Power: one power button, its action a setting (R7-POWER), replacing the port of `main`'s Power tile
(`widgets/system/power`, [S-01]..[S-11]). The SDK: `PowerActionRules`, `PowerButton`, `PowerButtonView` (the one view
of every action, on `PressFace`) and `PowerButtonConfig`; App: `Win32PowerActions` and `InertPowerActions`, behind
`IWidgetHost.Power`; tests `PowerActionTests` (the module test host). The power button is one kind, `power`, in its
project (`src/Widgets/Themia.Widget.Power`, [S-17400]..[S-17402]: the action its config's, offered as a widget per
action, the seven kinds that were folded into it); Bluetooth is a module of its own
(`src/Widgets/Themia.Widget.Bluetooth`).

- **[S-1910]** Each power action is offered as a widget of its own (a preset of the one `power` kind, [S-17401]), with its
  own glyph, name and description: **Shut down** (`Shutdown`), **Restart**, **Sleep**, **Hibernate**, **Lock**, **Sign
  out** (`SignOut`) and **Turn off display** (`ScreenOff`), in the add menu's Devices & power › Power buttons ([S-3511]),
  natural size 110×100 ([S-21060]). Its config holds its `PowerAction` (`PowerButtonConfig.Action`, its page's Action line); one view
  (`PowerButtonView`) serves all seven. Nothing to set beyond the action (one design, [S-21060]), and a power button
  never needs setting up.
  There is no combined power tile, no power-state strip (source, plan, battery saver, time left), no
  power plans or timeouts, and no power-state sampling.
- **[S-1911]** The whole widget is the button. A new power widget has no header ([S-700]). Hover and pressed are the
  card's own light (`LinkLook.Opens`); a click
  is press and release on the card (sliding off cancels). It is not a `Button`: in edit mode the
  press is left to the card, which selects and moves the widget, so a click there never runs anything
  (`IWidgetSurface.EditMode`).
- **[S-1912]** The glyph stands bare: no square, circle or ring behind it, in every state (owner, 2026-11-23: "the power
  buttons have a weird background rounded border or similar. remove that too. just the icon and the text"). Where it, the name
  and what a press does stand is [S-21051]'s.
- **[S-1913]** Shut down, restart, sign out and hibernate arm on the first click: the glyph and the name turn critical, the
  name asks for the second one ("Click again to shut down", [S-21064]; the tooltip carries it whole), and a line at the
  card's foot runs out ([S-21065]); the card itself takes no fill. The second click within 5 s
  runs it; a second click within 400 ms of arming is ignored (a double-click is one intent); the arm
  ends after 5 s, on pointer exit, on a config change or when the widget goes away. Sleep, lock and
  display-off run on one click. The window is checked by `PowerButton` against the press time. One timer set to the time
  left (`PowerButton.ArmLeft`) draws the widget disarmed: nothing runs on the UI thread while the line runs out (CPU audit
  2026-10-26: it was a whole repaint every 50 ms). Both are cosmetic; a click after the window arms again whatever the
  drawing shows. A render shows the line standing.
- **[S-1914]** Hibernate is offered only where the machine can (`IsPwrHibernateAllowed`): elsewhere
  the glyph is disabled and the name tertiary, the card says so ([S-21062]), takes no hover or press, and its tooltip says
  "Hibernation is turned off on this PC". The probe runs when the widget attaches and when the
  pointer comes onto it, so turning hibernation on shows up without polling.
- **[S-1915]** A failed action shows the warning glyph in the caution role in place of its own, "Could not <verb>" as the name (on a
  tile the action's name) and the reason under it, the sentence whole in the tooltip, until the next
  press, and logs a warning ([S-1246]).
- **[S-1916]** One run at a time per widget: a press while the action is still running (sleep runs
  until the machine resumes) does nothing; the card says "Working" and does not light.
- **[S-1917]** Debug: `--render widget <Kind> <out.png> [w h] [--theme light|dark] [--state name]`
  draws one widget in a real card on a preview host ([S-1251]), off-screen, at its min, natural and
  max ([S-2448]) (or once at `w h`), labelled. `--state` asks a view that implements
  `IWidgetPreviewState` for an interaction state a render cannot click into — for the power widgets
  `hover`, `pressed`, `armed`, `failed`, `unavailable`. States, not sample data ([S-1863]).
  `--style tile|round` draws either style ([S-6006]). `--sizes 100x100,160x100[,range]` draws several
  in-between sizes on one page (with `range`, the min, natural and max as well). It exits 0 when it wrote its PNG and
  1 when it did not ([S-14340]). A state or a style the kind does not have is a usage error (exit 64) that names the kind, what was
  asked for and what it has (the list `--render states <Kind>` prints), and so is a value an option cannot read (`--background blue`):
  a picture never claims a look it does not show. In a batch it fails that job with the same line. The one state every kind has is
  `sample`: where a kind lists none of that name it draws the card as it stands without a state, a system kind on the sample
  machine as with its own `sample` ([S-15744]), and says nothing, so a caller may always ask for it. The same usage error: an option the command does not have or
  a word no option takes, a `--sizes` item that is no size, a `--design` pair that cannot be read (each names what is wrong and what
  is allowed; `RenderArguments`). A render removes what an earlier one left at its paths (the PNG, its popups, its tree and layout)
  before it draws, and one that is refused, fails, times out or throws on the UI thread leaves nothing there: a file that is there is
  this render's. A batch does so for all its jobs before the first. Tests `RenderCommandLineTests.S1917_`,
  `RenderArgumentsTests.S1917_`.
- **[S-24285]** **Every setting changes something** (owner, 2026-12-26: "alignment for the small month layout does not work. it is always
  centered, fix these kind of issues for all widgets. you should make sure that all the settings that we have implemented at the moment work
  properly"): `Themia.exe --check settings <out.txt> [--kinds a,b,look] [--pictures dir]` takes every kind in every style, reads the settings
  its page offers there (the module's own `MenuLines`, and the shared Background, Alignment, Item background, Item text, Scale), changes
  each to each other value on a live card on its sample and compares the drawing with an unchanged card, at its natural size, larger,
  lower, narrower and small, without its sample and in the view's other states. A setting no value of which draws anything is a
  finding, and one that draws only once the card is built again too; a setting a change brings onto the page is tried in that state.
  One value that draws what the held one does (Automatic, and the drive it finds) is said, not a finding. `look` does the same for every
  line of the Appearance page and of the formats, over cards of many kinds. What acts beside the look (a sound, what is searched) stands on
  the short list `SettingsCheck.Allowed` with its reason and the test of its effect; a new setting that draws nothing gets such a line
  or is not offered.
- **[S-14340]** **Many renders in one process** (owner, 2026-11-20: "right now all the checks take a long time. try to
  optimize the checks and the usage of them as well. you dont have to test everything everytime"). Debug:
  `Themia.exe --render widget-batch <jobs.json> [--theme light|dark] [--timeout s]` draws a list of jobs
  (`{"jobs": [{"id", "args"}]}`, a job's args what follows `--render widget` on its own command line) one after another
  through the same render (`WidgetRender.Render`), so WinUI starts once for them all: the same layout dump as each
  render's own process, byte for byte, and the same pixels but the antialiasing of a card's rounded corners (a few rim
  pixels inside the band the gap check leaves out) and a few levels of some seams, which differ from one batch run to
  the next as well; the checks' findings are the same (`scripts/pngdiff.py`, 15 kinds). What a process takes whole
  (the theme, `--lang`, `--icon-census`, `--raster`, `--timeout`) is the batch's command line. A key or an option a job cannot
  have (one of those, or one no render reads) refuses the whole file before anything is drawn: the line names the key, the job and
  where it belongs, exit 64 (three batches had drawn nothing and exited 0). Each job reports on
  stdout (`batch: start <id>`, its render's lines, `batch: done <id> ok|failed`); a batch with a failed job writes the others'
  pictures and ends with `batch: failed <n> of <m>: <ids>` and exit 6 (`RenderCommandLine.BatchFailed`; it had exited 0). The file's
  reading and the exit code: `RenderBatchFile`, tests `RenderBatchFileTests.S14340_`; `scripts/renders.py` marks the failed jobs alone,
  tests `scripts/tests/test_renders.py`. A job still drawing at the timeout
  ends the process (`batch: timeout <id>`, exit 3), and the caller goes on in a new process from the next job, as it
  does when a job holds the UI thread and the process prints nothing more.
- **[S-14341]** **One render pass, many judges** (`scripts/renders.py`). The item check, the gap check, the size check
  and the widget audit read the same pictures: each is drawn once a build, through batches of 40 jobs, two processes at a time
  (`--jobs`, at most four) and never more than four render processes on the PC, whoever starts them (it hard-hung under more): each
  takes one of four slots, OS locks in `~/.themia-render-slots` (`THEMIA_RENDER_SLOTS` names another folder), and waits for a free
  one. Every render is drawn on the sample machine (`--machine sample`). The pictures are kept in a cache keyed by the build
  (a stamp of its binaries' paths, sizes and times) and the job (kind, state, sizes, theme, flags), under
  `TestResults/renders` (`--cache`), the newest four builds kept: a second check on the same build draws nothing.
  A check links the pictures into its `--out` as before. Without `--exe` a check takes the one Debug build under
  `artifacts/` and refuses to pick among several (other branches' builds land there too).
- **[S-14342]** **The kinds a check judges.** The kinds and their states are the build's own:
  `Themia.exe --render catalog <out.json>` writes every kind (`id`, the module `project`, `traits`, `styles`, `resizes`, `naturals` and the
  `states` its renders offer, read from each kind's card on a preview host as a render builds it: the states
  `--render widget … --state <unknown>` lists, for every kind), never a folder name (which missed the 84 kinds the
  family projects declare) or a regex over the sources; a kind the build does not have fails the check, the family
  walk too (exit 64). `--changed [range]` (the default; no range: the branch against main, uncommitted and untracked
  files included; `since-sweep`: since this checkout's last full sweep, `TestResults/last-full-sweep.txt`) picks the
  kinds a diff touches and prints why each (`scripts/changes.py`): a module's folder (its Tests/ and SPEC.md aside)
  its project's kinds; shared code (the SDKs, Core, the app, a provider) the kinds whose module names a top-level type
  (or an extension method) the changed file declares or a type of a file that names one (one step out), never a word
  that is also a namespace's; every kind where the card or the render path names one, for the checks' own scripts
  and `docs/WIDGET-RULES.md`, the shared build (Directory.Build.*, a csproj, the generators), a shared file that is
  not C# and a file with no type to follow; nothing for docs, SPEC.md, tests and other scripts. `--kinds a,b` and
  `--all` stay. Tests `scripts/tests/test_changes.py` (`python -m unittest discover -s scripts/tests`).
- **[S-14343]** **The tests' own runner.** `python scripts/test.py` builds the test projects and runs them in
  `tools/TestRunner` (xUnit's `AssemblyRunner` in-process, the test collections in parallel as `dotnet test` runs
  them, with the product's invariant globalization: no test host and no loopback socket, which `dotnet test` needs and
  a blocked loopback hangs). `--changed [range]` (the default) runs the classes a change touches, each printed with
  why: a changed test file's classes; a module's own Tests/ and the host tests naming its types; for shared code the
  classes naming the types `--changed` follows, the tests named after a SPEC tag on a changed line (`S1480_`), and the
  source-scanning guards; for a file that is not code the classes naming it; everything for the test projects' shared
  code, a csproj or Directory.Build.*. `--all` both suites whole and the check scripts' own tests (`scripts/tests`); `--filter` and `--spec` narrow. A run that finishes
  no test for `--hang` seconds names the tests still running and ends (exit 2).
- **[S-14344]** **Not everything every time** (CLAUDE.md, Definition of done 4): while working, the build, the tests a
  change touches and the checks and audit over the kinds it touches; before an install or a merge, both test suites and
  the checks over every kind changed since the checkout's last full sweep; a full sweep of every kind only when shared
  layout code or the check rules change (`--changed` then picks every kind itself and says why). The widget audit
  (`.claude/workflows/widget-audit.js`) takes `kinds` (a list, `'all'`, or by default what the branch changed) and the
  rules it judges from `docs/WIDGET-RULES.md` itself.
- **[S-11802]** **The sample machine's drives** (`SamplePc.Drives`): System (C:), 931 GB with 419 GB free;
  Data (D:), 1.8 TB with 1.1 TB free; one USB stick (E:, "STICK"), 58 GB with 31 GB free. On the sample
  machine every drive widget reads them through `AppServices.Drives` (`SampleMachine.Install` sets it, as
  it sets the hub): Drive and Drive facts show System (C:), the USB sticks list the stick, and a scene or a
  recipe never shows this PC's drives or a drive that is not connected. The disk meter's volumes are the
  same two fixed drives, named alike. Tests `SamplePcTests.S11802_`.
- **[S-22452]** **A sample picture never shows this PC's clock.** A widget that ticks took the real time when the minute turned
  while its sample was drawn (moonset said 05:54 for 10:42), and the sample PC's meters said "highest at" the real time. Two
  shared pieces hold the moment. The render's ticker stands still (`Ticker.Still`: a subscriber is called as it subscribes and
  never again) while the sample machine is installed (`RenderMachine.Install`) and from the first preview state on, and so
  does the widget gallery's in the app (`WidgetGalleryView`), whose samples would jump to the real time after a minute. A
  system reading's moment is the hub's (`ISystemFeeds.Now`: now for this PC, `SampleDay.Now` for the sample PC), and what
  says a time from a reading asks it, never the clock, as what says since when a session's totals count asks its start
  (`ISystemFeeds.Started`: Themia's, on the sample PC seven hours before its moment); a scene points at its moments from `SampleDay.Now` too. A view that
  reads the clock as it draws holds its own sample's moment ([S-2050]). Tests `SampleMomentTests.S22452_`.
- **[S-17474]** The sample machine's network has three adapters with an address, busiest first: the Wi-Fi (all of the
  totals), a work VPN (`10.8.0.12`, a small share of the Wi-Fi's traffic as its own) and the WSL virtual switch
  (`172.27.240.1`, none); the dock's Ethernet stays unplugged and unlisted. The throughput's totals, the busiest adapter
  and its address are the Wi-Fi's as before, so no reading changes. Tests `SamplePcTests.S17474_`.
- **[S-1931]** Debug: `--render widget ... --machine sample` draws the system widgets (the meters, the
  details, Top processes) on the sample machine instead of this PC; without it they read this PC, as
  a developer wants. The sample machine (`SamplePc`, Core) is one ordinary good laptop: a 12-core
  processor (16 logical) at 31 %, 32 GB of memory 52 % used, a discrete GPU at 14 %, a system drive,
  a data drive and a USB stick ([S-11802]), Wi-Fi at 3.4 MB/s down (beside it a work VPN with a little traffic and
  the WSL virtual switch with none, each with a private address, so the adapters' list reads as a list; the totals
  stay the Wi-Fi's, [S-17474]), a ping of 12 ms, a battery at 78 % discharging (3 h 41 min
  left), a private local address (`192.168.1.42`) and a documentation public one (`203.0.113.24`).
  It answers every `Sources` member in its own snapshot type, through the hub (`SystemHub` over a
  `SystemMachine`: `ThisPc` or the recording), so the widgets' own code and the hub's rules
  (`SeriesProjections`) draw it: no second look in any view. A recording is one moment: the hub reads
  each feed once and never ticks or listens to Windows' events over it, so two renders draw the same
  picture. Nothing in `SamplePc` reads the machine, the clock or a random source. Any render installs
  it in one line, before its cards are built: `using var machine = RenderMachine.Install(ticker,
  dispatcher);` (`Themia.App.Shell.Gallery`, Debug builds); the add page's pictures hand their cards a
  hub of their own instead, in every build (`SampleMachine.Hub`, [S-11851]). The quick toggles
  draw `--state on|off` (the shared `QuickToggleView`, so a scene can show Wi-Fi on beside others
  off) and the power buttons stay inert in every render ([S-1251]). It is the one fixed picture of
  the system widgets: the meters' `history` and `sample` states and the details' `sample` state
  (a second look, a sine-wave fixture) are gone; `unavailable` stays.
- **[S-1932]** The sample's charted sources answer their whole history, oldest first, as many points
  as the hub keeps (`SeriesHistory.Capacity`), and the hub starts a series of a source with a past
  (`HubSource.Past`) with it, so every chart is full on the first frame. Each has its own shape, out
  of a fixed seed (SplitMix64, not `Random`, whose algorithm is not promised): the processor spiky,
  each core its own level and spikes with all-core bursts, the total their mean (the Core graphs read
  the same cores' history); memory in slow steps; the network idling with short blips and long
  downloads, upload a share of them; the disks in bursts, the data drive rarely; the ping jittering
  about 12 ms with a slow answer now and then and no probe lost; the GPU low with a long plateau and a
  video's rhythm at the end; the battery falling from 91 % to 78 % over the hour.
- **[S-1933]** The sample's process list is programs every Windows PC runs (Desktop Window Manager,
  Explorer, the service hosts, Search, Task Manager, Notepad, Settings ...), each with its executable
  where Windows keeps it (`ProcessSample.Image`), so Top processes draws their real icons; a read that
  knows a process's image is not asked for it by pid. Grouping keeps the image.
- **[S-1243]** Win32 only, no `shutdown.exe` (orig. [S-03]/[S-09]): `ExitWindowsEx`
  (`EWX_POWEROFF`/`EWX_REBOOT`/`EWX_LOGOFF` | `EWX_FORCEIFHUNG`, planned reason), `SetSuspendState(h, 0, 0)`,
  `LockWorkStation`, `SC_MONITORPOWER` broadcast via `SendMessageTimeout`. `SeShutdownPrivilege` is
  enabled per call for shut down, restart, sleep and hibernate; `ERROR_NOT_ALL_ASSIGNED` after a
  "successful" `AdjustTokenPrivileges` is "not allowed". The token is a `SafeHandle`. The plan per
  action is decided in Core (`PowerActionRules.Plan`); `Win32PowerActions` (an `IPowerBackend`) only
  executes it, on a worker thread (sleep blocks until resume, orig. [S-04]).
- **[S-1246]** A failed action says "Could not <verb>: <reason>" on the widget in the critical colour
  ([S-1915]) and logs a warning (WinUI has no toast pipeline; orig. [S-07]).
- **[S-1251]** A debug render's cards are previews (`IWidgetSurface.IsPreview`, from the render's
  card host): a power widget's backend, the host's `IWidgetHost.Power`, is `InertPowerActions`
  there, which logs and runs nothing (it still answers the hibernate probe truthfully). Only a card
  on a non-preview surface gets `Win32PowerActions` (orig. [S-08] demo mode).
- [S-1254], [S-1255], [S-1256], [S-1257], [S-1258], [S-1259], [S-3252], [S-3253], [S-3254], [S-3961]: moved with the Bluetooth widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Bluetooth/`).

## Peripheral batteries (DEVICE-BATTERIES)

The host's one read of every peripheral battery Windows reports, for the Device batteries widget
(`src/Widgets/Themia.Widget.DeviceBatteries`, its own `SPEC.md`) and whatever else lists one. SDK:
`Themia.Sdk.Devices` (`DeviceBatteryReading`, `DeviceBatterySnapshot`, `DeviceKinds`,
`DeviceBatteryRules`) and `IWidgetHost.DeviceBatteries` (`IDeviceBatteries`); App:
`Services/Devices/DeviceBatteryService.cs` and `DeviceBatteryInventory.cs`. Tests:
`DeviceBatteryRulesTests` (Core).

- **[S-4470]** One source for every widget instance (`IDeviceBatteries`: the last snapshot, Busy,
  Watch, Refresh), reading only while a widget watches. A snapshot is every reading of every path,
  unfolded: the paired Bluetooth devices that are **connected**, with the level Windows holds
  (`DEVPKEY_Bluetooth_Battery` on a node of their container, [S-3252]) or else, within an 8 s budget
  per pass, the GATT Battery Service of an LE device; every device container that carries
  `System.Devices.BatteryLife` (with `System.Devices.ChargingState`) and is not disconnected: Windows'
  devices list, any bus, which is where a USB receiver's mouse or keyboard appears when its driver
  reports a level; every game controller with a battery report (`Windows.Gaming.Input`: Xbox
  controllers wired, on the wireless adapter or on Bluetooth; charging from its status). Windows
  reads no other HID battery (Logitech's Unifying and Bolt receivers speak HID++), so those devices
  are not listed. No WMI. A failed path is logged and the others still answer; a failed read is the
  Failed state with no readings.
- **[S-4471]** The readings' rules (`DeviceBatteryRules`, `DeviceKinds`): a level outside 0..100 or
  not a whole number is none; charging is a 0 or 1 (or a boolean), anything else no answer; a
  controller's level is its remaining over its full capacity, rounded, a remaining one over the full
  one full, either missing none; a container id is Windows' braced GUID, the empty one none; the kind
  is Windows' category read part by part (a paired device's own, `System.Devices.Aep.Category`:
  "Communication.Headset.Bluetooth", else its container's: "Input.Mouse", "Audio.Headphone"; audio
  gives way to a more specific part), else the name's guess ([S-240]).
- **[S-4472]** Events, not polling, where Windows gives them: device watchers on the paired Classic
  and LE devices (their connection), on the containers that carry a level, and on the device nodes
  of the connected Bluetooth containers (rebuilt as that set changes), and the game controllers
  arriving and leaving. Only what comes after a watcher's first enumeration asks for a read; such a
  read takes what Windows holds and keeps the GATT levels of the last pass for devices still connected.
  Reads are single-flight: one asked for while one is out follows it.
- **[S-4473]** What Windows sends no event for (a GATT level, a controller's report) is read again
  every 2 minutes on the shared ticker while a widget watches, and on Refresh. The last widget
  letting go stops the watchers and cancels a read that is out.
- **[S-4474]** **One Bluetooth inventory** (audit phase 8): the paired Bluetooth devices are the host's one pass
  (`IWidgetHost.Bluetooth`, `BluetoothDeviceService` over `BluetoothInventory`, beside `DeviceBatteryInventory`),
  shared by every Bluetooth widget, single-flight on the pool, every 30 seconds while one watches and on Refresh; the LE
  signal scan only while some widget shows the signal. It reads no battery of its own: a connected device's battery is
  the one battery inventory's reading of its device container ([S-4470], the most trusted source's,
  `BluetoothReadings.Batteries`), so the Bluetooth list and Device batteries say one level. The pass's names are the
  radio's, raw; the widget's rules name and order them ([S-1254]). Needs a live pass with real radios.

## CPU

- [S-1140], [S-6311], [S-6312], [S-6313], [S-6317]: moved with the CPU widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Cpu/`).
- **[S-6314]** **Gauge** (CPU, memory, GPU): the reading inside the shared gauge ([S-6302]).
- The original's per-core grid went with the CPU cores widget ([S-17479]).

## Disk and ping

Package P2 of the system audit. Like every meter they show the label, the reading and the history only ([S-1762]).

- **[S-1160]** Disk reports on one `Drive` (a root, `C:\`; empty = the system drive). Load repairs it
  to its root and drops anything that is not a drive letter, logged. Changing the drive clears the
  chart (original [S-22]). The menu offers "System drive (C:)" and every drive Windows lists;
  a chosen drive that has been removed stays offered as "not connected".
- **[S-1161]** The header title names the drive as Explorer does ("System (C:)", "Local Disk (D:)", "USB Drive (E:)"),
  "C:" for a drive the walk did not list, "All drives" for every drive. The header is the only place the meter names
  its drive (user requirement): the card's body is the rate and its history (or the Bars rows), with no drive token
  beside or under the rate at any size or style. With the header switched off, the reading's tooltip carries the same
  title. The rate is at the step, column and place every meter's reading is at that tier ([S-3860], Memory's
  percentage).
- **[S-1162]** Read and write rates are per drive from one shared PDH query
  (`\LogicalDisk(*)\Disk Read|Write Bytes/sec`, matched by letter ignoring case; `_Total` and folder
  mounts left out). A drive the counters do not list has no rate, never the system total (original
  themia-releases#49). The query is held while the hub's disk feed lives and closed with it ([S-2505]). Volumes and labels are the drive service's walk ([S-4655]: every 30 s and on a device change, original [S-21]), held by the hub's disk sources.
- **[S-1163]** **The chart is disk I/O, never space** (user requirement). All drives is the sum of
  the letter instances, never `_Total` too. The history is on by default.
- **[S-1820]** **The disk reading is throughput, never space** (user requirement: the disk widget
  shows disk I/O, not the storage space): reads and writes together per second
  (`DiskRates.Total`), formatted as a rate ("12 MB/s", `Formatting.Rate`), and the chart is that
  same total, one series; its points carry the writes as their second value, which the Disk read and
  Disk write widgets draw from (the Disk module's [S-1164], [S-1165]). Space used, free space and a drive pressure colour are neither read nor
  shown. A sample is a rate, a wait (the counters' first collection lists nothing: a dimmed "--"
  and no point on the chart, never a 0), a missing drive (dimmed "--", "C: unavailable" on hover)
  or no counters ("unavailable") — `DiskRules.Read`.
- **[S-1821]** The throughput chart's top is the window's peak rounded up to a doubling of 1 MB/s
  (`ChartScale.Doubling`, `DiskRules.Scale`): background writes of a few hundred KB/s stay low on
  the chart instead of filling it, a copy keeps headroom, and the top only moves when the peak
  crosses a doubling.
- **[S-1822]** One setting says whose throughput: `Scope` = one drive (`Drive`, empty = the system drive) or all
  drives. Changing it clears the chart. Load repairs an unknown scope to one drive, loudly.
- [S-1166], [S-1168]: moved with the Disk widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Disk/`).
- **[S-1170]** Ping status: Checking… until the first probe returns, then Online / Offline from the
  last probe. Offline is the header's problem glyph (the caution warning, [S-6710]) at its right, its
  tooltip saying it in words; Online and Checking show nothing there (no success green, [S-6706]); a
  dimmed reading's tooltip says it too.
- **[S-1172]** The ping chart is latency against the window's slowest answer (floor 1 ms); an
  unanswered probe is a dimmed "--" that plots on the baseline. Online draws the chart in the accent,
  offline in the critical role ([S-1123]).
- [S-1174], [S-1175]: moved with the Ping widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Ping/`).

Not ported / different: several ping hosts (the original had one); several drives in one tile, the
drives list, IOPS, the volume line and ping's jitter / loss / range ([S-1762]); a coloured latency
number (S-432: pressure never colours the reading).

## Battery and network

Package SYS-P3. Both meters are modules (`src/Widgets/Themia.Widget.Battery`, `.Network`, their
`SPEC.md`); the rules are the SDK's (`BatteryRules`, `NetworkRules`, tests in
`BatteryNetworkTests`). Like every meter they show the label, the reading and the history only
([S-1762]).

- **[S-1180]** Battery: charge from `GetSystemPowerStatus`; charging is the `BatteryFlag` charging bit,
  not the plug. The no-battery decision is `BatteryRules.Read`'s (bit 7 of a known flag with no
  usable percentage; 255 is "unknown", not "none"); a machine with no battery shows an empty state.
- **[S-1187]** The battery's glyph is the Segoe Fluent battery filled to the nearest tenth, with a bolt while charging
  (`BatteryRules`). A meter's reading leads with no glyph of its kind any more: its card names it ([S-20959]).
- **[S-1190]** Network throughput is per adapter (`ThroughputTracker`): a counter that falls is that
  adapter's reset (reads 0 once, re-baselines) and no longer zeroes every other adapter's traffic;
  a new adapter starts from a baseline. Read by the hub once per tick for every tile ([S-2501]).
- [S-1191]: moved with the Network widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Network/`).
- **[S-1192]** Counted adapters: up, not loopback/tunnel, not a packet-capture mirror (name or
  description contains "pcap packet driver"; the standalone Npcap Loopback Adapter is kept), and not
  an NDIS filter binding listed as its own adapter ("WiFi-QoS Packet Scheduler-0000": another
  adapter's name, "-", a filter, "-NNNN"), each of which re-reports its adapter's counters — on the
  dev machine seven of them multiplied the reading sevenfold, a bug the first port had too.
- Not ported / different: the battery's status line, health, rate, cycles, capacity list and the
  network's connection, addresses, public IP, session totals and adapters list ([S-1762]); RX green /
  TX accent colours (the chart's two-series styling is the framework's).

### The network, disk, battery and ping styles

Styles ([S-6000]) of the I/O meters. The picture styles (the battery, the signal bars, the
ring, the disk's bars) retired 2026-12-09 (WR-28). The hub, the series and their history are the same in every style.

- [S-6270]: moved with the Network widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Network/`).
- [S-6272]: moved with the Battery widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Battery/`).

## System data hub (SYS-HUB)

Every system widget — the meters (CPU, memory, disk, network, battery, ping), the GPU tile and the
detail widgets — reads through one hub that lives as long as the app. Owning files:
`Themia.App/Services/SystemData/*` (`SystemHub*.cs`, `ThisPc*.cs` (this PC's sources), `SeriesProjections.cs`, `HubSource.cs` (with `SystemMachine`), `SampleMachine.cs` ([S-1931]), `WatchSlot.cs`),
Core `Themia.Core/SystemData/*` (`FeedKey`, `SystemCadence`, `FeedTable`, `SystemInterests`, `SampleRing`, `SeriesPoint`).
Tests `SystemDataHubTests` (`S25xx_`).

- **[S-2500]** One hub, `AppServices.System` (a widget reaches it as `IWidgetHost.System`, [S-6913]), made by the host on the shared ticker and closed with it
  (a debug render makes its own). A view watches in Attach (a parked view watches nothing, [S-1881])
  and lets go in Detach; no view reads a counter, walks a list or sends a probe. The samplers
  (`SystemMetrics`, `MemoryCounters`, `PerformanceInfo`, `ProcessorInfo`, `ProcessList`, `DiskMetrics`,
  `NetworkThroughput`, `LocalAddresses`, `PublicAddress`, `BatteryDevice`, `GpuSampler`,
  `NetworkMetrics.PingAsync`) are read by the hub alone, so none keeps a same-tick cache of its own.
- **[S-2501]** A source (`SystemSource`; the ping source per host) is read **once per tick**,
  however many widgets show it, and every delta (CPU load, throughput, process shares) has exactly one
  reader. Sources are read in `SystemSource` order, so whatever a widget combines comes first: CPU
  details' load and counts before the processor, network details' addresses before the throughput,
  the battery's charge before the pack.
- **[S-2502]** A feed is a source and a target (the ping host, trimmed and lower-cased; empty otherwise,
  `FeedKey`); there is no cadence in it. Every widget asking for one key shares one feed and one history.
- **[S-24830]** **One refresh interval for all system widgets** (owner, 2026-12-31, WR-236: "add a global refresh interval to the widget settings
  that sets the refresh interval for all system widgets"): **Refresh** on the page of every widget that reads this PC's figures, marked "All system
  widgets" ([S-20660], [S-20661]): every 1, 2, 5, 10, 15, 30 or 60 seconds (`UpdateCadence.SecondSteps`, `HostCadences.System`, stored in seconds
  under `refresh.system`), 1 by default. What is read less often by itself (a ping, the battery pack, the process list) keeps its least; its slider starts at 5 seconds
  (at 2 the hub wakes each second for it, and reads the others every second time). A time span is offered only with two updates in it, and one stored that is shorter is
  drawn as the shortest there is. The internet's address of this PC does not follow it. A figure
  that is a difference of two reads has its second read a second after the first, whatever the interval. A change is heard at once, with no relayout,
  and a history already kept is spaced anew (`SeriesHistory.Spaced`), so an hour stays an hour on every graph. Tests `SystemDataHubTests.S24830_`,
  `RefreshLineTests.S24830_`.
- **[S-24883]** **Refresh is one for all at once** (owner, 2026-12-31: "the refresh every x seconds when changing does not properly update immediately for all selected widgets"): the line over several
  selected widgets offers what the hub reads, not what the first of them can (a ping alone starts at five seconds); and with a change every feed hands out what it last read again (`Feed.Again`), so every graph is laid for
  the new interval at once, not at its next reading. Tests `SharedRowLinesTests.S24883_`.
- **[S-2503]** **One cadence for every system figure** (`SystemCadence`), [S-24830]'s: the hub holds one
  ticker subscription, every second by default, while any feed is open, and a source is read when its own period
  index moves on. CPU, memory, disk activity and space, network, addresses, the battery's
  charge and GPU are read every second by default, so every tile on the desktop moves on the same second (a ping,
  the battery pack and the process list every fifth, on the same boundaries: [S-2512], [S-2514], [S-24310]). A new feed is read at once.
- **[S-24310]** **The process list is read every 5 s** (owner, 2026-12-26, asked how often it should refresh: "every 5 seconds";
  `SystemCadence.ProcessesSeconds`): the list widget and the busiest programs on the CPU and memory cards, for they share one read ([S-2501]). Windows
  writes down every process and thread of the PC for each. The first read knows no program's share, so the second follows a tick later
  (`SystemCadence.Measures`); End task and Retry read at once, and so does a list that comes into sight again ([S-23907]).
- **[S-2504]** A charted series (a feed plus an instance: a drive root or `*`, an adapter's position)
  keeps its history in the hub, in a ring of `SeriesHistory.Capacity(source)` points: the longest
  span offered (1 h) at the source's spacing, 3600 points, 720 for a ping (at least the widest
  statistics window). A view built again — a view switch, edit mode, a display change — loads the history and the newest reading at once; a longer span shows the longer
  history at once; a different drive or host is a different series with its own history. The point is
  the chart's terms (`MeterSample.Of`): a fraction, or the value on a window-scaled chart; an
  unanswered probe plots on the baseline but is no answer for statistics.
- **[S-2505]** A feed lives while the state **wants** it ([S-2513]) or a watch **holds** it (a render, a
  preview; `FeedTable`), and is dropped the moment it has neither, with its history: its source closed
  (its PDH query, GPU session, process buffer or address lease given back, a probe out cancelled). There
  is no linger: a widget still in some view is still wanted. A series nothing wants or watches (the
  drive a meter no longer shows) is dropped with its history.
- **[S-2506]** A watch never calls back from inside the call that makes it: the view reads the newest
  value and the history off the watch, and every later read arrives through its callback on the UI
  thread. A callback that throws is logged and reported to that widget's card ([S-891]), and the
  other widgets still get the reading; the hub's own ticker subscription is outside any card's fault
  scope (`Ticker.SubscribeUnscoped`).
- **[S-2507]** A source that takes a while (GPU on the pool, ping) has one read out at a time; a due
  tick while it is out is served by its answer, so a slow host updates more slowly instead of
  stacking probes, and an answer for a closed source is dropped.
- **[S-24691]** **What one tick reads is drawn once** (owner, 2026-12-27, asked whether to look for more processor savings: "Yes, go on"). The network and the
  graphics card are read off the UI thread, and their answers came some 15 ms after everything else the tick draws: a second picture of the desktop, every
  second. They are begun 60 ms before the tick now (`TickSchedule.Lead`, `Ticker.Leads`, `HubSource.Leads`) and the answer is kept for it
  (`EarlyReading`). Nothing waits for them: an answer that comes after the tick is shown as it comes, and one whose tick never came is dropped after a second.
  The wake before the tick is there only while such a source is open, and a late one never skips the tick.
  Two full desktops with music playing ([S-23901]): 2.3 pictures a second, now 1.3; some 7 % less processor time (three pairs of runs: 10, 6 and 4 %).
- **[S-2508]** Ping: one prober per host, shared by every ping meter and ping statistics widget on it
  (one history); its transitions are logged once per prober.
- **[S-2509]** Event-driven where Windows says so: a power event (battery status, power supply,
  charge) re-reads the battery feeds at once; an address change marks the local and public addresses
  stale and re-reads them and the throughput. The hub listens only while such a source is open.
  These reads update the reading and add no chart point. The battery pack is asked only while Windows
  says there is a battery ([S-2423]).
- **[S-2510]** Refresh (ping) reads the source now and adds a point to its history: a probe
  asked for is a probe made.
- **[S-2511]** The switch check ([S-1883]) prints the hub's feeds, the feeds the state wants and the
  series kept (and the gallery's sources, lingering sources and decoded pictures, [S-3413]); the hub's
  one ticker subscription does not count against the live widgets.
- **[S-2512]** A ping probes every fifth tick (`SystemCadence.PingSeconds`, 5 s): a probe is a packet to
  somebody else's host, and one a second for the app's life is not a desktop's business. It lands on
  the same second boundaries as every other read, and its history points are five seconds apart.
- **[S-2513]** What the hub reads is the needs of **every system widget in every view**, shown or not
  (`SystemInterests.From(state)`, recomputed on every state change and passed only when it changed),
  from app start, as the sync services do for accounts and the web ([S-2608]). A view switched to finds
  its charts with their history and its details already read; nothing starts when a widget is first
  looked at. A widget's view watches through the same rule (`SystemInterests.For`). The public address
  is wanted only by a details widget with it switched on ([S-2417]). The cost is bounded by what the
  views hold, and the hub's ticker stops with the desktop. One thing waits for a widget on screen:
  the NVIDIA library a GPU widget's load comes from ([S-437]).
- **[S-2514]** The battery pack (what the battery class driver reports: capacities, rate, voltage,
  temperature, cycles, chemistry, maker; read only by Battery details, [S-2423]) is asked every fifth
  tick (`SystemCadence.BatteryPackSeconds`, 5 s) and at once on each of Windows' power events
  ([S-2509]: the charge moved a step, the supply or the status changed), not every second (CPU audit
  2026-10-26: a round of IOCTLs to the firmware sixty times a minute). An ask reads the battery's tag,
  its temperature and its status; its information and maker (`BatteryFactCache`) only for a tag not
  read before (a battery put in, another one in the bay), after a power event and after the device
  list's own refresh (once a minute), so a full-charge capacity or a cycle count is never older than
  that. Windows has no event for the rate, so the rate a tile shows is at most five seconds old.

## System atoms (SYS-ATOMS)

Owner's decision 2026-11-12 (Widget sizing (SIZE), [S-2438]): the system readings are split into small widgets (atoms)
that each show one part at a fixed content, composed side by side or in a group; the old big cards come back only as
ready-made groups ([S-2470]). Shared code (one path, so atoms of one subject read the same source and agree to the
digit): `MeterFeed` and `MeterSource` (non-visual; each widget's own view is a card of its size, [S-20959]) and
`MeterPlan` (a pressure's role), `MeterMenuLines`; config `MeterConfig`. A fact is a single metric of its own (METRICS,
[S-14604]). Tests: each atom's module tests.

- **[S-11000]** **A subject's atoms.** Each of CPU, memory, GPU, disk, network, ping and battery is
  its **reading** (the kind id stays: `cpu`, `memory`, ...), its **history** (the reading's own Graph below and Graph
  behind styles, [S-17603]; the ping's its metric's graph, [S-14713]; the old single metrics `cpuLoad`, `memoryInUse`,
  `gpuLoad`, `driveActivity` and `batteryCharge` retired 2026-12-11, WR-58), and where it had details its **facts**, a single metric each (`cpuSpeed`, ..., [S-14604]); extra atom: network
  adapters (the CPU cores and GPU engines atoms are gone, [S-17479], [S-17471]). Every atom of a subject reads the subject's one series or feed from the hub ([S-2504]).
  Inside its range an atom shows the same parts, nothing appearing with size ([S-11800]).
- **[S-18900]** **A reading's title names the thing it reads** (WR-77, owner 2026-12-11: "the disk widget should show the disk
  name (C:) after the Disk title in brackets"; "generally speaking apply the pattern: Disk (C:/) / Metric1 12B/s - Metric2
  15B/s - etc..."): an item of a system reading (and the gauge's name line, which is the same title) is its kind's name and,
  where the widget is about one chosen thing among several, that thing in brackets after it through one format key the
  languages order (`shell.items.titleOf`, `ReadingTexts.Title`, `MeterSource.Thing`, `MeterSource.ReadingTitle`): the disk's
  drive as Windows writes it "Disk (C:)" (every drive together "Disk (All drives)"), a chosen network adapter "Network
  (Wi-Fi)" (Automatic: none), a ping's host "Ping (1.1.1.1)", a GPU only where the PC has more than one adapter, by its short
  name "GPU (RTX 4070)"; nothing in brackets where there is one such thing (CPU, Memory). This names what a Header may name
  once over its group ([S-12800]); WR-77 is newer and wins for these items. Tests `ReadingTextsTests.S18900_`.
- **[S-18901]** **A reading's subtitle is its live values** (WR-77: "for the gpu widget it should not show the static gpu name
  as description. it should show values there."): the kind's most telling secondary readings from what its source reads
  already (no new sampler, no faster polling), joined by the family's separator " · " (`ReadingTexts.Values`, as every item's
  subtitle joins its parts; one not read is left off), never a static name; the item's value at its end stays what it is. The
  item's least width stays its texts' start ([S-16637]: past it the line is cut with its ellipsis). A reading not there keeps
  its face (WR-10): its name and "--" with why in the subtitle's place. Each kind's values are its module's SPEC. Tests
  `ReadingTextsTests.S18901_`.
- **[S-17841]** **A reading's unit at the value's size** (WR-21, owner 2026-12-09: "the unit should be shown in the
  same font size as the value itself"): a meter's reading in every look that draws it (the item's value block draws it
  so too) draws its unit on the value's line at the value's size, regular and secondary, as the item's value block does
  ([S-17730]), measured so (`ReadoutText.UnitAtValue`, `ReadoutRules.UnitSize`). Such a unit is the value's line and
  never gives way before it.
- **[S-17862]** **No shared meter view** (owner, 2026-12-09: "the metric view should be removed as it does not fit into
  our concept. (the features of it should be moved into the individual widgets)"): each meter widget (CPU, memory, GPU,
  the disks, the networks, ping) states its reading's facts in its project (`MeterSource`, the kind's non-visual
  rules); the shared plumbing is non-visual (`MeterFeed`: the hub series watched, absent and waiting, the stand-in
  history, the view links, the hover light) and lays nothing out.
- **[S-17860]** **The gauge is an arc a card draws, not a card** (owner, 2026-12-09: "gauge style should be its own
  base"; WR-171, 2026-12-23: the bases go but for the lists): the 240-degree arc ([S-6302]) with its value arc at a
  share of the sweep (0..1; none: the empty track, WR-10) and its optional segments ([S-18660]). The meters' card draws
  it (`MeterArchView`); the value, its unit and its name are the card's.
- **[S-17861]** **The arc's geometry** (`GaugeLayout`, pure): from lower left (150 degrees clockwise from three o'clock) over the top to
  lower right, open 120 at its foot, the stroke the family's track; as tall as from its top to its two ends' feet. Its own
  sizing, its text block and its parts went 2026-12-24 ([S-17860]). Tests `GaugeBaseTests.S17861_`.
- **[S-20722]** *(Replaced 2026-12-23 by [S-20728].)*
- **[S-18660]** **The gauge's segments, an optional part** (owner, 2026-12-09, WR-36: "i like the 240 deg one. the text should be more centered though. now the arcs should also have the option to have segments, those segments should for example show the air quality segments, they are optional though and can also be colored. there should not be a second text line like the air quality uses for the "Fair" word"): a card may
  give the arc a list of segments (`GaugeSegment`: a range of the share, from..to inside 0..1, and
  an optional colour role, none the neutral track), in order and none overlapping the next (touching is fine;
  `GaugeSegments.Checked`, anything else throws: the widget's bug). A stretch they leave open is the neutral track
  (`GaugeSegments.Whole`): the track is always the whole arc. None given: the plain track. Optional for the widget that
  fills the base, never a user's setting. Tests `GaugeBaseTests.S18660_`.
- **[S-18661]** **How segments are drawn and coloured** (owner, 2026-12-09, WR-37: "or for cpu you should have a
  critical section like the last 5% or so. same for other metrics. the color of the gauge should then change to show
  the color of the segment the value is currently in."): the track is drawn in its segments (`GaugeSegments.Track`), a
  neutral one in the Track role, a coloured one in its role at 0.4 (`GaugeLayout.SegmentTone`: the scale reads without
  shouting, the value arc is the loud part), a gap of 2 between two (`GaugeLayout.Gap`) rounded to whole device pixels
  at the scale the face is drawn at, never under one, the segments' ends flat there and round at the arc's own two
  ends. Until 2026-12-10 the whole value arc took the colour of the segment the value is in; [S-18663] changed it.
  Tests `GaugeBaseTests.S18661_`.
- **[S-18663]** **The segments always show, the value in each segment's own colour** (owner, 2026-12-10, WR-43: "the
  gauge should always show the segments, when the value is over the segment value as well."; "the gauge should only
  show inside of the segment with the given color, not all of the segements in the max segment color."): the value's
  arc is drawn in the track's own stretches up to the share (`GaugeSegments.Value`), each in its segment's colour at
  full strength (the accent on a neutral one and without segments), cut by the same gaps as the track, so a usage gauge
  at 97 % is the accent to 70 %, Caution to 90 % and Critical to the value; round at the arc's start and at the value,
  flat at the gaps; a value on a boundary or in a gap fills the lower segment whole and nothing of the upper. A role
  the fill states colours every stretch (a thing not here: disabled; a kind's own pressure without segments). The air
  index states none: its value is drawn over each band in that band's colour. Tests `GaugeBaseTests.S18663_`.
- **[S-19681]** **A value takes its warning's colour** (owner, 2026-12-16, WR-100: "also show the value in the gauge
  color if it is in a special segment like the yellow or red segment. dont show it in primary color when it is in the
  normal range"): Caution and Critical are the warnings (`GaugeSegments.Warns`), never the accent. An item's reading
  takes its bar's (`ItemRows`), a meter's figure its pressure's ([S-20955]), the air index's its band's. The arc stays
  as WR-43 has it. Debug renders: `--state caution` puts a usage meter at 80 %. Tests `GaugeBaseTests.S19681_`,
  `AirQualityTests.S5104_`.
- **[S-18662]** **A meter's critical section is its pressure** (WR-37): the CPU's, the memory's and the GPU's gauges have
  the segments of their pressure (`MeterSource.Sections`, `MeterPressures.Sections`): neutral to 70 %, Caution from 70 %
  to 90 %, Critical from 90 % to the end, the thresholds the item style's bar already turns at ([S-1123],
  `MeterPressures.UsageCaution`, `UsageCritical`; one rule, the GPU's own copy of it gone): the owner's "last 5% or so"
  is the last tenth, where the loads already turned red, and the Caution section stands before it because the kinds
  have one. The gauge's share is the reading as it reads (whole percent, `MeterPressures.AsRead`), so its segment is the
  one its pressure says at every reading; the value is drawn in each section's colour ([S-18663]; no role stated while the reading is there).
  A kind without thresholds (the disk, the network, ping) has none and keeps its own role. Debug renders: `--state
  critical` puts such a kind at 97 %. Tests `MeterFrameworkTests.S18662_`.
- **[S-11008]** **A list** (top processes, network adapters, removable drives, device batteries) keeps
  the header and stands the kind's rows (`IKitRows`), as many as its card reaches seen, the rest scrolling inside them ([S-2440]).
- **[S-11090]** **The groups of the old cards** (`ReadyMadeGroups`, home: the subject's family): each
  old card is a group of its atoms, touching, the first with the header, the others headerless, about
  as wide as the old card and tighter, each history the reading's own Graph below (one widget, 120 tall, [S-17603];
  owner, 2026-12-11, WR-58: the old single metrics that drew it under the reading are gone, "only remove the ones that
  have a replacement implemented already"; no group shows a reading twice) or the ping's metric drawing Line ([S-14713],
  64 tall, 200 wide at least: a metric's least width; a reading the item's 60, [S-17190]): **CPU details** (`cpu` 240 × 60 over its four metrics, [S-14607]),
  **Memory details** (`memory` over three metrics, 260 wide),
  **GPU details** (`gpu` over its four metrics, 260 wide),
  **Network** (`network` over the Download widget in Graph below, `networkDownload`, [S-1194], 344 wide),
  **Network details** (`network` over its four metrics over `networkAdapters` of two device items, 344 wide),
  **Ping** (`ping` over `pingAverage`, 260 wide), **Ping details** (`ping` over its four metrics), **Battery details** (`battery` over its four metrics), **Drive**
  (`drive` over its four metrics, 260 wide). A reading alone is no group ([S-2472]): it is its widget.

## System details (SYS-DETAILS)

*Split into atoms (2026-11-12, [S-11007], [S-11008]), and the facts into single metrics (2026-11-20, [S-14604]): each
detail fact is a widget of its own (`cpuSpeed`, `memoryAvailable`, ...), Top processes and Network adapters lists on
the item base ([S-9701], [S-17472]). The ladder lines below ([S-2400]'s "shows more as it grows", [S-2402]) hold for no
kind of this section any more.*

The details the original's meters showed, back as their own placeable widgets; the meters themselves stay label,
reading and history ([S-1762]). Seven kinds, each in its meter's family of the add menu ([S-3511]): CPU details, Memory
details, Top processes, Network details, Battery details, Ping statistics, GPU details. The facts of one subject are
the kinds of one module project (`src/Widgets/Themia.Widget.<Kind>Facts`), `.TopProcesses` its own; rules in the SDK
(`DetailSheet`, `CpuDetailRules`, `MemoryDetailRules`, `ProcessTable`, `NetworkDetailRules`, `BatteryDetailRules`,
`GpuDetailRules`; the ping window's `PingWindow` is the ping facts module's). Tests `SystemDetailsTests` (`S24xx_`).
Shared strings in `Locales/widgets-details`.

- **[S-2400]** A detail widget is a hero (its main figure), a caption saying what it is of, facts in
  priority order and, for some kinds, a list. No "which facts" settings: the tile shows more as it grows.
  Every source is Win32, PDH, `NtQuerySystemInformation`, DXGI, D3DKMT or a battery IOCTL: no WMI, no
  `PerformanceCounter`, no driver, no admin rights. Every figure is a hub feed ([S-2500]), watched in `Attach` and let go in
  `Detach` ([S-1881]); a parked widget holds none.
- **[S-2401]** A detail widget reads on the hub's one cadence ([S-2503], [S-24830]); no detail config has a cadence
  of its own and a stored `intervalSeconds` is not read.
- **[S-2403]** A fact Windows does not report on this machine is left out, never "--"; a fact that can be
  read but is not available right now (a lost probe) is a dimmed "--". A thing that is not on the machine
  (no battery, no adapter) is its facts, each "--", dimmed ([S-1942]). Why the hero is dimmed is its tooltip.
- **[S-2404]** A list is the family's list rows ([S-6711]: a 16 lead, the name primary, its figure
  secondary at the end; a second figure on the second line and a detail on the third, as the row's
  lines allow, [S-6712]) in a scroller of whole rows with the foot fade ([S-1281]) and the row's focus
  ring (stroke 2, the accent) walked by the keyboard lease ([S-800], `ListKeys`): Up/Down, Page,
  Home/End, Escape; Enter opens where a row opens. The ring stays on its row's key across reads. Only
  a list on screen wants keys.
- **[S-2405]** CPU details: the effective clock as the hero, "23% utilization" (the CPU meter's own shared
  read) under it; base speed, cores (`GetLogicalProcessorInformationEx`), logical processors, processes,
  threads, handles (`GetPerformanceInfo`), up time, the thermal zone. The header's label ([S-2260]) names the processor from
  the registry, without vendor and generation noise ("Core i9-12900K").
- **[S-2406]** The clock is the base clock times `\Processor Information(_Total)\% Processor Performance`
  (Task Manager's figure, past 100 % under turbo); without the counter the reported clock stands in.
- **[S-2407]** Without a temperature tool's reading ([S-2434]) the temperature is the hottest ACPI thermal
  zone (`\Thermal Zone Information(*)\Temperature`), labelled "Thermal zone" because it is the board's
  zone, not the package; 1–150 °C or left out. Many desktop boards expose none (issue 95).
- **[S-2434]** The temperature's sources, in order: Core Temp's shared memory ([S-2435]), HWiNFO's
  ([S-2436]), LibreHardwareMonitor ([S-24329]), OpenHardwareMonitor ([S-24832]), the thermal zone ([S-2407]); nothing found is no temperature fact. The reading carries its
  source (`CpuTemperature`), and the fact is labelled "CPU package" for a tool's reading, "Thermal zone"
  for the zone. A mapping is opened read-only on the processor source's own tick and closed before
  its copy is parsed (`CpuSensorMemory`, pure): no handle is held between reads (it would outlive the
  tool and freeze its last figures), no faster retry, the tools' mutexes are not taken. The copy is
  what the layout or header claims and never past the view (`VirtualQuery`); a short, foreign or
  absurd memory is logged once per fault and skipped, a tool with no reading yet is simply absent.
- **[S-2435]** Core Temp: `CoreTempMappingObjectEx`, else the older `CoreTempMappingObject` (the same
  prefix, 4-byte packing, alcpu.com/CoreTemp/developers.html). The hottest core of every CPU
  (`fTemp[cpu × uiCoreCnt + core]`, counts at most 256 cores, 128 CPUs); `ucFahrenheit` is converted,
  `ucDeltaToTjMax` is subtracted from that CPU's `uiTjMax`; both at once is refused (the TjMax unit is
  undocumented). 1–150 °C or left out.
- **[S-2436]** HWiNFO: `Global\HWiNFO_SENS_SM2` (hwisenssm2.h, packed). Only while HWiNFO's "Shared
  Memory Support" is on, which is off by default and in the free version switches itself off after
  12 hours (HWiNFO writes "DEAD" into the signature: absent, not corrupt). A temperature reading
  (`SENSOR_TYPE_TEMP`) whose English label (`szLabelOrig`, whatever the user renamed it to) is, best
  first, "CPU Package", "CPU (Tctl/Tdie)", "CPU (Tdie)", "CPU Die (average)", "CPU (Tctl)", "Core Max";
  the hottest of the best label present (two sockets); the unit (UTF-8 in layout 2, else ANSI) ending
  in F is converted. A board's "CPU" zone is not one. Signature "HWiS", at most 65 536 elements and
  64 MB, elements no smaller than their version-1 layout, arrays after the header.
- **[S-24329]** LibreHardwareMonitor: its own web server on this PC, `127.0.0.1:8085`, off until its user turns on Options ›
  Remote web server › Run (reported: a temperature widget that says nothing on most PCs). `/data.json` is asked once, to find
  the processor's sensor (`/intelcpu/` or `/amdcpu/`; best first "CPU Package", "Core (Tctl/Tdie)", "Core (Tdie)", "Core (Tctl)",
  "CPU Cores", "Core Max"), then that sensor alone (`/Sensor?action=Get`, always °C). Asked only when Core Temp and HWiNFO
  have nothing, on the processor source's own tick, one request at a time, never waited for; without an answer again after
  30 s; a reading older than the interval ([S-24830]) and 9 s is none. Another port, a password or a single network address in its settings is not read.
- **[S-24832]** OpenHardwareMonitor (owner, 2026-12-31: "read openhardwaremonitor again"): its own web server, the same address and, like
  LibreHardwareMonitor's, off until its user turns on Options › Remote Web Server › Run; its WMI is not read (no WMI, `CLAUDE.md`). Its `/data.json`
  names no sensor by an id and offers none alone, so the list itself is the reading (`CpuSensorWeb.Named`): under a processor (picture `cpu.png`), among
  its temperatures, "CPU Package", else "CPU Tctl", else the hottest of them. A value is read as the program writes it, with a comma or a point, in °C
  or °F; 1–150 °C or left out. The whole list is asked for every 5 s at the most. Tests `CpuSensorWebTests.S24832_`.
- **[S-2408]** Memory details: in use as the hero, "41% of 64 GB"; available, committed (of the commit
  limit), cached, paged pool, non-paged pool (`GetPerformanceInfo`), page file.
- **[S-2409]** The page file is `NtQuerySystemInformation(SystemPageFileInformation)`, every file summed
  ("None" without one); the chain is walked defensively and never past the buffer.
- **[S-2410]** Top processes: one `NtQuerySystemInformation(SystemProcessInformation)` snapshot (no
  per-process handle, so elevated and protected processes are counted), parsed in Core; memory is the
  private working set (Task Manager's column). One hub read per due tick for every list ([S-2501]). The pinned buffer goes with the last list. The idle process is left out.
  A new widget: the removed process list ([S-1902]) stays removed.
- **[S-2433]** Every process item leads with its program's icon ([S-9702]: the item's own lead, `ItemLead.Key` its path), as Task Manager's does: the executable's
  path (`QueryFullProcessImageName` on a limited handle) is asked once per process, pid and start time
  (`ProcessPathCache`, shared by every list; an exited process is forgotten, one Windows will not open
  is remembered as having none: a system process is drawn by its image in System32, as Task Manager does), and the icon once per path and pixel size (`AppIcons`, the shell's
  icon at the lead's side times the display scale; a packaged app's package logo). A group takes its
  oldest member's. An item without an icon, or before it is extracted, shows the program glyph.
- **[S-2437]** End task (issue 197): a process item's right-click menu (and the Menu key's) ends what the
  item stands for, as Task Manager's End task does: grouped, every process of that program; one row per
  process, that process (its key is the name and the pid, `ProcessTable.RowKey`, so two "svchost" rows
  are two rows; `ProcessTable.Members`). Only in that menu, never a button on the row. The host
  (`ProcessControl`, `ProcessEnding`) opens the process to terminate it and ends it only while its pid
  still names the process the list read (its start time), so a pid Windows has handed on is never
  ended. Themia runs unelevated: a protected, elevated or system process refuses, and a notice says
  Windows would not let it be ended; the list reads again at once. Themia's own item, an item whose processes
  have gone and a render's items have no End task (`TopProcessesRules.Ends`), and then no menu of their own: a
  right-click is the card's menu.
- **[S-2411]** `SortBy`: processor (default) or memory; ties by the other figure, then name.
- **[S-2412]** A new card stands five processes ([S-11008]) and its size decides how many are seen ([S-19929]: no Rows setting since 2026-12-22); every process is in the list, the rest scroll inside it. The old `MaxRows` ceiling and its "Fit" are gone.
- **[S-2413]** `GroupByName` (on): every process of one image name is one row, figures added, the count
  after the name ("brave (26)").
- **[S-2414]** A share is processor time over wall time over the logical processors (the CPU meter's
  scale). A process first seen reads 0; a pid with another start time is another process and starts over.
  *("From 280 px a row shows the other figure beside the ranked one" retired 2026-12-11: owner, 2026-12-11, WR-57: "the top processes dont have our standardized looks yet. they just have a density selector which does not do anything. they should also have the different styles as well. possibly not even a density selector"; the other
  figure is the item's subtitle, [S-9702].)*
- **[S-2415]** Network details, laid out as Task Manager's Wi-Fi/Ethernet page: download as the hero,
  captioned with the connection it comes over ("Download over Wi-Fi", the busiest adapter); then upload,
  the busiest adapter's local address, received and sent since Themia started, its link speed
  ("866.7 Mbps", "1 Gbps", as Settings writes it) and the public address when asked for, most wanted
  first, so a small tile keeps the rates; from the network meter's own shared reader ([S-1190]), so
  the counted adapters are the meter's ([S-1192]).
- **[S-2416]** One list row per counted adapter that has an address or has moved data this session
  (an idle virtual adapter, Wi-Fi Direct's "Local Area Connection* 10", still counts in the totals but
  gets no row), busiest first: its kind's icon (Wi-Fi, cable, cellular, other: `NetworkRules.MediumOf`
  the interface type), its name, "↓ x" at the right ("↑ y" beside it from 280 px), and its address and
  link speed under it. No adapter is "No connection".
- [S-2417]: moved with the Network details widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.NetworkDetails/`).
- **[S-2418]** The answer is shown only when it is one IPv4 or IPv6 address; it is trusted 10 minutes and
  asked again at once after the machine's addresses change. A failure is logged without the body.
- **[S-2419]** An adapter's local address is its first IPv4 that is not link-local, else its first global
  IPv6; re-walked at most every minute, or when Windows says the addresses changed.
- **[S-2420]**..**[S-2422]** *(Retired with Disk space, [S-6275]: Drive is one drive's card in a bar or a ring.)*
- **[S-2423]** Battery details: the charge and status from `GetSystemPowerStatus` (the meter's source);
  the rest from the battery class driver (`SetupDi` + `IOCTL_BATTERY_QUERY_TAG/_INFORMATION/_STATUS`),
  every battery summed, devices re-listed once a minute, one hub read per due tick (every five seconds
  and on a power event, [S-2514]); asked only when Windows says there is a battery.
- **[S-2424]** `BATTERY_INFORMATION` and `BATTERY_STATUS` are parsed in Core: all-ones and zero are
  unknown, the chemistry code becomes a word, the temperature level is tenths of a Kelvin (−40–120 °C).
- **[S-2425]** Status: Charging, Fully charged, Plugged in, not charging, On battery. Then time left
  (Windows' estimate, else remaining over the drain) or full in (while charging), health (full over
  design), full-charge and design capacity, cycles, charge or discharge rate, voltage, temperature,
  chemistry and maker, each only when reported; a relative-capacity battery shows no Wh or W.
- [S-2426], [S-2427], [S-2428], [S-2429]: moved with the Ping details widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.PingDetails/`).
- **[S-2430]** GPU details: video memory in use (`\GPU Adapter Memory(*)\Dedicated Usage`, summed per
  LUID) as the hero, "of 7.8 GB video memory" (DXGI); load ([S-434]), shared memory, temperature, fan, GPU
  clock, memory clock. An integrated adapter leads with its shared memory. From the GPU meter's own shared
  sampler (the memory counters join its query); the header's label names the adapter ([S-430], [S-2260]).
- [S-2431]: moved with the GPU details widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.GpuDetails/`).
- **[S-2432]** Sensors from the graphics kernel, any vendor's WDDM 2.4+ driver (`D3DKMTQueryAdapterInfo`
  adapter and node performance data and caps, one handle per adapter per sampler session): temperature
  1–150 °C, the fan only when the caps name one, clocks only when non-zero; a driver that answers none is
  asked no more.
- **[S-22241]** The caps' own warning and maximum temperature are read with them (`GpuSensors.Limits`): a pair from 40 to 150 °C, the warning
  under the maximum, else none. Test `SystemDetailsTests.S22241_`.
- Not ported / dropped: CPU fan speed (no Windows source without a driver or a third-party monitor); GPU power draw and
  encode/decode (D3DKMT gives power only as an unlabelled share, NVML is NVIDIA-only); the Wi-Fi name (Windows 11 gates it behind location
  consent).

## Mixer and Volume (SYS-P5)

`Themia.App/Services/CoreAudio{,.Worker,.Native,.Default}.cs` behind `IWidgetHost.Audio`; the widgets are modules
(`src/Widgets/Themia.Widget.Mixer`, `.Volume`, their `SPEC.md`) over the SDK's `AudioFeed`, `AudioLook`,
`AudioDeviceLine` and `{AudioRules,MixerRules,VolumeRules}.cs`, tests `AudioRulesTests`.

- **[S-1220]** One Core Audio worker serves both widgets (the [S-440] MTA thread, now named
  `CoreAudio`). The volume tile no longer polls: it is a subscriber that does not ask for sessions,
  and moves on the endpoint's `IAudioEndpointVolumeCallback`. `VolumeConfig.IntervalSeconds` and its
  settings row are gone. Each subscriber states what it wants (`AudioWant`: device, sessions);
  the worker binds exactly the devices wanted and releases the rest, and publishes one
  snapshot per subscriber per wake.
- **[S-1221]** `DeviceId` (+ `DeviceName`, remembered for display) on both configs; null follows
  Windows' default output (console role). A chosen device that is not connected is "*name* is not
  connected", never silently the default. The worker re-enumerates active render endpoints (friendly
  name from `PKEY_Device_FriendlyName`) on device added/removed/state/rename notifications. A blank
  id is repaired to null at load.
- **[S-1222]** Device picker: the Output device line on the widget's properties menu only
  (`AudioDeviceLine`, a search, [S-3722]: "Default output" first, then the devices connected as its
  submenu opens, enumerated off the UI thread, the chosen one with the dot; a chosen device that is
  not connected stays listed as "… (not connected)"), which binds the widget to a device. Neither widget offers a device
  picker of its own at any size (user decision: choosing the output is Windows' job, not the
  widget's); the device line, the volume caption's menu and the XL panel's device list are gone.
  The way back to "Default output" is that line's too, no line of the card's menu ([S-23694]).
- **[S-1236]** The Output device line is offered only where it changes something
  (`AudioDeviceLine.Offers`, user request 2026-10-19): with two output devices or more connected,
  while a device is chosen (so the widget can always go back to the default), or when the devices
  could not be listed. With one device "Default output" and that device are the same sound, so the
  line is not there. The devices are read as the menu is built (`AudioDeviceLine.Outputs`, a
  `MenuLoads` read, [S-3746]): until the first answer the line is not there, and an answer that
  differs builds the menu again.
- **[S-1225]** Mixer keys (keyboard lease): Up/Down/Home/End move the row cursor (system focus rect on
  the row), Left/Right and +/− step the row 2 points, Page Up/Down 10, M or Space mute, Menu key opens
  the row menu, Escape lets go (the kit's key map, [S-7020], with the steps and M the mixer's own). With no row
  focused a row key only focuses the first row. `WidgetKey`
  gains `Plus` (VK_ADD, VK_OEM_PLUS), `Minus` (VK_SUBTRACT, VK_OEM_MINUS), `Mute` (M without Shift).
- **[S-1226]** Volume keys: arrows and +/− step 2 points, Page Up/Down 10, Home/End to 0/100
  ([S-2733]), M or Space mute. Ignored when `AllowControl` is off.
- **[S-1228]** Apps holding a session but silent are drawn dimmed; with **Only apps playing now** (`OnlyActive`) they are not there,
  however much room is left (2026-12-26: they filled it, and the setting changed nothing). The mixer is
  its rows and nothing else at any size: no device line (was: name, "N playing", chevron).
- **[S-1233]** Previews never write (sliders, buttons, keys and device picks are inert); they read
  the machine.
- **[S-1234]** Stepping lands on the whole-percent grid and clamps (`AudioRules.Step`).
- [S-2730]: moved with the Volume widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Levels/`).
- **[S-2731]** The slider is the item bases' slider part ([S-19740]: the brightness's, the volume's and every mixer
  app's alike, under the title on the row item, on the thin row's one line; [S-6716]: the rail the Track role, the
  value the accent). Growing a card lengthens the slider; its height is its base's.
- [S-2150], [S-11308] (a level tile as a 28 Readout over its Controls row, `LevelFace`) retired: the brightness is one row
  since [S-17184], the volume since [S-17225] (owner, 2026-11-24), `LevelFace` and its tests gone with them.
- **[S-2732]** The mouse wheel anywhere on the tile steps the level one arrow step (2 points) per
  notch (120); a touchpad's part-notches carry to the next event, turning back drops the carry
  (`AudioRules.Wheel`). Ignored when `AllowControl` is off; no keyboard lease needed.
- **[S-2733]** Home/End set the volume to 0 / 100 (`AudioRules.VolumeKey`); the mixer keeps
  Home/End for its row cursor.
- [S-2771]: moved with the Mixer widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Mixer/`).
- **[S-3251]** The mixer lists apps and nothing else (user decision): no master / current-volume row, no output device
  name or line, at any size, and no setting for one. The device's own level is the volume tile's job. The mixer still
  follows the default output (or the device chosen in its settings, [S-1221]) to find the apps. No widget draws a
  meter, so the worker opens none ([S-1223]).

The original Volume had no peak meter or device name; the audit added them and [S-2730] took them
out again, and [S-1223] took the mixer's meters out too.

## Device and location (DEVICE-AND-LOCATION)

`Themia.App/Services/CoreAudio.Default.cs`, `Widgets/{AudioFeed,VolumeView,MixerView}.cs`;
Core `Widgets/AudioDefaultRules.cs`; tests `DeviceAndLocationTests`. The location half ([S-1610]..[S-1613],
[S-1619]: the Wi-Fi name, its consent prompt and the `location` capability) is removed with the
network meter's connection line ([S-1762]).

- **[S-1614]** *(The in-widget device menu and the XL mixer panel are gone, [S-1222]; only the
  "Follow the default output" context action reaches this path now.)* Picking a device made it
  Windows' default output and the widget kept following the default. "Follow the default output" and
  the device that already is the default change nothing in Windows (a bound widget just unbinds).
  The menu checks the device the widget shows (the default while following) and offers "Follow the
  default output" only when bound. The menu's device line still binds the widget.
- **[S-1615]** The switch is `IPolicyConfig::SetDefaultEndpoint` (undocumented, CLSID
  `870AF99C-…`, IID `F8679F50-…`, vtable slot 13) on the Core Audio worker thread, for console,
  multimedia and communications in that order; a refused console role stops the switch, a later role
  that fails is logged. One `PolicyConfigClient` per pick, released on every path. Picks queued while
  the worker stops are answered "failed", never left waiting. One pick at a time per widget.
- **[S-1616]** Results: Switched (follow the default), NotSupported (class/interface missing),
  AccessDenied, DeviceGone (left as it was), Failed. Anything but Switched/DeviceGone binds the widget
  to the picked device ([S-1221]) and a notice says why ([S-880]).
- **[S-1617]** The call sits behind `IDefaultOutputSwitch`; all decisions are Core
  (`AudioDefaultRules.Plan/Classify/Continue/Outcome/After/PickAsync`) and tested against a fake. No
  test or preview card ever switches a device: previews never reach the seam ([S-1233]).
- **[S-1618]** Device tooltips: "(Windows default)" on the default, "Make … the default output" on
  the others.

Needs live verification: the default switch on real hardware (all three roles in Sound settings; refusal path on a locked-down
account).

## Quick-setting toggles (QUICK-TOGGLES)

The toggle widgets of Karpo's Quick settings (`karpo-app`, docs\widgets.md §117: the ones a click
flips where they stand), each its own card. SDK: `QuickToggleRules` (each target's row, `QuickToggleTarget`), `SwitchIntent`
with `SwitchDriver` (`Themia.Sdk`), `QuickToggleView` (drawn by `ToggleFace` from `ToggleLayout`) and `IQuickToggles` (`Themia.Sdk.WinUI`); Core:
`ToggleFollowing` (`ReadingOrder`, `KeyFollow`), `NightLightValue`; App: `Services/Toggles/*` (one
source per toggle, `ToggleHub`); tests `QuickToggleTests`.

- **[S-3900]** Thirteen quick settings, one card each, in the add menu's subject **Quick settings** ([S-3511]), natural
  size [S-21054]: Wi-Fi, Bluetooth, Airplane mode, Energy saver, Night light, Rotation lock, Do not disturb, Sound (the
  default output's mute), Microphone (the default microphone's mute), Spatial sound, Mono audio, Color filters, Game
  mode. *(Amended 2026-11-23 by [S-16700]: they are one kind, `quickToggle`, whose config's `Target` is the setting,
  offered as thirteen widgets, a preset each, [S-16703]; until then a kind each.)* One view serves every target. The
  module project is `src/Widgets/Themia.Widget.QuickToggle` (its tags [S-16700]..[S-16704] in its `SPEC.md`); the
  config (`QuickToggleConfig`) holds the target and the style ([S-3916]), picked on the selection's page ([S-6536]),
  and it never needs setting up. The picker names each target "<name> on/off" (the module's own label and description;
  the name on the tile is the SDK's, which the shared view reads) so it never reads as another widget ("Bluetooth
  on/off" beside the Bluetooth devices widget); the tile says the name alone. Not ported from Karpo: its row of several
  toggles in one widget, mobile hotspot, VPN and nearby sharing (Karpo keeps those out of its toggles: they open lists
  or flyouts), live captions, accessibility and project (Windows tells no app whether they are on).
- **[S-3901]** A toggle never has a header ([S-700], [S-3711]): the whole card is the switch. Its properties strip has no Header choice, and a header in the file is taken off on
  load.
- **[S-3902]** Icons are Windows 11's quick-settings glyphs (Karpo's set); Sound and Microphone are
  struck through (E74F, EC54) while muted.
- **[S-3903]** A source reads `ToggleReading(On, Block, Detail)` (the detail: [S-21043]). `Block` says why it cannot be switched:
  `Reading` (asked, not answered: no state, inert, not dimmed), `NoHardware` (no radio, no rotation
  sensor), `NoDevice` (no output or microphone), `NotOnWindows` (energy saver before 24H2),
  `NotNow` (rotation while docked, on several screens, as a laptop, remote), `NoSwitch` (Windows'
  interface or Settings handler is not there for an app), `NotSupported` (the output cannot do
  spatial sound), `TurnedOff` (Windows says the setting does not apply, or a radio's hardware switch
  holds it). Nothing ever elevates: what needs more than the user's rights is one of these.
- **[S-3904]** The whole card is a Windows 11 quick-settings button: hover and press are the card's own light and a lighter
  accent, the state is the lamp's of its style ([S-22800], [S-22806]). Unavailable: no hover, no
  press, and the reason in the tooltip ("Bluetooth: This PC does not have it"). The tooltip is
  otherwise "Wi-Fi: On" and what else is known ([S-22807]); after a refused click, "…: Windows did not switch it" while the card says it ([S-21049]).
  In edit mode the press is the card's ([S-1911]).
- **[S-3905]** One click is one change ([S-23840]): a click asks for the opposite of what the tile shows, which shows it at once;
  a double-click is two. Every tile of one setting shows the one wish. Space or Enter switch it while the widget holds the keyboard lease
  ([S-800]); a toggle that cannot be switched does not take the keyboard (`WantsKeys`).
- **[S-3906]** *(Replaced 2026-12-23 by [S-21050]..[S-21055], 2026-12-25 by [S-22800]..[S-22807]: the glyph, the name and the lamp; never "On" or "Off" in words, [S-17151].)*
- **[S-11882]** **A quick toggle and a power button have no size limits** (owner, 2026-11-15: "widgets like the toggle buttons
  should not have size limitations"): the card is resized freely on both axes as every widget's, with no Size setting. What it
  draws in its box is [S-22800]'s, a power button's [S-21051]'s.
- **[S-15756]** **A power button's failure render is one its action can have**: sleep and hibernate a suspend refused, the
  session's ends (shut down, restart, sign out) the privilege denied by policy, the rest access denied; restart's had read
  "Windows refused to sleep".
- **[S-15764]** **A card keeps its places in every state** (WR-10, WR-12): glyph, name and fact stand where they stood whatever they
  say; only their words and colours change ([S-22806], [S-21062]), and a switch's knob changes ends ([S-22803]).
- **[S-15766]** *(Replaced 2026-12-25 by [S-22806].)*
- **[S-15761]** **A text drawn on one line is measured on one line** (`Ink`'s wrap width): the ink meter's face (Segoe UI
  Variable at its nearest optical size) sets a line a little wider than XAML's, so at the width XAML drew a one-line text
  it wrapped its last word onto a second line and read that line's foot; a descender on the drawn line went unseen. A
  wrapping text XAML laid on one line is measured unwrapped. signOut's failure at 600 × 200, 520 × 600 and 900 × 300 had
  stood 4.0 to 4.7 DIP low, its "g" in the inset foot.
- **[S-15757]** *(Replaced 2026-12-23 by [S-21049], [S-22806]: the card says "Windows did not switch it", on a tile "Not switched".)*
- **[S-15742]** **A tile lights in the pointer renders** (WR-13): the quick toggles and the power buttons register what
  they show under the pointer and pressed (`PointerPreview`, [S-12831]) beside their pointer handlers, so `--hover` and
  `--pressed` draw the whole tile lit as the pointer does; they had drawn it at rest.
- **[S-15743]** **A power button states only what its action has, and an unavailable one says why** (WR-10): its render
  states offer "armed" only for an action that arms and "unavailable" only for one a PC can lack (hibernate, [S-1914]);
  restart's and the display's "unavailable" had drawn their idle face. Unavailable, the glyph and the name stay and the line
  under them says why ([S-21062]); the tooltip names the action and the reason.
- **[S-11883]** **A tile's fill takes the card's corners** (owner, 2026-11-15: "the button widgets when in a group have
  rounded corners which looks off"): the tile's own fill, hover, pressed and on (accent) backgrounds reach the card's
  edge, and kept the family's round corners inside a joined panel, a notch at every seam. The card hands a view whose
  fill reaches its edge its corners (`IWidgetCorners.ApplyCorners`, in the view's DIPs: the card's per-corner radius
  over its content scale) when the view attaches and on every join, design and content-scale change; the view puts them
  on its fill. Round all round on a card that keeps its four corners, square on a joined one, whose clip rounds the
  fill where the card is round ([S-2241], [S-2250]), in solid and Liquid glass alike.
- **[S-3907]** One source per toggle for the whole app (`ToggleHub`, host code; a widget reaches it
  through `IWidgetHost.Toggles`, [S-6913]), started by its first widget and stopped by its last; a change reaches each widget on its own thread. No source polls: each follows
  the notification its setting has and reads again when it fires. The pointer coming onto a tile
  re-reads what Windows announces nowhere (availability, a do not disturb rule). Nothing blocks the UI
  thread; every native callback catches, logs and returns. Native AOT: `LibraryImport`, COM through
  function-pointer vtables, CsWinRT projections only for documented WinRT types.
- **[S-3908]** Energy saver, night light, game mode, color filters and mono audio switch through the
  Settings handler Windows' own tile calls (`GetSetting` in `SettingsHandlers_*.dll` from System32,
  undocumented `ISettingItem` "Value"), checked to be the switch asked for (its id said back, type 3,
  a boolean) before use. The handlers live on one STA thread with a message loop, every call handed to
  it as a task; no wall-clock wait (Karpo's two-second start-up wait is not ported: whether a handler
  applies is asked when the pointer comes by).
- **[S-3909]** Debug: `--render widget <Kind> <out.png> [--theme light|dark] [--style round|switch] --state on|off|unavailable|unknown|hover|pressed|refused`.
  A render reads nothing and switches nothing ([S-1251]); a click there flips a made-up reading.
- **[S-3910]** Wi-Fi and Bluetooth: `Windows.Devices.Radios`, the radio of the kind found on the pool,
  `StateChanged` followed, `RequestAccessAsync` then `SetStateAsync` (Windows may refuse an app; the
  click says so). Airplane mode: the Radio Management service's system switch, `IRadioManager`
  out of process (`GetSystemRadioState`/`SetSystemRadioState`, "enabled" is airplane mode's
  opposite), followed through HKLM `…\RadioManagement\SystemRadioState`. Karpo's fall-back of
  switching each radio by hand is not ported (one path): without the service, `NoSwitch`.
- **[S-3911]** Energy saver: `GUID_ENERGY_SAVER_STATUS` through `PowerSettingRegisterNotification`
  (callback; 1 standard and 2 high savings are on), Windows 11 24H2 and later only (`NotOnWindows`
  elsewhere). Night light: switched through the Display handler; its state is the CloudStore
  blue-light value, read and followed ([S-3919]); Karpo's hand-written Bond rewrite of that value is
  not ported. The handler's "not applicable" blocks the tile only where that value does not read: on Windows 11 26300
  it says so to every program while night light is on and it takes a switch. Tests `ToggleFollowingTests.S3911_`.
- **[S-3912]** Rotation lock: `GetAutoRotationState` read as Windows' handler reads it (no sensor or
  not supported: no hardware; remote, multimon, docked, laptop: not now; else locked while disabled),
  switched by `SetAutoRotation` (user32 ordinal 2507), followed through HKLM `…\AutoRotation`.
- **[S-3913]** Do not disturb: `IQuietHoursSettings` (WpnUserService, undocumented). On while the
  active profile is not the off profile; on sets the user's profile to PriorityOnly, off sets it back
  and turns off a rule holding it on. Heard through the CloudStore quiet-hours value (its key's
  holder watched with everything under it, [S-3921]); a rule turning
  it on or off by itself (a game, the schedule) shows when the pointer next comes by (Karpo's
  `NotificationModeChanged` needs a Windows 11 SDK projection this build does not target).
- **[S-3914]** Sound: the default output's mute through the shared Core Audio worker ([S-1220]).
  Microphone: the default capture endpoint's (console role) mute, its own small Core Audio watch
  (endpoint-volume and device callbacks, re-bound when the default changes). Spatial sound:
  `SpatialAudioDeviceConfiguration` of the default output, on is Windows Sonic for Headphones, off is
  GUID_NULL, followed through `ConfigurationChanged` and the default output changing; Windows keeps
  the choice for Settings and may refuse. Karpo's list of installed formats is not ported.
- **[S-3915]** Game mode (`HKCU\Software\Microsoft\GameBar\AutoGameModeEnabled`, absent is on), color
  filters (`…\ColorFiltering\Active`, absent is off; the filter is Windows' last one) and mono audio
  (`…\Multimedia\Audio\AccessibilityMonoMixState`, absent is off) are read from those DWORDs, watched
  (a key not there yet is waited for at its parent, [S-3921]), and switched through their handlers.
- **[S-3919]** Night light's state is the CloudStore value (`…\default$windows.data.bluelightreduction.bluelightreductionstate\…`
  "Data"), read as Bond compact binary v1 (`NightLightValue`: the state's field 0 present is on; field
  10 optional; anything not exactly that shape reads as unknown, never off), never written. The
  Display handler's answer is used only where the value does not read: its item, made once per run,
  kept saying the old state after a switch in Windows' panel, Settings or the schedule (the reported
  bug). After Themia's own switch the tile shows where it went until the value moves from what it was
  just before ([S-23840]); a value that reads always stands over the handler's (`NightLightFollow`). The value's holder key is watched
  with everything under it.
- **[S-23840]** **One click, one change, always** (owner, 2026-12-25: "the toggle button sometimes still bugs so that i have to click it
  twice or similar. this should not be"). An on/off control whose state is somebody else's (Windows, a player, an audio session) is one
  `SwitchIntent`, run by one `SwitchDriver` a thing, shared by every control that shows it: the control shows the wanted state at once
  and sends it; a click meanwhile turns the newest wish round, one switch is sent at a time and the last wish wins; a reading that still says the old
  state is ignored till the wish is confirmed, or for 5 s after Windows took it (20 s for one never answered), then read afresh; then the
  reading stands, and one that did not happen is a refusal ([S-21049]). No click is dropped for coming soon after another. In use: the quick
  settings, mute ([S-23844]), play and pause ([S-23845]), start with Windows ([S-23847]). Tests `SwitchIntentTests`.
- **[S-23841]** A click before the first reading (a view just switched to) waits for it, up to 5 s, and is done then; two are none.
- **[S-23842]** A press on a tile stands through a lost capture or a pointer that left and came back while held; a check drawn anew under a held press keeps it.
- **[S-23843]** A source answers only whether Windows took the switch. Whether it is so is the reading's to say, so do not disturb and
  rotation lock, whose value follows a moment later, are no longer called refused.
- **[S-23844]** Mute (Volume, Mixer) is one switch a device or app (`AudioFeed`): the second of two quick clicks takes the first back.
- **[S-23845]** Play and pause ask the player for the state wanted, never "the other one" (`NowPlayingFeed.PlayPause`); a player that takes neither is still asked to toggle.
- **[S-23846]** The second of two quick taps counts (`Taps.Each`): WinUI raises DoubleTapped for it in place of Tapped, and its own toggle
  switch hears only the latter. Alarm switches, task and habit checks, title-bar tools and a list's switches go through it. Tests `TapGuardTests`.
- **[S-23847]** Start with Windows shows the click at once, then what Windows reached (`AutostartRules.Shown`).
- **[S-23848]** A switch on a settings page turns the state it has at the click, not the one the row was drawn with (`PageBinding`): the
  page is drawn after the click that changed it.
- **[S-3920]** Readings are taken in order (`ReadingOrder`): every read takes a ticket before asking
  Windows, and a reading older than the one last shown is dropped, so two quick changes made
  elsewhere (or a notification and the switch's own read) can never end on the earlier state.
- **[S-3921]** A registry watch (`RegNotifyChangeKeyValue`, one-shot) is armed again before the owner
  reads. A key that is not there (or went: the CloudStore writes a key again from scratch) is waited
  for at its parent, the parent armed first and the key looked for after it, and on a parent's
  signal the parent asked again before the key is looked for (`KeyFollow`), so a key coming back in
  between is never lost behind a parent that will not signal again.
- **[S-3916]** Styles ([S-6000]): one `QuickToggleStyle` on `QuickToggleConfig`, shared by
  all thirteen targets (never an enum per target): **Button** (`button`, the default), **Filled** (`filled`), **Switch**
  (`switch`) and **Light bar** (`bar`), [S-22800]..[S-22804]. Every style is
  drawn over the same whole-card hit target, so the click gate ([S-3905]), Space/Enter under the
  lease, edit mode, the tooltip and "never a header" ([S-3901]) are the same in each; only the
  drawing differs.
- **[S-3917]** *(Replaced 2026-12-25 by [S-22806].)*
- **[S-3918]** *(Replaced 2026-12-25 by [S-22803], [S-22806].)*
- **[S-21040]** *(Replaced 2026-12-25 by [S-22806]: an off lamp is a quiet track without a line.)*
- **[S-21058]** `ColourRole.CriticalGround` (`SystemFillColorCriticalBackground`, opaque in both themes): the plate under a critical state on a
  card with no ground of its own. Test `FamilyTokensTests.S21058_`.
- **[S-21126]** `ColourRole.GainGround` (`SystemFillColorSuccessBackground`, opaque in both themes): the plate under a price that is up on a card
  with no ground of its own, opposite `CriticalGround` ([S-21058]). Test `FamilyTokensTests.S21126_`.
- **[S-21050]** **A power button's card is planned, then drawn** (a quick toggle's is [S-22800]'s since 2026-12-25; owner, 2026-12-23, WR-171: design rules in place of
  the Tile block): `PressLayout` (pure) gives a `PressPlan` for the card's box from the names, the facts and how wide
  each text is drawn; `PressFace` draws it. The glyph is 16 and the steps are the family's at every size: a larger card adds facts and never makes
  one larger, and what is left stays empty at the foot. Tests `PressLayoutTests` walk every box from 20 to 800: whole DIPs, inside the card,
  nothing on another part, never less said in a larger one, in the words that are drawn. The card is one press and nothing on it an item, so its page has no lines for items (`WidgetTraits.HasItems` is gone
  from both kinds).
- **[S-21056]** **No fixed word is cut** (a state, a reason, a consequence, a time, a row's label): a fact is a list of wordings (`CardFacts`), each saying the
  same shorter; a tile gives it a second line where its height has one; where none fits it leaves whole. A wording stands by the widest it can get (`FactWording.Held`: "10:48 PM", "888.8 Mbps", "100%", "Not connected"), so no
  live value changes a card's form. Under a tile's width (160), on a line and in a tile the short ones alone. Tests `PressLayoutTests.S21056_`.
- **[S-21057]** **A name is a list of ways** (`PressNames`), ranked by how much each says: a larger card never draws one of a higher rank, and a fact stands
  only with one that says all of it. Every form a box can hold is planned and the one that says the most drawn (`PressPlan.Most`), the box's own form
  first; a small card says no more than the narrowest tile that contains it.
- **[S-21059]** On a Transparent card a state that says something in a colour of its own lies on a plate with a card's corners and inset, never on a
  bare wallpaper: an armed power button on the critical ground ([S-21058]), a refused toggle and a failed power button on the caution one. An accent lamp needs none.
- **[S-21051]** The forms: **a low card** one line, the glyph and the name in Caption (under 100 wide the glyph alone, [S-23971]), from a tile's width (160) on and 30 high the name in Body and the
  short fact at the right inset; from 50 high the mark over the name; **under 100 wide** the only centred one: glyph over the name, the short fact under it;
  **under 160 wide** the same at the left inset, from 100 high the **tile**: the glyph at the inset, the
  name (Caption, of the same weight as on a line) from 52 and the short fact under it; **larger** the 60 high line of glyph, name and long fact, which stays at the top of
  every larger card, a name too long for Body in Caption, on two lines where it needs them. From 600 wide ([S-21069]) the line and the rows
  stand in two halves with the two insets between them, on a transparent card too.
- **[S-21067]** **The box alone picks a form and its alignment, never the name** (cards of one size are a row of equals). Under 100 wide one object in the
  middle, from 100 on everything at the left inset, at every height; nothing nearer to an edge than 4. A toggle's:
  [S-22800]. Tests `PressLayoutTests.S21067_`.
- **[S-21068]** **Whether a toggle has a label, and in which size, is the box's too** (2026-12-24): measured with one held sample, every toggle's name in the
  language (`ToggleCard.Peers`: the whole one, else the short one, [S-21047]). Where every whole name fits in the form's larger step all stand in it, else
  in its smaller one, else in the least form (9) where the form has one; else no toggle of that size has a label. Tests `ToggleLayoutTests.S21068_`.
- **[S-21052]** **Rows of facts** ([S-21003]) stand under the line from 60 on, or in the right half of a card from 600 wide, whole ones only, with 4
  kept over the foot. A row the long fact says already is left out where that one stands.
- **[S-21069]** In a pressed card's row the value is said shorter before the label is ("Edge and 2 more", "3 apps", then "Stops playing"): a wider card never says a shorter
  label or value. From 600 wide the rows move into the right half only where every one says there what it does in the whole width, else they stay under the line. Tests `PressLayoutTests.S21069_`.
- **[S-21061]** *(Amended 2026-12-25 by [S-23971]: never its name instead of the glyph.)* A low power button is from 100 wide the glyph and the name at the left inset.
  Beside its name the glyph keeps 6, and 2 only where the name has no room otherwise.
- **[S-23971]** **A small power button is its icon** (owner, 2026-12-25: "some of the small power buttons in my gallery show a text, they should all
  show an icon"): under 100 wide and too low for a name under the glyph (50) it is the glyph alone, 16, in the middle, whatever the
  action, its name's length or its state, so a row of them is a row of icons; no size of a power button is without its glyph. There armed is the critical glyph over the line that runs out, failed the
  caution one with the warning glyph, unavailable the disabled one; the tooltip says each in words ([S-1913], [S-1914], [S-1915]). Armed at 50 to 59 high it asks
  beside the glyph where that fits. Tests `PressLayoutTests.S23971_`.
- **[S-21065]** Armed, the line at the foot ([S-21002]) runs out over the time left, moved by the compositor and started once an arming; a card too low for a
  word and a line has the word alone (under 100 wide the glyph and the line, [S-23971]), and no word lies on the line: a question on two lines has no fact under it at 60 high. Test `PressLayoutTests.S21065_`.
- Needs a live pass on real hardware: every switch is untested against this PC's state by design
  (no test touches the user's radios or settings).

## Windows' panels: notifications, focus session, brightness (WINDOWS-PANELS)

Three widgets after Karpo's (`karpo-app`, docs\widgets.md §18, §19, §35, §92, §100, §103), each on
Windows' own state. All three are modules of their own (`src/Widgets/Themia.Widget.Notifications`,
`.FocusSession`, `.Brightness`, each its SPEC.md). What they share with the host stays here: Core's
`Shell/WinRtIid`; the SDK's `NotificationRules`, `FocusSessionRules` (+ `FocusQuietHold`) and
`BrightnessRules` (+ `NewestLevels`); the host's `Services/Notifications/NotificationFeed` (behind
`IWidgetHost.Notifications`), `Services/Focus/*` (behind `IWidgetHost.Focus`), `Services/Brightness/*`;
strings in `Locales/panels/`; tests `WindowsPanelsTests`, the module host's `WindowsPanelsHostTests`.

### Notifications

- [S-4400], [S-4404], [S-4409]: moved with the Notifications widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Notifications/`).
- **[S-4401]** The list is Windows' notification center's, read with `UserNotificationListener`
  (`GetNotificationsAsync(Toast)`): the sender's AUMID and name (`AppInfo`), the toast's texts (first
  non-blank the title, the rest the body, control characters dropped, title ≤ 200, body ≤ 600), when it
  came; newest first, at most 100. Karpo reads Windows' database (`wpndatabase.db`) for the whole toast
  and dismisses through the listener; Themia, a Store app, reads only through the listener, so a toast's
  buttons and reply box are not offered — a double-click opens its app instead ([S-4406]).
- **[S-4402]** Grouped by app, where the config says so (**Grouped by app**, [S-16970]): the apps in the order of their
  newest, each app's newest first (two of one moment: the higher id first), every item leading with its app's icon (the
  headings and the "See more" folds went with the item base, owner 2026-11-23). **Clear all** is the card
  menu's line ([S-12481]) and clears Windows' own list (`ClearNotifications`); an app's notifications are cleared
  and one is dismissed from the row's menu or with Delete, through `RemoveNotification` (the heading's
  and the row's × are gone: a row has no controls of its own, G2, 2026-10-29).
- **[S-4403]** Access: a packaged Themia declares `userNotificationListener` (Package.appxmanifest).
  Windows' answer is Allowed (the list), Denied ("Notification access is off for Themia" and **Open
  settings** → `ms-settings:privacy-notifications`), Unspecified (never decided: **Allow** calls
  `RequestAccessAsync`, Windows' own prompt; a no opens the privacy page) or no listener at all
  ("This version of Windows has no notification list to read", no button). Until Windows answers the
  widget draws its frame only. An unpackaged Themia (F5, publish.ps1) is answered by the privacy page's
  notification access, as Karpo found; access has no change event, so it is looked at again when the
  pointer comes onto the widget.
- **[S-4405]** A sender Windows names nothing gets a name from its id
  (`NotificationRules.FallbackName`, Karpo's `NotificationText.FallbackName`): "Windows" for Windows'
  own (`Windows.*`, `Microsoft.Windows.*`, none), a program path's file name, else the last real word
  of a dotted or packaged id (`5319275A.WhatsAppDesktop_…!App` → WhatsAppDesktop). Icons come from the
  shared app-icon service as `shell:AppsFolder\<AUMID>` (packaged apps included, [S-3960]); the bell
  until one comes, and where none does.
- **[S-4406]** A click (or Enter) on a notification opens its app ([S-7075]): `ShellLauncher.OpenApp`, the AUMID's Apps-folder
  item, through its own allow list (`NotificationRules.AppTarget`: letters, digits, `. _ - ! { } \ :`
  and space, ≤ 512, no `..`, not rooted with a slash). The notification stays in Windows' list.
- **[S-4407]** A dismissal shows at once: the feed hides the ids it dismissed until Windows' list no
  longer has them, then forgets them (`NotificationRules.Visible`), so the hidden set never grows and
  never hides a later notification. A refusal from Windows shows them again; nothing is deleted on a
  recoverable error.
- **[S-4408]** One feed for the whole app, counted by its widgets. Changes are heard, not polled: the
  listener's `NotificationChanged`, and where Windows refuses that subscription to the process, the
  change notification of the folder Windows keeps the list in (`…\Microsoft\Windows\Notifications`), a
  signal only, never opened. Reads are single-flight (a change during a read asks for one more). The
  relative times ("4m") are kept true by a one-minute tick.
- **[S-24820]** The listener belongs to the thread pool's apartment and is not agile: taking a handler off it on the UI thread ends
  the process with an access violation no `catch` sees (public issue 221: the last notifications widget removed, its view left or
  its display gone). Its event is heard through a `PoolEvent`, which subscribes and lets go on the pool. The other Windows
  objects whose events a widget hears (media, radios, spatial sound, device watchers, the locator, controllers, the network)
  are agile, measured 2026-12-31.

### Focus session

- [S-4420], [S-4426], [S-4427], [S-4428]: moved with the Focus session widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.FocusSession/`).
- **[S-4421]** One session for the app, as Windows has one: started from any focus widget at its own
  length, shown by all (`FocusSessionService`, a widget's `IWidgetHost.Focus`). It runs from Start to its end and ends there (a
  one-shot timer at the end, not a poll) or at End. −/+ step the length by five minutes on the five-minute
  grid while idle, and save it. It runs on with no focus widget shown (a view switch); in memory:
  quitting Themia ends it.
- **[S-4422]** The time left reads as a clock rounded up to the second (`25:00`, `1:23:45` from an
  hour; the last second `00:01`); at rest the length. The second tick runs only while a session does; at rest
  the card ticks by the minute, as the end it would have moves on.
- **[S-4423]** While a session that wants it runs, Windows' do not disturb is held on, as Windows' Focus
  does (Karpo's `FocusQuiet`, `FocusQuietHold`): turned on at the start and off at the end; on already,
  it is the person's and left on; switched by the person during the session (the toggle widget,
  Windows), theirs from then; an "off" reading before Windows answered the switch is not the person;
  unknown waits for Windows; refused or not switchable here, the session runs without it and says so
  ([S-21572]). It goes through the do not disturb toggle's own source
  ([S-3913]), so the toggle shows what the session did. Quitting mid-session hands it back (a
  bounded two-second wait on the way out).
- **[S-4424]** Windows' own focus session (Clock, Settings) is followed through
  `Windows.UI.Shell.FocusSessionManager` (`IsFocusActive`, `IsFocusActiveChanged`), reached through
  raw vtables because Themia's SDK projection is Windows 10's (IIDs from the 10.0.26100 metadata).
  Idle, the widget says "A Windows focus session is on". Starting or ending a Windows session
  (`TryStartFocusSession`, `DeactivateFocus`) is a Limited Access Feature that needs an unlock token
  Microsoft issues per package family; Themia has none, so its session is its own countdown with
  Windows' do not disturb, as Karpo's. Windows gives no end time for its own session.
- **[S-4425]** The handler Windows calls is a COM object of Themia's (IUnknown, IAgileObject, Invoke),
  answering the parameterised IID of `TypedEventHandler<FocusSessionManager, Object>` computed as the
  WinRT type system does (`WinRtIid`, SHA-1 version-5 UUID); `Invoke` catches everything and reads
  again off Windows' thread.

### Brightness

- [S-4440], [S-4445], [S-4446]: moved with the Brightness widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Levels/`).
- **[S-4441]** How a display is reached, without WMI (Native AOT): a **built-in panel** (the display
  configuration API's output technology internal, LVDS or embedded DisplayPort) through Windows' power
  policy — `VIDEO_BRIGHTNESS` of the active plan, AC or DC as in force, applied with
  `PowerSetActiveScheme`, the setting Windows' own slider moves — and heard through
  `GUID_VIDEO_CURRENT_MONITOR_BRIGHTNESS` (sent at registration and on every change: keys, quick
  settings, adaptive brightness); **an external monitor** over DDC/CI (dxva2
  `GetMonitorBrightness`/`SetMonitorBrightness`, VCP 0x10), its own range read as percent; a monitor
  that does not answer the read has no brightness. Karpo takes WMI for the panel. DDC/CI has no
  notification: monitors are read when a widget comes up, when the pointer comes onto it and at the
  regular look ([S-4448]); a missed reply keeps the level last said.
- **[S-4448]** **A level moved from outside shows** (owner, 2026-12-11: "when the brightness gets changed
  from the outside it does not immediately reflect in the slider value in themia"): a shown brightness
  widget asks the shared ticker for a look every five seconds (`BrightnessRules.LookEvery`; every second until
  2026-12-26, when the owner chose "Every 5 seconds" for what each look costs; the pointer coming onto the widget looks at once; paused with the
  ticker while no widget window shows), and the worker reads every DDC/CI monitor again
  (`BrightnessService.Look`), but one a level is being written to; the widgets are told only where a
  level moved, and a slider under the hand is not looked at. A built-in panel needs none: Windows
  announces it.
- **[S-24692]** One look at the monitors serves every widget that asks while it is out (`OneLook`): with a slider on each display, both ask on one
  tick, and every monitor was read twice.
- **[S-4442]** Which displays: every display with a brightness together (default, Karpo's), or **Only
  the screen it's on** — the display of the widget's surface window. It shows its own display's level,
  else (all screens) the first display's; only its own and that one has none: "This display's
  brightness can't be set".
- **[S-4443]** One worker thread does every DDC/CI and power call. A drag asks at every move; the
  worker writes each display's newest level only (`NewestLevels`), the last level always wins and
  nothing queues; a dragged level stays on the slider until the display has said what it took.
- **[S-4444]** Keys: arrows and +/− by 1, Page Up/Down by 10, Home/End to 0 and 100; the wheel anywhere
  on the tile, part-notches carried as on the volume tile.
- Needs a live pass: notifications on the packaged build (consent prompt, Store capability) and
  unpackaged (privacy page), a reply-less toast clicked, dismiss and clear reaching Windows' list;
  do not disturb held and handed back by a session, a Windows focus session from Clock showing; a
  laptop panel and a DDC/CI monitor (mixed DPI, two displays, "only the screen it's on"), the keys
  and Windows' quick settings moving the panel while the widget shows.
