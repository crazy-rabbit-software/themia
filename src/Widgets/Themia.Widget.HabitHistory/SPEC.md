# Habit history

The module `habitHistory` ([S-6911]). Its tags are [S-19220]..[S-19229] and [S-21170]..[S-21179], this file's alone; the root
`SPEC.md` holds the host's sections and what the habit widgets share: the device-wide lists and `habits.json` ([S-1420],
the host's `HabitPool` behind `IWidgetHost.Habits` and `SettingsHost.Habits`), ticking ([S-1421]) and the reset periods
([S-1422]); the rules are the SDK's `HabitLists`, `HabitRules`, `HabitPeriods` and `HabitRecord` ([S-21930]). Its card is every system widget's ([S-22600]..[S-22613], [S-22690]).

Owning files: everything in this folder: `HabitHistoryModule.cs` (descriptor, glyph, view factory, menu lines, JSON
context), `HabitHistoryConfig.cs` (the list shown, its period, its style, its title bar), `HabitHistoryFacts.cs` (what the title bar says and each
graph draws, pure), `HabitHistoryView.cs` (over `MeterFrame`: the pool, the clock, the view's links, a tick), `HabitHistoryMenu.cs` (its page), `Samples/` (the SDK's `SampleHabits` in the SDK's `MemoryHabitLists`),
`Preview/` (Debug renders: `--state sample|few|empty`, over lists held in memory), `Localization/Locales/` (its own
`HabitHistoryStr`; the lists', the periods' and the empty states' words are the host's `habits` area, the tracker's too).
Tests: `Tests/HabitHistoryTests.cs`, `Tests/HabitHistoryFactsTests.cs` (run by `tests/Themia.Modules.Tests`).

- **[S-19220]** **How regular a habit list has been, its periods as one graph** (owner, 2026-12-12, WR-85: "the style right now gives what it
  shows, but it should say how it shows it"; the habit tracker's Heatmap style showed something else than its rows, so it
  is a widget of its own, as screen time's app list became `screenTimeApps`). It reads the habit tracker's pool
  (`IWidgetHost.Habits`), points at one list (`listId`; none chosen: the device's first, one created only when there is
  none; a deleted list is not replaced) in its own cadence (`period`, `customMinutes`), and writes nothing but a tick
  ([S-21173]). Its home is Notes & tools beside the habit tracker (`AddPlacement(Notes, 1, 1)`). Its config round-trips
  through its JSON context and a copy keeps every setting. Tests `HabitHistoryTests.S19220_`.
- **[S-21170]** **Four styles** (`HabitHistoryStyle`; owner, 2026-12-25, WR-210): Squares (a new card's), A row per habit, Dots, Blocks per day. In each the title bar
  says at its right end the share done of the last thirty periods, of every habit ("59%"), and the body is the graph alone; with the title bar hidden, or on a card too small for it,
  the graph has the whole card. Over how many periods the share is, is on hover, as is every period's date and "3 of 5". A stored style of an older build is dropped loudly.
  A new card is 300 x 130, its title bar counted. Tests `HabitHistoryFactsTests.S21170_`, `HabitHistoryTests.S21170_`.
- **[S-21171]** **Squares**: a column a week, a row a weekday from the region's first day on (`RegionFormat`), the newest week the last and no day still to come; as many weeks as fill the
  field, 53 at most. The more of the habits were done the stronger the accent; today's is whole; nothing done is the track. Another period than a day fills columns of seven to the
  current one. A field under 35 high has the last periods beside each other, one a single week wide under each other. Tests `HabitHistoryFactsTests.S21171_`.
- **[S-21172]** **Dots**: the same grid, the more done the larger the dot. Tests `HabitHistoryFactsTests.S21171_`.
- **[S-21173]** **A row per habit**: its last fourteen periods as cells over the whole width, done quiet, the current one whole, missed the track. From 200 wide the name stands before the row,
  and as many habits as have a line of 22; a narrower field has the rows without names. A click on a habit's current cell ticks it, one write through the pool's path ([S-1421]). Tests `HabitHistoryFactsTests.S21173_`.
- **[S-21174]** **Blocks per day**: a column a period, 21 or in a field under 200 wide 12, a block from the foot for each habit done; one bar as high where the habits are too many
  for blocks; none done keeps a foot. Tests `HabitHistoryFactsTests.S21174_`.
- **[S-19225]** **View links** (`HoveredDate`, published and followed): under a daily cadence the periods of the squares, the dots and the blocks publish their day; the day pointed at keeps
  its strength and the others step back ([S-11902], [S-11924]). A habit's own cells publish nothing ([S-11965]). Tests `HabitHistoryFactsTests.S19225_`.
- **[S-19226]** **Its page** (`HabitHistoryMenu`, [S-3719]): its style on the Layout tab ([S-21170]) and the
  habit widgets' one **Habit list** submenu and, under a divider, **Resets** and the custom period's **Interval**
  (`HabitMenuLines`, the tracker's too: the lists on this PC, the shown one's Name, Add a list, Delete this list always asked). Tests
  `HabitHistoryTests.S19226_`.
- **[S-19227]** **No habit to draw** is the message base in place of the grid ([S-18670]), the habit widgets' one sentence
  (`HabitStates.Empty`): "Habits are not available" (no pool) plainly, for an empty list "No habits yet", on a small card "No habits" ([S-22523]), a deleted list or lists that
  could not be read as a problem. A message of one sentence has no closing stop. Tests `HabitHistoryTests.S19227_`.

*(Retired 2026-12-25 with the two grids, WR-210: [S-19221], [S-21940]..[S-21944].)*

Needs a manual pass: its min, natural and max on the live desktop (showcase views, [S-1810]); a tick in the tracker seen
in the grid at once, and a tap on a habit's current cell seen in the tracker.
