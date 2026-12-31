# CPU

The module `cpu` ([S-6911]): is the processor busy, and with what. Its tags are this file's alone; the root `SPEC.md` holds the
meters' card ([S-20950]..[S-20966]), which decides what stands where at every size, the title bar ([S-20290]) and the system hub
([S-2500]..[S-2513]).

Owning files: everything in this folder: `CpuModule.cs` (descriptor, sizing, JSON context), `CpuConfig.cs` (what it asks the hub),
`CpuMeter.cs` (its reading as the card's facts, `CpuMeter.Say`, pure), `Localization/Locales/` (its own `CpuStr`). It has no view of its own:
`MeterCard` over `CpuMeter`. Tests: `Tests/CpuTests.cs`.

- Drawn on the system meters' card in its three styles ([S-22600]..[S-22612], owner 2026-12-25): name and figure, the graph, one line at most. Where a line
  below speaks of rows, programs, a peak or a second figure on the card, that is said on hover or not at all.
- **[S-1140]** CPU: percent of all cores (`GetSystemTimes` delta, shared per tick [S-643]). It leads with the load; under it how busy the
  span was and how warm the processor runs ("Average 30%, 52 °C"), at the end its peak; then what uses it most, by program ([S-20964]),
  and its facts: the temperature, the speed now beside the base speed, how long the PC has been running ("2d 5h", [S-22030]). What Windows does
  not report is not said. A departure from the design (2026-12-24): the line never names the program that keeps the processor busy, however
  much it takes. It would have every small card read all processes at each tick; programs are named by the rows of a larger card and by the
  Top processes list. Tests `CpuTests.S1140_`.
- Its options are on the properties menu ([S-3719]): the time span ([S-20965]), the title bar's and the card's.
- **[S-2010]** A click on the card ([S-2000]) opens Task Manager (`CardOpen.TaskManager`, the system
  folder's `Taskmgr.exe`); the module decides it (`CpuModule.Opens`, through its part's `Opens`).
- **[S-17479]** The CPU cores widget is gone (owner, 2026-12-08: "cpu cores view and gpu engines should also go away."): a
  placed one becomes this reading where it stood, alone (`CpuMerges`, `MergeFrom`, `MergeFold.Alone`; its style, span and chart look
  dropped by the load, loudly). Tests `CpuMergeTests.S17479_`.

Needs a manual pass: the reading on a live desktop (the load moving, the programs of a large card).
- **[S-22610]** **Show each processor** (`CpuConfig.Processors`, off): in the graph style each logical processor's own history in place of
  the whole's (root [S-24834]), on a card too small for them a bar each with its load now. The time span and the graph type are of them. Read only while a card shows them (`SystemSource.CpuCores`).

## CPU facts (CPU-FACTS)

The family project `Themia.Widget.Cpu` ([S-6901], `[assembly: ThemiaWidgetFamily]`): the processor's facts, **one widget a fact**, each a
single metric on the one card (the root `SPEC.md`'s METRICS, [S-21960]..[S-21974]). Its tags are this file's; the root holds the sheet's rules, the SDK's `CpuDetailRules` ([S-2405] the facts, [S-2406] the clock, [S-2434]..[S-2436] and [S-2407] the temperature).

Owning files: everything in this folder: `CpuKinds.cs` (the kinds as data: id, key, glyph, class, the name, the
name and description on the add page, search words, the removed card's row), `CpuMetric.cs` (the module and config
bases, the part over the hub's feeds, the JSON context), `CpuCards.cs` (what each card says, pure), `Preview/` (the debug renders' states), `Localization/Locales/` (its own `CpuStr`). Tests: `Tests/CpuMetricTests.cs`, `Tests/CpuCardsTests.cs`.

- Drawn on the system meters' card ([S-22611], owner 2026-12-25): the name, the figure, one line, a graph only of the fact itself.
- **[S-14610]** **A widget a fact** (owner, 2026-11-20: "split all the other widgets that are alike to the weather and air facts into individual metrics too. use the same base component for all of them. you should also have the option to show trendlines as well or just the trend with arrows."): `cpuSpeed` "CPU speed", `cpuBaseSpeed` "CPU base speed", `cpuCoreCount` "CPU core count", `cpuLogical` "Logical processors", `cpuProcesses` "Processes", `cpuThreads` "Threads", `cpuHandles` "Handles", `cpuUptime` "Up time", `cpuTemperature` "CPU temperature", in the old card's order, the family **CPU
  facts** under System (`AddFolderId.CpuFacts`). Each reads the hub's counts and processor feeds (in the hub's read
  order, one tick's figures, [S-2501]; the processor's read is a new reading) and is one card ([S-21975]).
- **[S-21975]** **What each card says** (`CpuCards`, on the one card's record, [S-21961]). Temperature: its level, the load, which sensor.
  Speed: against the base, the base, the load. Up time: since when (a weekday
  within the week, a date before it, never without "since" or "last restart"), in two units from an hour and in minutes under it. Base speed, cores, logical processors, processes, threads and handles are constants:
  a count and what it belongs to; processes and threads have the room of
  1,000 and 10,000. Processes names the busiest program, for which alone the list of programs is read ([S-21971]). What Windows does not say is "--", "Not reported", and on the temperature that
  the PC has no sensor for it. Tests
  `CpuCardsTests.S21975_`.
- **[S-2011]** A click on the card ([S-2000]) opens Task Manager (`CardOpen.TaskManager`); every kind declares it (`CpuKinds`, `MetricKind.Opens`, [S-14706]), as do the card menu's first line and Enter ([S-14707]).
- **[S-14615]** **CPU load** (`cpuLoad`) *(retired 2026-12-11)*: owner, 2026-12-11, WR-58: "cpu load, memory in use, these "old" widgets are not needed anymore as they dont match the design properly anymore", "only remove the ones that have a replacement implemented already". The CPU reading (`cpu`) shows the load, its graph
  the graph on its card; a state file that still holds one drops it loudly as an unknown kind (owner: "Drop them"), and the old history it stood in for with it.

Needs a manual pass: the cards on a live desktop (the clock moving with load, a thermal zone or a tool's package sensor).
