# Memory (reading)

The module `memory` ([S-6911]): physical memory in use, the reading alone. Its tags are this file's
alone; the root `SPEC.md` holds what the system atoms share ([S-11000]..[S-11009]), the meter
framework [S-1120]..[S-1123], the gauge [S-6302], the readouts' rule [S-6330] and the system hub
[S-2500]..[S-2513]; the memory figures are the SDK's `MemoryFigures`, which the host's source reads.
The id `memory` stays the reading's when the old Memory card was split (2026-11-12): its history is its own Graph below
and Graph behind styles (the memory in use metric, `memoryInUse`, retired 2026-12-11, WR-58), its details `memoryFacts`; the old card's look is the ready-made group "Memory".

Owning files: everything in this folder: `MemoryModule.cs` (descriptor, sizing, view factory, JSON
context), `MemoryConfig.cs` (its styles and what it asks the hub, `IReadsSystem`), `MemoryMeter.cs`
(its reading on the SDK's `MeterSource`: the pressure, the look per style, the item's detail), `MemoryView.cs` (its own
view on the item and gauge bases, [S-17862]),
`Localization/Locales/` (its own `MemoryStr`). Tests: `Tests/MemoryTests.cs`.

- **[S-1130]** Memory: percent used, from `GlobalMemoryStatusEx` (total less available); its Number style is the device
  item ([S-17190]; owner 2026-12-08, his sample "Memory / 16.6 of 32 GB"): the chip glyph, "Memory" over what is in use of
  what there is and what is free ("17 GB of 32 GB · 15 GB free", [S-18904], from the snapshot the reading comes from), the share at 28 at the end and its bar under
  the glyph; one item tall (60), 237 wide at least, a new one 300 (`MeterSizing.Item`). Tests `MemoryTests.S1130_`.
- **[S-18904]** **Its item's texts** (WR-77, root [S-18900], [S-18901]): the title "Memory" alone (there is one memory); the
  subtitle in use of the total, then what is available, "24 GB of 32 GB · 8.0 GB free" (`MemoryMeter.Values`; the committed
  memory is not read by its source, so it is not shown). Tests `MemoryTests.S18904_`.
- **[S-6315]** Memory styles, `MemoryConfig.Style` (`MemoryStyle`): **Number** (the reading alone),
  **Graph behind**, **Graph below** ([S-17603]) **Gauge** ([S-6302], [S-11003]) and **Gauge, graph behind** (root [S-18910]); the Bar retired 2026-12-09 ([S-6316]). The old Graph style is Graph below.
- **[S-6316]** *(Retired 2026-12-09, owner: "disk bars and memoery bars should not be a thing either. additionally drive ring should be removed, ping signal as well, moon phase month should be removed" (WR-28): the memory has no bar; its share is its item's bar ([S-1130]).)*
- Its options are on the properties menu ([S-3719]): Style and Appearance; nothing of its own.
- **[S-2012]** A click on the card ([S-2000]) opens Task Manager (`CardOpen.TaskManager`, the system
  folder's `Taskmgr.exe`); the module decides it (`MemoryModule.Opens`, through its part's `Opens`).

Needs a manual pass: the reading on a live desktop (the share moving, each style).
