# Screen time (one widget, its faces its styles: the total, the apps and the bars)

The module `screenTime` ([S-6911]): one widget over the one tracker whose styles are its faces, each one item base or the
one chart (owner, 2026-12-11, WR-75: "the whole screentime related widgets should be cleaned up with the rules i already
gave you for earlier widgets as well"), sharing what every face holds alike (`ScreenTimeWiring`: the tracker followed, the
day navigation, the app links and the view's dates, joined on Attach and left on Detach), one config (`ScreenTimeConfig`),
one JSON context (`ScreenTimeModule.cs`), one page (`ScreenTimeMenu.cs`) and one string table (`ScreenTimeStr`). The root
`SPEC.md` holds what the screen-time widgets share ([S-450], [S-454], [S-458], [S-459], [S-3310], [S-3321]..[S-3325],
[S-3355]); the sections below are each face's.

Owning files: `ScreenTimeModule.cs` (descriptor, each face's sizing, the JSON context), `ScreenTimeConfig.cs` (the styles
and the settings, its parts `ScreenTimePart`), `ScreenTimeFaces.cs` (the one view: the face its style draws), `ScreenTimeMenu.cs` (the
page), `ScreenTimeReading.cs` and `ScreenTimeView.cs` (the total), `ScreenTimeApps.cs` and `ScreenTimeAppsView.cs` (the
apps), `ScreenTimeBars.cs` and `ScreenTimeBarsView.cs` (the bars), `Samples/`, `Preview/` (Debug renders: `--state
sample|hovered|selected|packaged|empty|off`), `Localization/Locales/`. Tests: `Tests/`.

- **[S-17410]** **One widget, its faces its styles** (owner, 2026-12-08: "By subject, shape as style"): `screenTime`'s
  styles ([S-6000], `ScreenTimeStyle`) are **Total** (`reading`, the default: one row item), **Apps** (`apps`: row items)
  and **Bars** (`bars`: the one chart). Each face is its own view (`ScreenTimeFaces` holds the one the style draws and swaps
  it when the style changes), sized by its base or the chart (`ScreenTimeModule.Sizing`) and set on one page: the period,
  on Apps its rows and figures (`IOffersShared`, `IDrawsItems`), the shared hidden apps. The Calendar (a grid of rings) and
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

- **[S-3350]** **The apps are row items** (WR-25, WR-30, `ScreenTimeApps`, on the SDK's `ItemList`): each app's icon its
  lead (the program glyph while it loads or has none; Other the apps glyph), its name, its figures under it as far as they
  are on ([S-453]: Share of total "34%", over a window Daily average "1h 8m/day", joined by " · "), its time over the period
  as its value; the tooltip says it all. The item's menu hides the app ([S-3322]; never Other, never in a render). The day's
  line with its steps stands over the items on a day period ([S-454]). Nothing recorded or no activity is the message base
  ([S-18670]). Tests `ScreenTimeAppsTests.S3350_`, `S453_`.
- **[S-3356]** Its page (`ScreenTimeMenu`): **Period**, then under a divider the list's own: **Rows** ([S-11510]); its
  parts in the Details card at the top ([S-19003]): **Daily average** (over a window only, [S-6074]: a day's average is its
  time) and **Share of total**, both the apps' face's alone; then the shared hidden apps
  ([S-3323]). No Lines: an item is the row base, its figures its subtitle. Tests `ScreenTimeAppsMenuTests`.
- **[S-3357]** **Share of total does something** (owner, 2026-12-11: "share of total does not do anything"): it stood on a
  row's second line, which the default one-line row never drew (a render with it on and off was the same picture), so it
  only reached the tooltip. Now the items always have the line under the name for their figures, and the share is there
  while it is on; it is offered on the Apps face alone (the other faces draw no share). Tests
  `ScreenTimeAppsTests.S453_share_of_total_says_the_apps_share_under_its_name`.
- **[S-3352]** *(Retired by [S-11510]: no ladder; what it shows is its config's.)*
- **[S-11510]** **The list states its rows** ([S-2438], [S-14810]): `Rows` 1..20 (a new one 5) decide its natural height
  (the rows at the row base's 60, plus the day's line on a day period), 220..∞ wide (a new one 300). Each item keeps its
  size; the card shows as many whole items as it holds (`ScreenTimeApps.Held`), the last Other when apps are left over
  ([S-3351]). Stored rows out of range are repaired to the nearest. Tests `ScreenTimeAppsTests.S11510_`.
- **[S-3353]** Linked focus in the links' one look ([S-11901]): the item of the app pointed at has the hover fill, the item
  picked the selected fill and the accent pill; hovering an item hovers its app, a click selects it (again: lets go), the
  space under the items clears. A past day pinned goes back to today from the card menu.
- **[S-3354]** Keys: the list's (Up/Down, PgUp/PgDn, Home/End move the cursor, which lights the app; Enter selects); Left /
  Right step the day (a day period); Escape lets the cursor go.
- View links: with the period Day it shows the day selected on the view, as far as its steps reach ([S-11928]).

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
