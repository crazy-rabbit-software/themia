# GPU

The module `gpu` ([S-6911]): one graphics adapter's load, its last hour and its facts: is it busy, is its memory full, is it
hot. Its details one by one are `gpuFacts`. Its tags are this file's alone; the root `SPEC.md` holds the host's sections and
what the meters share (the card that decides what stands where at every size [S-20950]..[S-20966], the meter framework [S-1120]..[S-1126], [S-1762], the system hub [S-2500]..[S-2513], the row of a fact
[S-21003]); the sampler and the load's rules are the host's and the SDK's with their root tags ([S-430] the load and the
adapter's short name, [S-431] DXGI and the counters, [S-434] the busiest engine, [S-435] NVML, `GpuRules`), the adapter line
the shared one ([S-2431], `GpuAdapterLine`).

Owning files: everything in this folder: `GpuModule.cs` (descriptor, view factory, menu lines,
JSON context), `GpuConfig.cs` (its adapter and what it asks the hub, `IReadsSystem`), `GpuMeter.cs` (the
reading as the card's facts, `GpuMeter.Say`, pure; the adapter's series, its name and whether it is there), `GpuFacts.cs` (its rows
and the line under the load, pure), `GpuMenu.cs` (its properties menu: the adapter, the time span), `Localization/Locales/`
(its own `GpuStr`, its new words English until translated). There is no view of its own: `MeterCard` over `GpuMeter`. Tests: `Tests/` (run by `tests/Themia.Modules.Tests`).

- One design, no styles: root [S-21400]. No view of the engines and none of the cores ([S-17471]).
- Drawn on the system meters' card in its three styles ([S-22600]..[S-22612], owner 2026-12-25): name and figure, the graph, one line at most. Where a line
  below speaks of rows, programs, a peak or a second figure on the card, that is said on hover or not at all.
- **[S-21390]** **Its facts** (`GpuFacts.Rows`), rows in the order a larger card adds them: Memory (used of total, with its track),
  Temperature, Shared memory (with its track; "Shared" where the row is narrow), Fan. A fact the driver does not report has no
  row, never "--"; a fan at 0 is a reading. An integrated adapter has no memory of its own: the system memory it uses is its
  Memory and is not said twice. The adapter's name is never a fact. Every live figure is held at its widest (a load at 100%, a
  temperature at three digits, memory at the whole of it, a fan at four digits), so a card's form never follows the load. Tests `GpuFactsTests.S21390_`.
- **[S-21391]** **The line under the load** (`GpuFacts.Context`): "2.2 of 8 GB memory, 53 °C", else without the temperature,
  each a part of the one before, so a wider card only adds; the amount never stands without its word, a card too narrow for both says "Memory 28%", a last resort ([S-20952]); with no memory read the average over the span. A row that says a part takes it out of the line: under the memory's row it is "53 °C, average 25%", else "53 °C"; under the temperature's too it is "Average 25% in the last hour". Tests `GpuFactsTests.S21391_`.
- **[S-21392]** **What the card says** (`GpuMeter.Say`): the load and its track, the line above, its peak over the span, its graph always
  on the scale of 0 to 100%, never on its own peak, so a low load leaves room over it and that room is the reading; two of its rows stand from 300 x 200 on, the others as the card grows. Without an adapter "--" and why, "No adapter" where the
  sentence has no room. Tests `GpuFactsTests.S21392_`.
- **[S-432]** Pressure colours the leading figure: Caution from 70% load, Critical from 90% (`MeterPressures`, [S-1123]); nothing
  else on the card is coloured, its graph stays in the accent.
- **[S-433]** One adapter per widget (user decision; a laptop's two GPUs are two widgets):
  `GpuConfig.Adapter`, a DXGI position (software adapters left out). DXGI lists the adapter driving
  the primary display first, so the default 0 is that one, else the first; a negative position is
  repaired to 0, loudly. The Adapter choice on the properties menu names each adapter and is offered only with two or more
  (the GPU details' line, [S-2431]). No adapter at all, or a chosen one that is not there (an eGPU
  unplugged), says why under "--" ([S-1940]), with no graph and no rows; the reason in full is its tooltip. No panels, no stacking. Render `--state unavailable`.
- **[S-436]** Read on the hub's one cadence, every second ([S-2503]). Choosing another adapter
  watches that adapter's own series, so its history is its own.
- **[S-18903]** **Its title** (WR-77): "GPU", with the chosen adapter's short name in brackets only where the PC has more than one
  adapter ("GPU (RTX 4070)", `GpuRules.ShortName`, `GpuTexts.Thing`); a title longer than its bar ends in the bar's ellipsis, and
  the name is not repeated under it. Tests `GpuTextsTests.S18903_`.
- **[S-1200]** Its options are on the properties menu ([S-3719]), no settings page: the Adapter choice ([S-433]), the time span ([S-20965]), the title
  bar's and the card's.
- **[S-2014]** A click on the card ([S-2000]) opens Task Manager (`CardOpen.TaskManager`, the system
  folder's `Taskmgr.exe`); the module decides it (`GpuModule.Opens`, through `GpuMeter.Opens`).
- **[S-17471]** The GPU engines widget is gone (owner, 2026-12-08: "cpu cores view and gpu engines should also go away."): a
  placed one becomes this reading where it stood, alone, on the same adapter (`GpuMerges`, `MergeFrom`, `MergeFold.Alone`).
  Its row per engine type (3D, Copy, Video encode, Video decode) has no successor. Tests `GpuMergeTests.S17471_`.

Needs a manual pass: the meter on a live desktop (a game or a video moving the load, two
adapters and the choice between them, an eGPU unplugged).
