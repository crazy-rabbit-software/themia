# Screen time (one widget, its faces its styles: the total and the bars)

The module `screenTime` ([S-6911]): one widget over the one tracker whose styles are its faces, each one item base or the
one chart (owner, 2026-12-11, WR-75: "the whole screentime related widgets should be cleaned up with the rules i already
gave you for earlier widgets as well"), sharing what every face holds alike (`ScreenTimeWiring`: the tracker followed, the
day navigation, the app links and the view's dates, joined on Attach and left on Detach), one config (`ScreenTimeConfig`),
one JSON context (`ScreenTimeModule.cs`), one page (`ScreenTimeMenu.cs`) and one string table (`ScreenTimeStr`). The root
`SPEC.md` holds what the screen-time widgets share ([S-450], [S-454], [S-458], [S-459], [S-3310], [S-3321]..[S-3325],
[S-3355]); the sections below are each face's.

Owning files: `ScreenTimeModule.cs` (descriptor, each face's sizing, the JSON context), `ScreenTimeConfig.cs` (the styles
and the settings, its parts `ScreenTimePart`), `ScreenTimeFaces.cs` (the one view: the face its style draws), `ScreenTimeMenu.cs` (the
page), `ScreenTimeReading.cs` and `ScreenTimeView.cs` (the total), `ScreenTimeBars.cs` and `ScreenTimeBarsView.cs` (the bars), `Samples/`, `Preview/` (Debug renders: `--state
sample|hovered|selected|packaged|empty|off`), `Localization/Locales/`. Tests: `Tests/`.

- **[S-17410]** **One widget, its faces its styles** (owner, 2026-12-08: "By subject, shape as style"): `screenTime`'s
  styles ([S-6000], `ScreenTimeStyle`) are **Total** (`reading`, the default: one row item) and **Bars** (`bars`: the one
  chart). Each face is its own view (`ScreenTimeFaces` holds the one the style draws and swaps it when the style changes),
  sized by its base or the chart (`ScreenTimeModule.Sizing`) and set on one page: the period, the shared hidden apps. The
  Apps face became a widget of its own (2026-12-12, WR-85, `screenTimeApps`, [S-7400]); a stored `apps` is repaired to
  Total. The Calendar (a grid of rings) and
  the Donut (a ring) were neither a base nor the one chart (WR-25, WR-30) and are gone (2026-12-11); a stored `calendar` or
  `donut` is repaired to Total ([S-6004]). Add menu and gallery: System. Tests `ScreenTimeStylesTests.S17410_`.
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

## Screen time: the bars

- **[S-3331]** **One column per day on the one chart** (`ScreenTimeBars`, the SDK's `Chart`, `ChartType.Bars`): each day of
  the window (a week or a month; a Day period reads as the week, [S-3330]), oldest left, its total (hidden apps left out) against the busiest day, each in its track; the window's two
  ends at its foot, a week's by weekday ("Fri"), a month's by date ("Sep 30"). The stacked bars by app went (2026-12-11: a
  drawing of its own, not the chart). Tests `ScreenTimeBarsTests.S3331_`.
- **[S-11505]** **The chart is the card's box** ([S-6754]): 200..∞ wide (a new one 300), its natural 116 tall (the inset,
  72 of columns, the ends' line), its least the ends' line over a plot; a larger card draws taller and wider columns.
  Tests `ScreenTimeBarsTests.S11505_`.
- **[S-3333]** Linked focus ([S-3310]): while an app is focused on the view (hovered or picked in the list or the total),
  each column is that app's seconds that day in place of the day's total. The chart publishes no hover of its own (the one
  chart has no pointed column event): `HoveredDate` is neither published nor followed any more. Tests
  `ScreenTimeBarsTests.S3333_`.
- **[S-15774]** **No recording keeps the chart** (WR-10): with no tracker the window's days are drawn empty (`NoRecording`)
  with "Screen time is recorded while Themia runs" as the chart's caption; a window with nothing says so the same way.
  Preview states `empty` and `off`. Tests `ScreenTimeBarsTests.S15774_`.
- **[S-3332]**, **[S-3334]**, **[S-3335]**, **[S-3336]**, **[S-15772]**, **[S-15773]**, **[S-15788]**, **[S-15799]**
  *(Retired 2026-12-11 with the chart's own drawing and the Calendar: the bars are the one chart's, its page the one page,
  [S-3356].)*
- **[S-3340]**..**[S-3345]**, **[S-11515]**, **[S-14284]** *(Retired 2026-12-11 with the Donut: a ring is neither a base
  nor the one chart, WR-25.)*

Needs a manual pass: the faces on a live desktop (real apps tracked and listed with their icons, an app lit across the
three faces, the keys through the lease), never in a render or a test, which track nothing.
