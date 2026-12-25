# CPU facts (CPU-FACTS)

The family project `Themia.Widget.CpuFacts` ([S-6901], `[assembly: ThemiaWidgetFamily]`): the processor's facts, **one widget a fact**, each a
single metric on the one card (the root `SPEC.md`'s METRICS, [S-21960]..[S-21974]). Its tags are this file's; the root holds the sheet's rules, the SDK's `CpuDetailRules` ([S-2405] the facts, [S-2406] the clock, [S-2434]..[S-2436] and [S-2407] the temperature).

Owning files: everything in this folder: `CpuKinds.cs` (the kinds as data: id, key, glyph, class, the name, the
name and description on the add page, search words, the removed card's row), `CpuMetric.cs` (the module and config
bases, the part over the hub's feeds, the JSON context), `CpuCards.cs` (what each card says, pure), `Preview/` (the debug renders' states), `Localization/Locales/` (its own `CpuFactsStr`). Tests: `Tests/CpuMetricTests.cs`, `Tests/CpuCardsTests.cs`.

- Drawn on the system meters' card ([S-22611], owner 2026-12-25): the name, the figure, one line, a graph only of the fact itself. The rows, causes
  and pictures named below are not drawn.
- **[S-11012]** *(Retired by [S-14610]: no card of picked facts.)*
- **[S-14610]** **A widget a fact** (owner, 2026-11-20: "split all the other widgets that are alike to the weather and air facts into individual metrics too. use the same base component for all of them. you should also have the option to show trendlines as well or just the trend with arrows."): `cpuSpeed` "CPU speed", `cpuBaseSpeed` "CPU base speed", `cpuCoreCount` "CPU core count", `cpuLogical` "Logical processors", `cpuProcesses` "Processes", `cpuThreads` "Threads", `cpuHandles` "Handles", `cpuUptime` "Up time", `cpuTemperature` "CPU temperature", in the old card's order, the family **CPU
  facts** under System (`AddFolderId.CpuFacts`). Each reads the hub's counts and processor feeds (in the hub's read
  order, one tick's figures, [S-2501]; the processor's read is a new reading) and is one card ([S-21975]).
- **[S-21975]** **What each card says** (`CpuCards`, on the one card's record, [S-21961]). Temperature: its level, the load, which sensor; the scale
  from 20 to 110 °C with the two levels; the load's last hour. Speed: against the base, the base, the load. Up time: since when (a weekday
  within the week, a date before it, never without "since" or "last restart"), in two units from an hour and in minutes under it, on a week's rail
  from three hours until the week is full. Base speed, cores, logical processors, processes, threads and handles are constants:
  a count and what it belongs to (on a small card one phrase of it; six digits at 160 x 60 leave it none); processes and threads have the room of
  1,000 and 10,000. Processes names the busiest program. From the heights the card has for them, what uses the processor most
  is listed with its icons (temperature, speed, processes). What Windows does not say is "--", "Not reported", and on the temperature that
  the PC has no sensor for it. The load's hour and the list of programs are read only while the card's box shows them ([S-21971]). Tests
  `CpuCardsTests.S21975_`.
- **[S-2011]** A click on the card ([S-2000]) opens Task Manager (`CardOpen.TaskManager`); every kind declares it (`CpuKinds`, `MetricKind.Opens`, [S-14706]), as do the card menu's first line and Enter ([S-14707]).
- **[S-14615]** **CPU load** (`cpuLoad`) *(retired 2026-12-11)*: owner, 2026-12-11, WR-58: "cpu load, memory in use, these "old" widgets are not needed anymore as they dont match the design properly anymore", "only remove the ones that have a replacement implemented already". The CPU reading (`cpu`) shows the load, its graph
  the graph on its card; a state file that still holds one drops it loudly as an unknown kind (owner: "Drop them"), and the old history it stood in for with it.

Needs a manual pass: the cards on a live desktop (the clock moving with load, a thermal zone or a tool's package sensor).
