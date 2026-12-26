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

## GPU facts (GPU-FACTS)

The family project `Themia.Widget.Gpu` ([S-6901], `[assembly: ThemiaWidgetFamily]`): one graphics adapter's facts, **one widget a fact**, each a
single metric on the one card (the root `SPEC.md`'s METRICS, [S-21960]..[S-21974]). Its tags are this file's; the root holds the card, the levels ([S-21968]), a part of a whole in bytes ([S-22240]), the SDK's `GpuDetailRules` ([S-2430] memory, [S-2432] [S-22241] the sensors), and the adapter line ([S-433], `GpuAdapterLine`).

Owning files: everything in this folder: `GpuKinds.cs`, `GpuCards.cs` (what each fact says, pure), `GpuMetric.cs` (module and config bases, the part
over the hub's GPU feed, the menu's adapter line, the JSON context), `Localization/Locales/` (its own
`GpuStr`). Tests: `Tests/GpuCardsTests.cs`, `Tests/GpuMetricTests.cs`.

- Drawn on the system meters' card ([S-22611], owner 2026-12-25): the name, the figure, one line, a graph only of the fact itself.
- **[S-14620]** **A widget a fact** (owner, 2026-11-20: "split all the other widgets that are alike to the weather and air facts into individual metrics too. use the same base component for all of them. you should also have the option to show trendlines as well or just the trend with arrows."): `gpuDedicatedMemory` "GPU memory", `gpuSharedMemory` "GPU shared memory", `gpuTemperature` "GPU temperature", `gpuFan` "GPU fan", `gpuClock` "GPU clock", `gpuMemoryClock` "GPU memory clock", the family **GPU facts** under System
  (`AddFolderId.GpuFacts`). Each reads the hub's GPU feed (one query a due tick for every GPU widget) and says its fact of
  the adapter ([S-22242]).
  GPU load (`gpuLoad`) retired 2026-12-11: owner, 2026-12-11, WR-58: "cpu load, memory in use, these "old" widgets are not needed anymore as they dont match the design properly anymore", "only remove the ones that have a replacement implemented already". The GPU reading (`gpu`) shows the adapter's
  load, its graph the graph on its card; a state file that still holds one drops it loudly as an unknown kind (owner: "Drop them"), and the old history it stood in for with it.
- **[S-22242]** **What each says** (`GpuCards.Of`; the figure, the one reason under it, the context). Only what is read is said:
  a load, a fan or a clock the driver does not report leaves its piece out.
  - `gpuDedicatedMemory`: "2.2 of 8 GB"; "5.8 GB free", the adapter. Tight from 70 % used, Nearly full (short "Full") from 90. Its short name is "VRAM";
    "GPU" is the temperature's and the clock's, as "CPU" is the processor's.
  - `gpuSharedMemory`: "0.21 of 16 GB", alone "214 MB"; "16 GB free", "part of the PC's memory". No level.
  - `gpuTemperature`: "53 °C", its word; load, fan. Warm and Hot begin at the driver's own warning and maximum ([S-22241]), else at 80 and 90 °C.
  - `gpuFan`: "2,150 RPM", never rounded nor in thousands, "Off" while it stands still; "load 14%"; "GPU at 53 °C".
  - `gpuClock`: "1,605 MHz", small "1.6 GHz"; "load 14%"; "GPU at 53 °C".
  - `gpuMemoryClock`, a constant: "8,001 MHz"; "2.2 of 8 GB used", load.

  With several adapters every card's context ends with the adapter's short name. Tests `GpuCardsTests.S22242_`.
- **[S-22243]** **Without a reading** it is "--" and why: "Reading…" before the first, "No graphics adapter" ("No adapter" on a tile), "Not reported" and the adapter's name. An
  integrated adapter's GPU memory is "None of its own, it uses the PC's memory"; its shared memory is "GPU memory, shared", "this GPU has none of its
  own". Tests `GpuCardsTests.S22243_`, `GpuMetricTests.S22243_`.
- **[S-22245]** **Every record holds in every box** ([S-21974]) and every figure is the app's formatter's. Tests `GpuCardsTests.S22245_`.
- **[S-22247]** **No card follows the width of its values** ([S-22246]): held at 100 %, 100 °C, 8,888 RPM, 8,888 MHz (the memory's clock 88,888) and the widest
  part of its memory. "Off" is another state, not a value. Test `GpuCardsTests.S22247_`.
- **[S-2431]** `Adapter`: a DXGI position, as the GPU reading's ([S-433]: the primary display's adapter by default), offered
  with two or more adapters (the GPU atoms' shared line); one that is gone shows the first; one that is no position is the
  first, loudly. Its options are on the properties menu ([S-3719]): Appearance, Adapter.
- **[S-2015]** A click on the card ([S-2000]) opens Task Manager (`CardOpen.TaskManager`); every kind declares it (`GpuKinds`, `MetricKind.Opens`, [S-14706]), as do the card menu's first line and Enter ([S-14707]).

Needs a manual pass: the cards on a live desktop (video memory under a game, a WDDM 2.4+ driver's sensors, two adapters).
