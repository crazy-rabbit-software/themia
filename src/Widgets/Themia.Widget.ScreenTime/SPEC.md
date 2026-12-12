# Screen time (the period's total; its styles how it is shown)

The module `screenTime` ([S-6911]): the period's screen time over the one tracker, the reading alone, its styles the looks a
one-reading system widget has (CPU's), sharing what every screen-time view holds (the SDK's `ScreenTimeWiring`: the
tracker followed, the day navigation, the app links and the view's dates, joined on Attach and left on Detach), one config
(`ScreenTimeConfig`), one JSON context (`ScreenTimeModule.cs`), one page (`ScreenTimeMenu.cs`) and one string table
(`ScreenTimeStr`). The root `SPEC.md` holds what the screen-time widgets share ([S-450], [S-454], [S-458], [S-459],
[S-3310], [S-3321]..[S-3325], [S-3355]). Its apps are a widget of their own, `screenTimeApps`
(`src/Widgets/Themia.Widget.ScreenTimeApps/SPEC.md`, [S-7400]).

Owning files: `ScreenTimeModule.cs` (descriptor, the sizing of each look, the JSON context), `ScreenTimeConfig.cs` (the
styles and the settings), `ScreenTimeMenu.cs` (the page), `ScreenTimeReading.cs` (the item, pure), `ScreenTimeBars.cs` (its
days on the one chart, pure), `ScreenTimeView.cs` (the view: the item alone or over its days), `Samples/`, `Preview/`
(Debug renders: `--state sample|hovered|selected|packaged|empty|off`), `Localization/Locales/`. Tests: `Tests/`.

- **[S-17410]** **Its styles say how it is shown, never what** (owner, 2026-12-12, WR-85: "the screentime widget is wrong
  with the style. the style right now gives what it shows, but it should say how it shows it"): `ScreenTimeStyle` ([S-6000])
  is CPU's looks of one reading, by CPU's words and glyphs (the `styles` area, so the forty languages have them): **Value**
  (`number`, the default: the total's row item, [S-11500]) and **Graph below** (`graphBelow`: the same item with the window's
  days under it on the one chart, to the card's foot, [S-11505]). No Graph behind: a day is a column, and the item base's
  graph face lays its slots with the first and last half past the card's edges (`SparkSlots`), so two of a week's seven days
  would be cut; the one chart under the item keeps every day whole. No gauge: the total has no goal to stand against. Sized
  by the item, and under it the chart (`ScreenTimeBars.Sizing`); one page for every look: the period and the shared hidden
  apps. What the old styles picked is gone from here: the apps are their own kind (`screenTimeApps`, [S-7400]); the bars
  are Graph below's days; the Calendar and the Donut went 2026-12-11 (WR-25, WR-30). A stored `reading`, `apps`, `bars`,
  `calendar`, `donut` or any other name is repaired to the number, loudly ([S-6004]; the app is unreleased, no migration,
  [S-1050]). Add menu: System's readings (group 0); gallery: System. Tests `ScreenTimeStylesTests.S17410_`.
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

## Screen time: its days (Graph below)

- **[S-3331]** **One column per day** (`ScreenTimeBars`): each day of the window (a week or a month; a Day period's are the
  week's, [S-3330]), oldest left, its total (hidden apps left out) against the busiest day; the window's two ends under the
  columns (a week's weekdays, a month's dates). Tests `ScreenTimeBarsTests.S3331_`.
- **[S-3333]** Linked focus ([S-3310]): while an app is focused on the view (hovered or picked in Screen time apps), the item
  is the app's ([S-11503]) and each column that app's seconds that day in place of the day's total. Tests
  `ScreenTimeBarsTests.S3333_`.
- **[S-11505]** **On the one chart under the item** (WR-25: the chart; `ScreenTimeBars.Chart`, `Chart`): the columns
  spread edge to edge in the one bar look ([S-19110], `ChartPlot.BarX`), in the card's rows under the total's row item (`ScreenTimeView`), the item's widths, the
  chart 60 tall at a new card and to the card's foot as it grows (`ScreenTimeBars.Sizing`, a picture's room). Tests
  `ScreenTimeBarsTests.S11505_`.
- **[S-15774]** Nothing recorded, or a window with nothing, keeps the window's days, each at its rest (the least column, muted;
  WR-10: the face stays), while the item says why ([S-11501]); nothing is written over the plot. Tests
  `ScreenTimeBarsTests.S15774_`.
- **[S-3332]**, **[S-3334]**, **[S-3335]**, **[S-3336]**, **[S-15772]**, **[S-15773]**, **[S-15788]**, **[S-15799]**
  *(Retired 2026-12-11 with the chart's own drawing and the Calendar.)*
- **[S-3340]**..**[S-3345]**, **[S-11515]**, **[S-14284]** *(Retired 2026-12-11 with the Donut: a ring is neither a base
  nor the one chart, WR-25.)*

Needs a manual pass: the looks on a live desktop (a real day's total and days, an app lit from Screen time apps, the keys
through the lease), never in a render or a test, which track nothing.
