# Habit history

The module `habitHistory` ([S-6911]). Its tags are [S-19220]..[S-19229] and [S-21940]..[S-21949], this file's alone; the root
`SPEC.md` holds the host's sections and what the habit widgets share: the device-wide lists and `habits.json` ([S-1420],
the host's `HabitPool` behind `IWidgetHost.Habits` and `SettingsHost.Habits`), ticking ([S-1421]) and the reset periods
([S-1422]); the rules are the SDK's `HabitLists`, `HabitRules`, `HabitPeriods` and `HabitRecord` with `HabitShades` ([S-21930]..[S-21933]).

Owning files: everything in this folder: `HabitHistoryModule.cs` (descriptor, glyph, view factory, menu lines, JSON
context), `HabitHistoryConfig.cs` (the list shown, its period, its style, its title bar), `HabitHistoryLayout.cs` (the
arrangement by its box, pure), `HabitHistoryView.cs` (the title bar, the pool and the clock) and `.Links.cs` (its days on the view's
links), `HabitHistoryCard.cs` (the body drawn), `HabitLinesView.cs` (the habits' rows) and `HabitSquares.cs` (the squares and the day bars), `HabitHistoryMenu.cs` (its page), `Samples/` (the SDK's `SampleHabits` in the SDK's `MemoryHabitLists`),
`Preview/` (Debug renders: `--state sample|few|empty`, over lists held in memory), `Localization/Locales/` (its own
`HabitHistoryStr`; the lists', the periods' and the empty states' words are the host's `habits` area, the tracker's too).
Tests: `Tests/HabitHistoryTests.cs`, `Tests/HabitHistoryLayoutTests.cs` (run by `tests/Themia.Modules.Tests`).

- **[S-19220]** **How regular a habit list has been, its weeks as a grid** (owner, 2026-12-12, WR-85: "the style right now gives what it
  shows, but it should say how it shows it"; the habit tracker's Heatmap style showed something else than its rows, so it
  is a widget of its own, as screen time's app list became `screenTimeApps`). It reads the habit tracker's pool
  (`IWidgetHost.Habits`), points at one list (`listId`; none chosen: the device's first, one created only when there is
  none; a deleted list is not replaced) in its own cadence (`period`, `customMinutes`), and writes nothing but a tick
  ([S-19221]). Its home is Notes & tools beside the habit tracker (`AddPlacement(Notes, 1, 1)`). Its config round-trips
  through its JSON context and a copy keeps every setting. Tests `HabitHistoryTests.S19220_`.
- **[S-19221]** **The squares** (`HabitSquares`; owner's "Keep the grids"; until 2026-12-23 a square was filled from its foot, never an
  opacity per share: changed on purpose, a part-filled square of 12 reads as a mark of its own, five shades read as more and less): a
  square of the list's grid is one of five shades of the share of the habits done in its period ([S-21932]): a hairline for none, then the
  accent at four strengths, the whole accent for all. A miss is the absence of the accent, never a colour of its own. A square's tooltip names
  the period and "3 of 5". A habit's own square is the whole accent in the habit's running streak, the accent's quiet strength on any
  other day done, the track alone on a day missed: the days done are the loudest; a tap on the current one ticks it, one write through the pool's path, as the tracker's check does
  ([S-1421]). The current period has a ring, 1 px, 2 off its square. No keys.
- **[S-21940]** **The arrangement by its box** (`HabitHistoryLayout`, `HabitHistoryCard`): from 220x170 on its title bar "Habit history" with the figure "59 % in
  30 days" and, where it stands whole, ", as in the 30 before" or ", 52 % before" ([S-21930]; the longest that fits whole beside the whole title, the
  share alone before nothing); rolled up the bar's overview says the same, which stands before the title's letters; the user may hide the bar or put it at the foot. Without one the figure has the body's first line by the habit widgets' one ladder ([S-21933]); where "100%" has no room at the least type the kind's glyph stands with the line in its tooltip ([S-21930]). A new card is
  300x200, per habit 300x330. Under the figure, each part under what stood before, so nothing leaves as the box grows: the last days as bars (beside the line from 30 high,
  under it from 60), where seven squares fit the weeks, then their months, the legend, the habits. Lengths that hold text grow with the text size. Walked over every box from what
  is drawn: nothing leaves the card, a box that holds another never says less, on a transparent card too. Tests `HabitHistoryWalkTests`, `HabitHistoryLayoutTests.S21940_`.
- **[S-21941]** **The weeks**: a column is a week, a row a weekday from the region's first day on (`RegionFormat`), the newest week the last;
  another period than a day fills columns of seven to the current one, with no names. A square is 8, 2 apart; 10, 12 or 16 only in a card so large that a year stands
  whole at that size and every habit under it, by the box alone: the count of weeks never falls as the box grows. At most 53 weeks. A period before the first tick is no data and has no square: a young list
  begins at the left beside the weekdays' letters and grows to the right; weeks the card has no room for end on its right inset; a whole year begins at the letters too. A transparent card keeps 3 for today's ring.
  Over the grid the months' names, one where a week's first day enters a new month and never nearer than a name's room, near the grid's end moved to end with it, never cut; before it M, W and F.
  Tests `HabitHistoryLayoutTests.S21941_`, `HabitHistoryWalkTests.S21941_`.
- **[S-21942]** **The legend and the habits** under the list's grid: "none", the five shades, "all" (too narrow for the words, the shades). Under it the habits as rows (`HabitLinesView`), the least done
  first, which no word in the card says: from 260 wide the name, a bar and "10 of 30", narrower the name over its bar and "10/30". The bar takes the room between the longest name and the figure, 60 at least. A list longer than its card is
  cut by the foot and fades there as every list does, the rest a scroll away. Where every habit stands, from 560 wide, Run, Best and Year in columns under their titles; a habit never done has nothing in them.
  **The room a whole year leaves at its right** is the habits' from 190 on, from the card's first line down, or larger squares': the arrangement that names more of the habits, then the one with their columns, then the larger squares. While no row stands
  "Least: Journal" is at the legend's right or under it; habits all done as often have no least. The room under a short list stays empty. Tests `HabitHistoryLayoutTests.S21942_`, `HabitHistoryWalkTests.S21942_`.
- **[S-21943]** **Styles**: **Together** (one grid for the list; a new card's) and **Per habit**: every habit's own line, 24 high, its name and at the right "7 days · best 16 · 28/30",
  as much of that as stands beside a name of 104 and a run of three figures, "0/30" alone for one never done; under the first ones, in the list's order, their own weeks, as many as fit once every habit has its line,
  the first always, with the months over it; the squares grow as the list's do, where every habit's year still stands. Where not every habit has a line the last says "2 more"; a card with no room for that, and one under 100 wide or 170 high, has the list's own forms. Tests
  `HabitHistoryTests.S21943_`, `HabitHistoryLayoutTests.S21943_`, `HabitHistoryWalkTests.S21943_`.
- **[S-21944]** **A list begun today** says "50 % today", not "in 1 day". Tests `HabitHistoryTests.S21940_`.
- **[S-19225]** **View links** (`HoveredDate`, published and followed): under a daily cadence the squares of the list's one
  grid publish their day and stay at their own strength for the day pointed at, the others at 0.6 of it; a habit's own grid takes no part
  ([S-11924], [S-11926], [S-11965]).
- **[S-19226]** **Its page** (`HabitHistoryMenu`, [S-3719]): its style on the Style tab ([S-21943]) and the
  habit widgets' one **Habit list** submenu and, under a divider, **Resets** and the custom period's **Interval**
  (`HabitMenuLines`, the tracker's too: the lists on this PC, the shown one's Name, Add a list, Delete this list always asked). Tests
  `HabitHistoryTests.S19226_`.
- **[S-19227]** **No habit to draw** is the message base in place of the grid ([S-18670]), the habit widgets' one sentence
  (`HabitStates.Empty`): "Habits are not available" (no pool) plainly, for an empty list "No habits yet", on a small card "No habits" ([S-22523]), a deleted list or lists that
  could not be read as a problem. A message of one sentence has no closing stop. Tests `HabitHistoryTests.S19227_`.
Needs a manual pass: its min, natural and max on the live desktop (showcase views, [S-1810]); a tick in the tracker seen
in the grid at once, and a tap on a habit's current cell seen in the tracker.
