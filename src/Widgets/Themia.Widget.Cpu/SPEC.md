# CPU (reading)

The module `cpu` ([S-6911]): processor load across all cores, the reading alone. Its tags are this
file's alone; the root `SPEC.md` holds the host's sections and what the system atoms share (the atoms
[S-11000]..[S-11009], the meter framework [S-1120]..[S-1123], the gauge [S-6302], the readouts' rule
[S-6330], the system hub [S-2500]..[S-2513]). The id `cpu` stays the reading's when the old CPU card
was split (2026-11-12): its history is its own Graph below and Graph behind styles (the CPU load metric, `cpuLoad`, retired 2026-12-11, WR-58), its cores were `cpuCores` (gone, [S-17479]), its details `cpuFacts`; the
old card's look is the ready-made group "CPU" ([S-11090]).

Owning files: everything in this folder: `CpuModule.cs` (descriptor, sizing, view factory, JSON
context), `CpuConfig.cs` (its styles and what it asks the hub, `IReadsSystem`), `CpuMeter.cs` (its reading
on the SDK's `MeterSource`: the pressure, the look per style), `CpuView.cs` (its own view on the item and gauge bases,
[S-17862]; `Preview/CpuView.Preview.cs` its render states), `Localization/Locales/` (its own
`CpuStr`, its style names included). Tests: `Tests/CpuTests.cs` (run by `tests/Themia.Modules.Tests`);
what the hub reads is the module host's `MeterHostTests` (`S6310_`).

- **[S-1140]** CPU: percent of all cores (`GetSystemTimes` delta, shared per tick [S-643]); its Number style is the
  device item ([S-17190], owner 2026-12-08, pick "A: device item"): the processor glyph, "CPU" over its speed now and its
  temperature where Windows reports one ("3.41 GHz · 52 °C", `CpuMeter.Detail` over the hub's processor figures, which
  this style alone asks for), the load at the end, its number over its unit ([S-17600]), and its bar at the item's side ([S-17180]); one item tall (60), 237 wide at least,
  a new one 300 (`MeterSizing.Item`). Tests `CpuTests.S1140_`.
- **[S-6311]** CPU styles, `CpuConfig.Style` (`CpuStyle`): **Number** (the reading alone), **Gauge** and **Gauge, graph behind** (root [S-18910])
  ([S-6302], [S-11003], [S-17844]: the 240-degree dial and its reading one face scaled as one, 160 × 130 natural, in whole cells; in every other card the gauge base's forms, root [S-20720]). The old Graph, All cores,
  Core grid and Core graphs styles are the CPU history and CPU cores atoms.
- Its options are on the properties menu ([S-3719]): Style and Appearance; nothing of its own.
- **[S-2010]** A click on the card ([S-2000]) opens Task Manager (`CardOpen.TaskManager`, the system
  folder's `Taskmgr.exe`); the module decides it (`CpuModule.Opens`, through its part's `Opens`).
- **[S-17479]** The CPU cores widget is gone (owner, 2026-12-08: "cpu cores view and gpu engines should also go away."): a
  placed one becomes this reading where it stood, alone, in its first style, Number (`CpuMerges`, `MergeFrom`,
  `MergeFold.Alone`, the style set; its span and chart look dropped by the load, loudly). Its bar, ring or graph per
  logical processor has no successor. Tests `CpuMergeTests.S17479_`.

Needs a manual pass: the reading on a live desktop (the load moving, both styles).
