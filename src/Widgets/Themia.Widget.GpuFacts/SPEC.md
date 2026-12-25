# GPU facts (GPU-FACTS)

The family project `Themia.Widget.GpuFacts` ([S-6901], `[assembly: ThemiaWidgetFamily]`): one graphics adapter's facts, **one widget a fact**, each a
single metric on the one card (the root `SPEC.md`'s METRICS, [S-21960]..[S-21974]). Its tags are this file's; the root holds the card, the levels ([S-21968]), a part of a whole in bytes ([S-22240]), the SDK's `GpuDetailRules` ([S-2430] memory, [S-2432] [S-22241] the sensors), and the adapter line ([S-433], `GpuAdapterLine`).

Owning files: everything in this folder: `GpuKinds.cs`, `GpuCards.cs` (what each fact says, pure), `GpuMetric.cs` (module and config bases, the part
over the hub's GPU feed, the menu's adapter line, the JSON context), `Localization/Locales/` (its own
`GpuFactsStr`). Tests: `Tests/GpuCardsTests.cs`, `Tests/GpuMetricTests.cs`.

- Drawn on the system meters' card ([S-22611], owner 2026-12-25): the name, the figure, one line, a graph only of the fact itself. The rows, causes
  and pictures named below are not drawn.
- **[S-11016]** *(Retired by [S-14620]: no card of picked facts.)*
- **[S-14620]** **A widget a fact** (owner, 2026-11-20: "split all the other widgets that are alike to the weather and air facts into individual metrics too. use the same base component for all of them. you should also have the option to show trendlines as well or just the trend with arrows."): `gpuDedicatedMemory` "GPU memory", `gpuSharedMemory` "GPU shared memory", `gpuTemperature` "GPU temperature", `gpuFan` "GPU fan", `gpuClock` "GPU clock", `gpuMemoryClock` "GPU memory clock", the family **GPU facts** under System
  (`AddFolderId.GpuFacts`). Each reads the hub's GPU feed (one query a due tick for every GPU widget) and says its fact of
  the adapter ([S-22242]).
  GPU load (`gpuLoad`) retired 2026-12-11: owner, 2026-12-11, WR-58: "cpu load, memory in use, these "old" widgets are not needed anymore as they dont match the design properly anymore", "only remove the ones that have a replacement implemented already". The GPU reading (`gpu`) shows the adapter's
  load, its graph the graph on its card; a state file that still holds one drops it loudly as an unknown kind (owner: "Drop them"), and the old history it stood in for with it.
- **[S-22242]** **What each says** (`GpuCards.Of`; the figure, the one reason under it, the context, the picture, the partner rows). Only what is read is said:
  a load, a fan or a clock the driver does not report leaves its piece and its row out.
  - `gpuDedicatedMemory`: "2.2 of 8 GB", the rail; "5.8 GB free", the adapter (with several adapters it comes first); "28% used"; load, temperature, shared
    memory. Tight from 70 % used, Nearly full (short "Full") from 90. Its short name is "VRAM"; "GPU" is the temperature's and the clock's, as "CPU" is the processor's.
  - `gpuSharedMemory`: "0.21 of 16 GB", alone "214 MB" (without its unit "0.21", as the GPU memory beside it), the rail; "16 GB free", "part of the PC's memory"; "1% used"; GPU memory, load. No level.
  - `gpuTemperature`: "53 °C", its word; load, fan; the scale from 20 to 105 °C with a mark where Warm and Hot begin: the driver's own warning and
    maximum ([S-22241]), else 80 and 90 °C; clock, GPU memory.
  - `gpuFan`: "2,150 RPM", never rounded nor in thousands (the number alone where its unit has no room, its glyph where that has none), "Off" while it stands still; "load 14%"; "GPU at 53 °C"; load, clock, GPU memory.
  - `gpuClock`: "1,605 MHz", small "1.6 GHz"; "load 14%"; "GPU at 53 °C"; load, memory clock, fan.
  - `gpuMemoryClock`, a constant: "8,001 MHz"; "2.2 of 8 GB used", load; clock, GPU memory, load.

  With several adapters every card's context ends with the adapter's short name. Tests `GpuCardsTests.S22242_`.
- **[S-22243]** **Without a reading** it is "--" and why: "Reading…" before the first, "No graphics adapter" ("No adapter" on a tile), "Not reported" and the adapter's name. An
  integrated adapter's GPU memory is "None of its own, it uses the PC's memory"; its shared memory is "GPU memory, shared", "this GPU has none of its
  own". Tests `GpuCardsTests.S22243_`, `GpuMetricTests.S22243_`.
- **[S-22244]** **The load's last hour** stands under the temperature, the fan and the clock on a card from 200 high: "GPU load, last hour" (after a start
  "last 12m"), "Peak 74%", to 100 %. The series is held only while the box may show it (`FactReach.Other`); the head and the
  picture keep their place until it comes (`FactCard.Awaits`). Test `GpuCardsTests.S22244_`.
- **[S-22245]** **Every record holds in every box** ([S-21974]) and every figure is the app's formatter's. Tests `GpuCardsTests.S22245_`.
- **[S-22247]** **No card follows the width of its values** ([S-22246]): held at 100 %, 100 °C, 8,888 RPM, 8,888 MHz (the memory's clock 88,888) and the widest
  part of its memory. "Off" is another state, not a value. Test `GpuCardsTests.S22247_`.
- **[S-2431]** `Adapter`: a DXGI position, as the GPU reading's ([S-433]: the primary display's adapter by default), offered
  with two or more adapters (the GPU atoms' shared line); one that is gone shows the first; one that is no position is the
  first, loudly. Its options are on the properties menu ([S-3719]): Appearance, Adapter.
- **[S-2015]** A click on the card ([S-2000]) opens Task Manager (`CardOpen.TaskManager`); every kind declares it (`GpuKinds`, `MetricKind.Opens`, [S-14706]), as do the card menu's first line and Enter ([S-14707]).

Needs a manual pass: the cards on a live desktop (video memory under a game, a WDDM 2.4+ driver's sensors, two adapters).
