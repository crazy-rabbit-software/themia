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
- **[S-18904]** *(Retired 2026-12-23 by [S-1130]: the item's line of values.)*
- **[S-6315]** *(Retired 2026-12-23 by [S-20959], WR-171: its styles Value, Graph behind, Graph below, Gauge and Gauge with graph are gone; the
  box decides. A saved one loads as it is now, said in the log.)*
- **[S-6316]** *(Retired 2026-12-09, WR-28: the memory has no bar of parts.)*
- Its options are on the properties menu ([S-3719]): the time span ([S-20965]), the title bar's and the card's.
- **[S-2012]** A click on the card ([S-2000]) opens Task Manager (`CardOpen.TaskManager`, the system
  folder's `Taskmgr.exe`); the module decides it (`MemoryModule.Opens`, through its part's `Opens`).

Needs a manual pass: the reading on a live desktop (the share moving, the programs of a large card).
