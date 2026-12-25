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
- **[S-6311]** *(Retired 2026-12-23 by [S-20959], WR-171: its styles Value, Graph behind, Graph below, Gauge and Gauge with graph are gone; the
  box decides. A saved one loads as it is now, said in the log.)*
- Its options are on the properties menu ([S-3719]): the time span ([S-20965]), the title bar's and the card's.
- **[S-2010]** A click on the card ([S-2000]) opens Task Manager (`CardOpen.TaskManager`, the system
  folder's `Taskmgr.exe`); the module decides it (`CpuModule.Opens`, through its part's `Opens`).
- **[S-17479]** The CPU cores widget is gone (owner, 2026-12-08: "cpu cores view and gpu engines should also go away."): a
  placed one becomes this reading where it stood, alone (`CpuMerges`, `MergeFrom`, `MergeFold.Alone`; its style, span and chart look
  dropped by the load, loudly). Tests `CpuMergeTests.S17479_`.

Needs a manual pass: the reading on a live desktop (the load moving, the programs of a large card).
- **[S-22610]** **Show each processor** (`CpuConfig.Processors`, off): in the Bars style a bar for each logical processor with its load now, in place of
  the hour. Read only while a card shows them (`SystemSource.CpuCores`).
