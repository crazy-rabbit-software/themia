# Memory

The module `memory` ([S-6911]): am I running out of memory, and what holds it. Its tags are this file's alone; the root `SPEC.md` holds the
meters' card ([S-20950]..[S-20966]), which decides what stands where at every size, the title bar ([S-20290]) and the system hub
([S-2500]..[S-2513]); the memory figures are the SDK's `MemoryFigures`, which the host's source reads.

Owning files: everything in this folder: `MemoryModule.cs` (descriptor, sizing, JSON context), `MemoryConfig.cs` (what it asks the hub),
`MemoryMeter.cs` (its reading as the card's facts, `MemoryMeter.Say`, pure), `Localization/Locales/` (its own `MemoryStr`). It has no view of
its own: `MeterCard` over `MemoryMeter`. Tests: `Tests/MemoryTests.cs`.

- Drawn on the system meters' card in its three styles ([S-22600]..[S-22612], owner 2026-12-25): name and figure, the graph, one line at most. Where a line
  below speaks of rows, programs, a peak or a second figure on the card, that is said on hover or not at all.
- **[S-1130]** Memory: percent used, from `GlobalMemoryStatusEx` (total less available). It leads with what is free ("15 GB free") and says the
  share in use once, at the end; a card too small for that sentence leads with the share. Under it "of 32 GB" and the span's peak
  ("Highest in the last hour", "Highest now" while the peak is now); then what is committed of the limit with its bar, what holds the most by program
  ([S-20964]), what is cached and freed when needed, the average. Tests `MemoryTests.S1130_`.
- Its options are on the properties menu ([S-3719]): the time span ([S-20965]), the title bar's and the card's.
- **[S-2012]** A click on the card ([S-2000]) opens Task Manager (`CardOpen.TaskManager`, the system
  folder's `Taskmgr.exe`); the module decides it (`MemoryModule.Opens`, through its part's `Opens`).

Needs a manual pass: the reading on a live desktop (the share moving, the programs of a large card).

## Memory facts (MEMORY-FACTS)

The family project `Themia.Widget.Memory` ([S-6901], `[assembly: ThemiaWidgetFamily]`): the memory's facts, **one widget a fact**, each a
single metric on the one card (the root `SPEC.md`'s METRICS, [S-21960]..[S-21974]). Its tags are this file's; the root holds the card, the levels ([S-21968]), a part of a whole in bytes ([S-22240]), the SDK's `MemoryDetailRules` ([S-2408], [S-2409] the page files).

Owning files: everything in this folder: `MemoryKinds.cs`, `MemoryCards.cs` (what each fact says, pure), `MemoryMetric.cs` (module and config bases, the part over the
hub's performance feed, the JSON context), `Localization/Locales/` (its own `MemoryStr`).
Tests: `Tests/MemoryCardsTests.cs`, `Tests/MemoryMetricTests.cs`.

- Drawn on the system meters' card ([S-22611], owner 2026-12-25): the name, the figure, one line, a graph only of the fact itself.
- **[S-14630]** **A widget a fact** (owner, 2026-11-20: "split all the other widgets that are alike to the weather and air facts into individual metrics too. use the same base component for all of them. you should also have the option to show trendlines as well or just the trend with arrows."): `memoryAvailable` "Memory available", `memoryCommitted` "Memory committed", `memoryCached` "Memory cached", `memoryPagedPool` "Paged pool", `memoryNonPagedPool` "Non-paged pool", `memoryPageFile` "Page file", the family **Memory facts** under System
  (`AddFolderId.MemoryFacts`). Each reads the hub's performance figures and says its fact ([S-22250]).
  Memory in use (`memoryInUse`) retired 2026-12-11: owner, 2026-12-11, WR-58: "cpu load, memory in use, these "old" widgets are not needed anymore as they dont match the design properly anymore", "only remove the ones that have a replacement implemented already". The memory reading (`memory`)
  shows the share in use, its graph the graph on its card; a state file that still holds one drops it loudly as an unknown kind (owner: "Drop them"), and the old history it stood in for with it.
- **[S-22250]** **What each says** (`MemoryCards.Of`; the figure, then the context):
  - `memoryAvailable`: "15 of 32 GB"; "17 GB in use".
  - `memoryCommitted`: "21 of 37 GB"; "15 GB below the limit", "promised to programs".
  - `memoryCached`: "9.8 of 32 GB"; "freed when a program needs it".
  - `memoryPageFile`: "0.31 of 4.5 GB", alone "318 MB"; "4.2 GB free", "memory moved to disk".
  - `memoryPagedPool`, `memoryNonPagedPool`, constants: "912 MB"; "Windows and drivers", "can go to disk" or "stays in memory".

  Available and committed are Tight from 70 % used, Nearly full from 90 (short: "Low" for what is available, "Full" for what is committed); the others have no level. Tests `MemoryCardsTests.S22250_`.
- **[S-22251]** **States**: "Reading…" before the first read; "Not reported" for a limit or page files Windows did not say; without a page file its figure is
  "None", "Windows keeps no page file". Tests `MemoryCardsTests.S22251_`.
- **[S-22252]** **The available memory's last hour** is its graph, to all there is; no other memory fact has one. Test `MemoryCardsTests.S22252_`.
- **[S-22253]** **Every record holds in every box** ([S-21974]) and every figure is the app's formatter's. Tests `MemoryCardsTests.S22253_`.
- **[S-22254]** **No card follows the width of its values** ([S-22246]): held at the widest part of its whole, at all of it, a pool at 1,000 MB.
  Test `MemoryCardsTests.S22254_`.
- **[S-2013]** A click on the card ([S-2000]) opens Task Manager (`CardOpen.TaskManager`); every kind declares it (`MemoryKinds`, `MetricKind.Opens`, [S-14706]), as do the card menu's first line and Enter ([S-14707]).

Needs a manual pass: the cards on a live desktop (memory moving under load, a machine without a page file).
