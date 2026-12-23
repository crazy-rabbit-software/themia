# Habit history

The module `habitHistory` ([S-6911]). Its tags are [S-19220]..[S-19229], this file's alone; the root
`SPEC.md` holds the host's sections and what the habit widgets share: the device-wide lists and `habits.json` ([S-1420],
the host's `HabitPool` behind `IWidgetHost.Habits` and `SettingsHost.Habits`), ticking ([S-1421]) and the reset periods
([S-1422]); the rules are the SDK's `HabitLists`, `HabitRules` and `HabitPeriods`.

Owning files: everything in this folder: `HabitHistoryModule.cs` (descriptor, glyph, view factory, menu lines, JSON
context), `HabitHistoryConfig.cs` (the list shown, its period, one grid or one per habit, rows), `HabitHeatmap.cs` (the
grid's plan, cells and sizes), `HabitHistoryView.cs` (the grid through its host) and `.Links.cs` (its days on the view's
links), `HabitHistoryMenu.cs` (its page), `Samples/` (the SDK's `SampleHabits` in the SDK's `MemoryHabitLists`),
`Preview/` (Debug renders: `--state sample|few|empty`, over lists held in memory), `Localization/Locales/` (its own
`HabitHistoryStr`; the lists', the periods' and the empty states' words are the host's `habits` area, the tracker's too).
Tests: `Tests/HabitHistoryTests.cs` (run by `tests/Themia.Modules.Tests`).

- **[S-19220]** **A habit list's last weeks as a grid** (owner, 2026-12-12, WR-85: "the style right now gives what it
  shows, but it should say how it shows it"; the habit tracker's Heatmap style showed something else than its rows, so it
  is a widget of its own, as screen time's app list became `screenTimeApps`). It reads the habit tracker's pool
  (`IWidgetHost.Habits`), points at one list (`listId`; none chosen: the device's first, one created only when there is
  none; a deleted list is not replaced) in its own cadence (`period`, `customMinutes`), and writes nothing but a tick
  ([S-19221]). Its home is Notes & tools beside the habit tracker (`AddPlacement(Notes, 1, 1)`). Its config round-trips
  through its JSON context and a copy keeps every setting. Tests `HabitHistoryTests.S19220_`.
- **[S-19221]** **The grid** (`HabitHeatmap`, the tracker's heatmap style before, [S-6409]): GitHub's calendar over the
  log, columns of seven periods, from the card's top edge ([S-19223]). Under a daily cadence the rows are the weekdays
  from the language's first day, so a column is a calendar week and the days still to come this week are blank; any
  other cadence fills its last column to the current period. One grid for the list: each cell a column of the Chart block
  ([S-6717]), the track filled from its foot in the accent to the share of habits done (`HabitHeatmap.Fill`), its tooltip
  naming the period and "3 of 5"; never an opacity per share. Or, with A grid per habit, each habit's name (Body, primary)
  over its own grid (a done period the accent, an open one the track; a tap on the current period's cell ticks it, as the
  tracker's box does, [S-1421]). A mark's corners are the family's 4, round below 8 (`HabitHeatmap.Radius`). No add
  footer and no keys. Tests `HabitHistoryTests.S19221_`.
- **[S-19222]** **Its sizes** (the tracker's [S-11532] before): one grid for the list is one height, its seven rows of
  boxes (140 on the default grid), 200..520 wide stated (relaxed, [S-12411]), a new one 300; **A grid per habit** (off by
  default, the first line of its page) draws the habits each under its name row over its own grid, four of them
  a new card's height and as many as the card reaches after ([S-14500]; no setting, root [S-20190]). A
  wider card is a longer calendar. Never under the message base's least ([S-18674], `MessageLayout.Holding`). Tests
  `HabitHistoryTests.S19222_`.
- **[S-19223]** *(A taller card shows more weeks, whole blocks only: [S-20832].)* **The cells are items of one fixed size** (WR-1..WR-6; the tracker's [S-15770] before): a cell's box is its
  mark and the 2 gap in whole grid cells (`HabitHeatmap.BoxOf`: 12 + 2 → 20 for the list's grid, 8 + 2 → 10 for a
  habit's, on the default grid), at every size of the card; the boxes touch (the gap is the padding inside them), the
  first row on the card's top edge (`ListEdge`). A taller card draws nothing larger: under the list's grid the room stays
  empty; a grid per habit is a block (its name row, a Body line in whole cells, over its seven rows) touching the next,
  every block the card reaches shown, the last cut by its foot (`HabitHeatmap.Blocks`). Each box is an item (`ItemMark`).
  Tests `HabitHistoryTests.S19223_`, `S19222_S19223_`.
- **[S-19224]** *(Whole weeks only, none cut by the right: [S-20832].)* **The weeks stand from the left edge, the next week cut by the right** (WR-4; the tracker's [S-15787]
  before): the history's whole weeks the width holds (`HabitHeatmapPlan.History`) with the current period's the last of
  them, and where the width reaches a part of one more, the next week's column, its periods still to come drawn as empty
  tracks that say and tick nothing, is cut by the right edge. Test `HabitHistoryTests.S19222_S19223_`.
- **[S-19225]** **View links** (`HoveredDate`, published and followed): under a daily cadence the cells of the list's one
  grid publish their day and stay whole for the day pointed at, the others at 0.6; a habit's own grid takes no part
  ([S-11924], [S-11926], [S-11965]).
- **[S-19226]** **Its page** (`HabitHistoryMenu`, [S-3719]): **A grid per habit**, then the
  habit widgets' one **Habit list** submenu and, under a divider, **Resets** and the custom period's **Interval**
  (`HabitMenuLines`, the tracker's too: the lists on this PC, the shown one's Name, Add a list, Delete this list always asked). Tests
  `HabitHistoryTests.S19226_`.
- **[S-19227]** **No habit to draw** is the message base in place of the grid ([S-18670]), the habit widgets' one sentence
  (`HabitStates.Empty`): "Habits are not available." (no pool) and "No habits yet." plainly, a deleted list or lists that
  could not be read as a problem. Habits are added in the tracker. Tests `HabitHistoryTests.S19227_`.
- **[S-19332]** *(Retired 2026-12-16: nothing is stretched, [S-19602]; a box is square, `HabitHeatmapPlan.Tall` is gone; each box still stands from its edge on whole device pixels to the next one's.)* **The habit history's boxes follow the stretched cells, their marks square** (`HabitHeatmap.Plan`,
  `HabitHeatmapPlan.Tall`): a box as many cells across and down as where the view was made, each stretched, the weeks the
  same; its mark the box's shorter side less the gap, centred; each box from its edge on whole device pixels to
  the next one's, so boxes of a stretched length still touch. Tests `HabitHistoryTests.S19332_`.

- **[S-20832]** **The history at every size** (WR-156, WR-157): its cells keep their size and a card shows as many whole weeks as it
  holds, from seven boxes across; a taller one the weeks before them in more bands of seven rows, 10 apart, the newest band
  first; a card too low or too narrow for them the last days in rows, today's the last, seven at least; under that how many
  habits are done ([S-20830]). A grid per habit shows whole blocks only. A larger card never shows fewer periods, but where
  the days in rows turn into weeks. Tests `HabitHistoryTests.S20832_`, `S19223_S20832_`.
- **[S-20838]** **The history in a narrow card**: under seven boxes across every height is filled with the last days in rows; a habit's
  own grid stands from 80 wide, about five letters of its name, a narrower card has the list's one grid. The part of a box
  the width leaves stands half at either side. Test `HabitHistoryTests.S20838_`.

Needs a manual pass: its min, natural and max on the live desktop (showcase views, [S-1810]); a tick in the tracker seen
in the grid at once, and a tap on a habit's current cell seen in the tracker.
