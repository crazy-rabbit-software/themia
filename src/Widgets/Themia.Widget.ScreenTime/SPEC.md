# Screen time (the period's total; its styles how it is shown)

The module `screenTime` ([S-6911]): the period's screen time over the one tracker, the reading alone, its styles the looks a
one-reading system widget has (Disk's), sharing what every screen-time view holds (the SDK's `ScreenTimeWiring`: the
tracker followed, the day navigation, the app links and the view's dates, joined on Attach and left on Detach), one config
(`ScreenTimeConfig`), one JSON context (`ScreenTimeModule.cs`), one page (`ScreenTimeMenu.cs`) and one string table
(`ScreenTimeStr`). The root `SPEC.md` holds what the screen-time widgets share ([S-450], [S-454], [S-458], [S-459],
[S-3310], [S-3321]..[S-3325], [S-3355]). Its apps are a widget of their own, `screenTimeApps`
(`src/Widgets/Themia.Widget.ScreenTimeApps/SPEC.md`, [S-7400]).

Owning files: `ScreenTimeModule.cs` (descriptor, the sizing of each look, the JSON context), `ScreenTimeConfig.cs` (the
styles and the settings), `ScreenTimeMenu.cs` (the page), `ScreenTimeReading.cs` (the item, pure), `ScreenTimeDays.cs` (its
days as the item's graph, pure), `ScreenTimeView.cs` (the view: the item alone or with its days' graph), `Samples/`, `Preview/`
(Debug renders: `--state sample|hovered|selected|packaged|empty|off`), `Localization/Locales/`. Tests: `Tests/`.

- **[S-17410]** **Its styles say how it is shown, never what** (owner, 2026-12-12, WR-85: "the screentime widget is wrong
  with the style. the style right now gives what it shows, but it should say how it shows it"): `ScreenTimeStyle` ([S-6000])
  says how the one reading is drawn; no style picks what is shown. What the old styles picked is gone from here: the apps are
  their own kind (`screenTimeApps`, [S-7400]); the Calendar and the Donut went 2026-12-11 (WR-25, WR-30). A stored
  `reading`, `apps`, `bars`, `calendar`, `donut`, `gauge` or any other name is repaired to the number, loudly ([S-6004]; the
  app is unreleased, no migration, [S-1050]). Add menu: System's readings (group 0); gallery: System. Tests
  `ScreenTimeStylesTests.S17410_`.
- **[S-19240]** **Disk's styles, Disk's machinery** (owner, 2026-12-12, WR-87: "the screentime widget should have the same
  styles as the disk widget for example"): the styles are Disk's, by its words, glyphs and order (the `styles` area):
  **Value** (`number`, the default: the total's row item, [S-11500]), **Graph behind** (`graphBehind`: the same item with
  the window's days faint behind it, edge to edge) and **Graph below** (`graphBelow`: the same item with the days under it, to
  the card's foot). The config is a graphed reading (`GraphedReadingConfig`, [S-17720]) as Disk's: its graph's type, `chart`
  (Area, Line, Bars, Candles; a new one Area, Disk's default), the shared chart setting, offered under the Style picker
  while the style draws the graph (`MeterMenuLines.Graph`). The view draws on the bases Disk's draws on: the item base's
  item (`ItemList`), or the same item with its graph (`ItemGraphFace`); it lays nothing out of its own. Its bars are every
  reading's bars (WR-86): the item graph's slots, the newest at the right edge. No gauge: Disk has none, and the total has
  no goal to stand against. Tests `ScreenTimeStylesTests.S19240_`.
- **[S-19242]** **Sized as a reading** (`ScreenTimeModule.Sizing`): the total's row item ([S-11500]); Graph behind the
  same box; Graph below the item over the readings' plot (`ItemGraphs.Sizing`: 30 at its least, 60 at a new card, 180 at
  its most stated, a picture's room). Tests `ScreenTimeStylesTests.S19242_`.
- **[S-17411]** *(Retired 2026-12-11: the folded kinds `screenTimeApps`, `screenTimeChart`, `screenTimeDonut` are no longer
  read into `screenTime`; the app is unreleased, so no merge is kept, [S-1050].)*

## Screen time: the total

- **[S-11500]** **The total is one row item** (WR-25, WR-30, `ScreenTimeReading`): the clock glyph leading it, its title the
  day it reads (Today, Yesterday, a date: a day period) or a window's average per day ("3h 19m/day"), the period's total as
  its value in the 60-wide value block (WR-55, WR-56); on a day period the day's two steps (back, forward) are its controls
  at its right edge (WR-64..71), the forward one off on today, the back one off at the history's end ([S-454]). One item
  tall, 252..∞ wide (a new one 300; the least holds the widest total and the steps, `ScreenTimeReading.Sizing`). Tests
  `ScreenTimeTests.S11500_`.
- **[S-11501]** **Its words** (`ScreenTimeReading.Total`; WR-77, owner 2026-12-11: "generally speaking apply the pattern:
  Disk (C:/) / Metric1 12B/s - Metric2 15B/s"): its name, "Screen time", as the title, under it its values (a window's
  average per day, a day's label) and the total as the value; no "Last 7 days". Nothing recorded keeps the face (WR-48, [S-12813]): "--" drawn disabled, "Screen time is recorded
  while Themia runs" under the title; a period with nothing reads "<1m" with "No activity" under it. Tests
  `ScreenTimeTests.S11501_`.
- **[S-11502]** Its page: **Period** (Day, Week, Month; a new one Week), then the shared hidden apps ([S-3323]). Tests
  `ScreenTimeTests.S11502_`.
- **[S-11503]** **Links** ([S-3310]): it follows the view's `HoveredApp`/`SelectedApp`; a focused app stands in place of the
  total: its name, its share under it ("15%"), its time (`ScreenTimeReading.Focused`). Left / Right step the day. Tests
  `ScreenTimeTests.S11503_`.
- **[S-14282]** *(Retired 2026-12-11: the day and its steps are the row item's own title and controls, [S-11500].)*
- View links: with the period Day it shows the day selected on the view, as far as its steps reach ([S-11928]).

## Screen time: the apps

The app list is a widget of its own since 2026-12-12 (WR-85): `screenTimeApps`, its rules ([S-3350], [S-3353], [S-3354],
[S-3356], [S-3357], [S-11510]) in `src/Widgets/Themia.Widget.ScreenTimeApps/SPEC.md` ([S-7400]..[S-7402]).

## Screen time: its days (Graph behind, Graph below)

- **[S-3331]** **One sample per day** (`ScreenTimeDays.Values`): each day of the window (a week or a month; a Day period's
  are the week's, [S-3330]), oldest first, its total (hidden apps left out). Tests `ScreenTimeDaysTests.S3331_`.
- **[S-3333]** Linked focus ([S-3310]): while an app is focused on the view (hovered or picked in Screen time apps), the item
  is the app's ([S-11503]) and each day that app's seconds that day in place of the day's total. Tests
  `ScreenTimeDaysTests.S3333_`.
- **[S-19241]** **The readings' item graph** (WR-86, WR-87; `ScreenTimeDays.Graph`): the days are the item's `ItemGraph`, the
  window its slots (a week's seven span the plot), from nothing to the busiest day (`ItemGraphScale.Peak`), in the config's
  chart type, the accent's role; drawn by the item base's one graph (`ItemGraphs.Model`) as every reading's history, no
  ends or words on it. Tests `ScreenTimeDaysTests.S19241_`.
- **[S-11505]** *(Retired 2026-12-12: the days' own chart under the item, `ScreenTimeBars`, went for the readings' item
  graph, [S-19241].)*
- **[S-15774]** Nothing recorded, or a window with nothing, keeps the window's days, every one at nothing (the graph on its
  baseline; WR-10: the face stays), while the item says why ([S-11501]); nothing is written over the plot. Not recorded at
  all, its baseline is disabled (root [S-20747]). Tests
  `ScreenTimeDaysTests.S15774_`.
- **[S-3332]**, **[S-3334]**, **[S-3335]**, **[S-3336]**, **[S-15772]**, **[S-15773]**, **[S-15788]**, **[S-15799]**
  *(Retired 2026-12-11 with the chart's own drawing and the Calendar.)*
- **[S-3340]**..**[S-3345]**, **[S-11515]**, **[S-14284]** *(Retired 2026-12-11 with the Donut: a ring is neither a base
  nor the one chart, WR-25.)*

Needs a manual pass: the looks on a live desktop (a real day's total and days, an app lit from Screen time apps, the keys
through the lease), never in a render or a test, which track nothing.
