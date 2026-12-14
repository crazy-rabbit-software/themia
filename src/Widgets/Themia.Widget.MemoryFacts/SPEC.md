# Memory facts (MEMORY-FACTS)

The family project `Themia.Widget.MemoryFacts` ([S-6901], `[assembly: ThemiaWidgetFamily]`): the memory's facts, **one widget a fact**, each a
single metric on the item bases (the root `SPEC.md`'s single metric, [S-19400]..[S-19404], [S-14602]..[S-14607]: its
style, its default, its trend, its sizing). Its tags are this file's; the root holds the sheet's rules, the SDK's `MemoryDetailRules` ([S-2408], [S-2409] the page files).

Owning files: everything in this folder: `MemoryKinds.cs`, `MemoryMetric.cs` (module and config bases, the part over the
hub's performance feed, the JSON context), `Localization/Locales/` (its own `MemoryFactsStr`).
Tests: `Tests/MemoryMetricTests.cs`.

- **[S-11017]** *(Retired by [S-14630]: no card of picked facts.)*
- **[S-14630]** **A widget a fact** (owner, 2026-11-20: "split all the other widgets that are alike to the weather and air facts into individual metrics too. use the same base component for all of them. you should also have the option to show trendlines as well or just the trend with arrows."): `memoryAvailable` "Available memory", `memoryCommitted` "Committed memory", `memoryCached` "Cached memory", `memoryPagedPool` "Paged pool", `memoryNonPagedPool` "Non-paged pool", `memoryPageFile` "Page file", the family **Memory facts** under System
  (`AddFolderId.MemoryFacts`). Each reads the hub's performance figures and draws its fact. Trends ([S-14603]): available
  memory, committed memory, cached memory, paged pool, non-paged pool and page file an arrow from the last two readings the
  card saw (no history kept).
  Memory in use (`memoryInUse`) retired 2026-12-11: owner, 2026-12-11, WR-58: "cpu load, memory in use, these "old" widgets are not needed anymore as they dont match the design properly anymore", "only remove the ones that have a replacement implemented already". The memory reading (`memory`)
  shows the share in use, its graph its Graph below and Graph behind styles; a state file that still holds one drops it loudly as an unknown kind (owner: "Drop them"), and the old history it stood in for with it.
- **[S-2013]** A click on the card ([S-2000]) opens Task Manager (`CardOpen.TaskManager`); every kind declares it (`MemoryKinds`, `MetricKind.Opens`, [S-14706]), as do the card menu's first line and Enter ([S-14707]).

Needs a manual pass: the cards on a live desktop (memory moving under load, a machine without a page file).
